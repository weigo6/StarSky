# GPU-driven star pipeline

## Scope

This document describes the long-term point-star rendering path implemented by `StarSkyRenderer`. It optimizes catalog stars only. The Milky Way and unresolved-star passes remain independent, and this design does not perform background fusion or true Cubemap rendering.

The current iteration targets four architectural costs:

1. eliminate one GPU source buffer per logical zone page;
2. replace per-page Compute dispatches with a small fixed dispatch count;
3. move density reduction and brightness ordering to the GPU;
4. keep the Geometry Shader backend as a data-compatible fallback.

## Resource model

| Resource | Layout | Lifetime | Purpose |
| --- | --- | --- | --- |
| Global star source | 32-byte structured records | Persistent, exponential growth | Sole GPU copy of all resident packed catalog stars |
| Range table | 16-byte structured records | Persistent capacity, uploaded each frame | Maps visible logical pages to source offset/count/mask/base zone |
| Bright bucket | 16-byte screen records | Persistent | Always-retained, high-luminance stars |
| Medium bucket | 16-byte screen records | Persistent | Mid-luminance stars with mild stable LOD |
| Faint bucket | 16-byte screen records | Persistent | Faint stars with strongest stable LOD and final overflow safety |
| Bucket counters | Three raw uint counters | Persistent, reset each frame | Atomic allocation and indirect instance counts |
| Indirect-argument staging | Three 4-uint raw commands | Persistent, GPU-written | Cross-platform UAV target for argument construction |
| Indirect arguments | Three 4-uint commands | Persistent, GPU-copied | Faint, medium, and bright procedural draws |

The source range allocator uses power-of-two page capacities, best-fit reuse, adjacent-free-range merging, and high-water trimming. A whole source-buffer resize retires the old buffer for two frames and requeues every resident immutable CPU chunk through the normal per-frame upload budget.

## Frame sequence

```text
worker-packed StarDrawRecord chunks
              |
              v
budgeted uploads into global source ranges
              |
              v
CPU builds compact visible Range Table
              |
              v
CullProjectRanges: one 2D Compute dispatch
  X = groups needed by the largest range
  Y = number of visible uploaded ranges
              |
              v
projection + photometry + screen cull
              |
              v
stable LOD + brightness classification
       /             |              \
   bright          medium           faint
       \------ capacity spill ------>/
              |
              v
BuildIndirectArgs: one 1x1 Compute dispatch
              |
              v
three indirect draws: faint -> medium -> bright
```

The steady-state Compute dispatch count is two regardless of the number of resident visible zone pages. Draw submission count is three when the GPU-driven backend has candidates. Empty buckets naturally execute with an indirect instance count of zero.

## Range-table invariant

Each row contains:

- `sourceOffset`: first source record in the global buffer;
- `starCount`: uploaded prefix only, never CPU-resident-but-not-yet-uploaded records;
- `visibleMask`: one bit for each of up to 32 zones in the logical page;
- `zoneBase`: global zone index represented by bit zero.

The Compute kernel uses `SV_DispatchThreadID.y` to select a range and `SV_DispatchThreadID.x` to select a local source record. Records outside the range length exit immediately, so ranges of different sizes can share one rectangular dispatch.

## GPU LOD

LOD pressure is derived from the current visible uploaded candidate count:

- below `gpuLodStartCandidateCount`: medium and faint retention are 100%;
- at or above `gpuLodFullCandidateCount`: faint retention reaches `gpuLodMinimumFaintRetention`;
- medium minimum retention is the square root of the faint minimum, preserving more mid-brightness structure;
- bright retention is always 100%.

Selection uses a deterministic hash of the global source index and zone index. Retention therefore remains stable across frames, camera motion, and changes in dispatch ordering as long as the source range remains allocated. Reallocation may choose a new stable subset, but it does not introduce continuous temporal flicker.

## Brightness buckets and overflow safety

Classification uses post-photometry peak luminance:

- luminance at or above `gpuBrightBucketLuminance` enters bright;
- luminance at or above `gpuMediumBucketLuminance` enters medium;
- lower luminance enters faint.

Bright and medium capacity are intentionally smaller than the total candidate count. If either fills, the writer spills the record into the next lower bucket. The faint buffer is sized for the complete candidate set, so even an adversarial all-bright distribution fits across the combined layers. The indirect-argument kernel clamps atomic counts to physical capacity before drawing.

Default capacity targets are approximately:

- bright: 6.25% of candidates;
- medium: 25% of candidates;
- faint: 100% of candidates.

This uses about 1.3125 screen records per candidate instead of allocating three full-size output buffers.

## Fallback and limits

The renderer uses the Geometry Shader backend when:

- Compute Shaders, indirect argument buffers, or instancing are unsupported;
- either Compute kernel cannot run on the device;
- the candidate count exceeds `maxGpuDrivenVisibleStars`;
- the Range Table exceeds the dispatch Y-axis limit;
- the largest range exceeds the dispatch X-axis limit;
- a required GPU buffer allocation fails.

Fallback binds the global source buffer once per logical page and supplies `_StarSkyStarOffset`, the visibility mask, and base zone index. It does not require a second source-buffer representation.

## Runtime diagnostics

The Status page exposes:

- active star backend;
- source candidate count;
- Range Table row count;
- Compute dispatch count;
- global source capacity;
- bright/medium/faint bucket capacities;
- current medium/faint LOD retention;
- star draw submissions;
- pending upload bytes and logical star-cache usage.

These values are intended for RenderDoc/PIX correlation. A healthy GPU-driven frame with candidates should normally report two Compute dispatches and three star submissions.

## Later milestones

The current implementation establishes the durable data and command layout. Later work can build on it without changing catalog formats:

1. add optional GPU timestamp queries and bucket-count readback sampled at low frequency;
2. tune bucket thresholds and capacity fractions from captured sky distributions;
3. add source-range compaction during loading screens or explicit maintenance windows;
4. evaluate `LockBufferForWrite` or a dedicated staging-ring strategy for lower-overhead main-thread uploads on supported Unity backends;
5. replace rectangular range dispatch waste with a GPU work-prefix table only if profiles show heavily imbalanced ranges;
6. evaluate mesh-shader expansion on supported APIs while retaining the same source, Range Table, LOD, and indirect-command model.

Background fusion and true Cubemap rendering remain explicitly outside this pipeline.
