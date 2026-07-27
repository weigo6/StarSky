// SPDX-License-Identifier: GPL-2.0-or-later
// Rendering algorithms are derived in part from Stellarium 26.2; see NOTICE.md.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace StarSky
{
    [ExecuteAlways]
    public sealed class StarSkyRenderer : MonoBehaviour
    {
        public enum ProjectionMode
        {
            Perspective = 0,
            EqualArea = 1,
            Stereographic = 2,
            Fisheye = 3,
            HammerAitoff = 4
        }

        public enum StarSizeMode
        {
            Legacy = 0,
            BoundedPerceptual = 1
        }

        public enum VisibleDepthMode
        {
            PerceptualAuto = 0,
            ManualCap = 1,
            TargetDepth = 2
        }

        public enum GaiaG18To20Mode
        {
            EffectiveMagnitudeLimit = 0,
            FovGatedTier = 1
        }

        private static readonly int StarTextureId = Shader.PropertyToID("_MainTex");
        private static readonly int ProjectionModeId = Shader.PropertyToID("_StelProjectionMode");
        private static readonly int FovDegreesId = Shader.PropertyToID("_StelFovDegrees");
        private static readonly int ViewRotationId = Shader.PropertyToID("_StelViewRotation");
        private static readonly int MagnitudeLimitId = Shader.PropertyToID("_StelMagnitudeLimit");
        private static readonly int VisibleDepthModeId = Shader.PropertyToID("_StelVisibleDepthMode");
        private static readonly int PointScaleId = Shader.PropertyToID("_StelPointScale");
        private static readonly int StarSizeModeId = Shader.PropertyToID("_StelStarSizeMode");
        private static readonly int BoundedBrightMagnitudeId = Shader.PropertyToID("_StelBoundedBrightMagnitude");
        private static readonly int BoundedFaintMagnitudeId = Shader.PropertyToID("_StelBoundedFaintMagnitude");
        private static readonly int BoundedMinRadiusId = Shader.PropertyToID("_StelBoundedMinRadius");
        private static readonly int BoundedMaxRadiusId = Shader.PropertyToID("_StelBoundedMaxRadius");
        private static readonly int AdaptiveDeepStarsEnabledId = Shader.PropertyToID("_StelAdaptiveDeepStarsEnabled");
        private static readonly int DeepFovStartId = Shader.PropertyToID("_StelDeepFovStart");
        private static readonly int DeepFovFullId = Shader.PropertyToID("_StelDeepFovFull");
        private static readonly int DeepSizeStartMagnitudeId = Shader.PropertyToID("_StelDeepSizeStartMagnitude");
        private static readonly int DeepSizeFullMagnitudeId = Shader.PropertyToID("_StelDeepSizeFullMagnitude");
        private static readonly int DeepSizeStartRadiusId = Shader.PropertyToID("_StelDeepSizeStartRadius");
        private static readonly int DeepMinRadiusId = Shader.PropertyToID("_StelDeepMinRadius");
        private static readonly int DeepExposureStartMagnitudeId = Shader.PropertyToID("_StelDeepExposureStartMagnitude");
        private static readonly int DeepExposureFullMagnitudeId = Shader.PropertyToID("_StelDeepExposureFullMagnitude");
        private static readonly int DeepExposureStopsId = Shader.PropertyToID("_StelDeepExposureStops");
        private static readonly int PreserveStarHierarchyId = Shader.PropertyToID("_StelPreserveStarHierarchy");
        private static readonly int HierarchyStartMagnitudeId = Shader.PropertyToID("_StelHierarchyStartMagnitude");
        private static readonly int HierarchyFullMagnitudeId = Shader.PropertyToID("_StelHierarchyFullMagnitude");
        private static readonly int FaintLuminanceCapId = Shader.PropertyToID("_StelFaintLuminanceCap");
        private static readonly int TargetDepthMinRadiusId = Shader.PropertyToID("_StelTargetDepthMinRadius");
        private static readonly int TargetDepthMinLuminanceId = Shader.PropertyToID("_StelTargetDepthMinLuminance");
        private static readonly int ViewportDiameterId = Shader.PropertyToID("_StelViewportDiameter");
        private static readonly int ViewportSizeId = Shader.PropertyToID("_StelViewportSize");
        private static readonly int DensityStrengthId = Shader.PropertyToID("_StelDensityStrength");
        private static readonly int DensityTintId = Shader.PropertyToID("_StelDensityTint");
        private static readonly int MilkyWayBrightnessId = Shader.PropertyToID("_StelMilkyWayBrightness");
        private static readonly int MilkyWaySaturationId = Shader.PropertyToID("_StelMilkyWaySaturation");
        private static readonly int MilkyWayTintId = Shader.PropertyToID("_StelMilkyWayTint");
        private static readonly int UnresolvedBackgroundWeightId = Shader.PropertyToID("_StelUnresolvedBackgroundWeight");
        private static readonly int UnresolvedPointCutoffId = Shader.PropertyToID("_StelUnresolvedPointCutoff");
        private static readonly int UnresolvedMagnitudeBlendWidthId = Shader.PropertyToID("_StelUnresolvedMagnitudeBlendWidth");
        private static readonly int GaiaG18To20FixedAppearanceEnabledId = Shader.PropertyToID("_StelGaiaG18To20FixedAppearanceEnabled");
        private static readonly int GaiaG18To20FixedRadiusId = Shader.PropertyToID("_StelGaiaG18To20FixedRadius");
        private static readonly int GaiaG18To20FixedLuminanceId = Shader.PropertyToID("_StelGaiaG18To20FixedLuminance");
        private static readonly int GaiaG18To20VisibilityWeightId = Shader.PropertyToID("_StelGaiaG18To20VisibilityWeight");
        private static readonly int GaiaG18To20MagnitudeLimitId = Shader.PropertyToID("_StelGaiaG18To20MagnitudeLimit");

        [Header("Gaia Catalog Extensions")]
        [Tooltip("Absolute path to the GaiaCatalogExtensions root containing runtime/unified_j2000 and the optional extension datasets. If empty, STARSKY_GAIA_CATALOG_EXTENSIONS_PATH or a sibling GaiaCatalogExtensions workspace directory is used.")]
        public string gaiaCatalogExtensionsPath = "";
        [Tooltip("Adds Gaia DR3 G<18 sources excluded from the mixed primary dataset by missing or unsupported BP/RP colour data.")]
        public bool enableGaiaG18ColorSupplement = true;
        [Tooltip("Adds the independently packaged Gaia DR3 tier selected by 18<=G<=20.")]
        public bool enableGaiaG18To20Extension = true;

        [Header("Gaia 18-20 Visibility Mode")]
        [FormerlySerializedAs("useFixedGaiaG18To20Appearance")]
        [Tooltip("FOV-Gated Tier prefetches below its outer FOV threshold and exposes the configured Gaia 18-20 tier below its visibility threshold. Effective Magnitude Limit streams and culls the extension with the current effective Gaia G limit. Both modes retain the fixed Gaia 18-20 radius and luminance appearance.")]
        public GaiaG18To20Mode gaiaG18To20Mode = GaiaG18To20Mode.FovGatedTier;
        public bool useFixedGaiaG18To20Appearance
        {
            get { return gaiaG18To20Mode == GaiaG18To20Mode.FovGatedTier; }
            set
            {
                gaiaG18To20Mode = value
                    ? GaiaG18To20Mode.FovGatedTier
                    : GaiaG18To20Mode.EffectiveMagnitudeLimit;
            }
        }
        [Tooltip("Fixed screen-space radius in pixels for every star in the optional 18<=G<=20 dataset, before Point Scale.")]
        [Range(0.25f, 2.0f)]
        public float gaiaG18To20FixedRadiusPixels = 1.0f;
        [Tooltip("Fixed linear peak luminance for every star in the optional 18<=G<=20 dataset at full FOV visibility weight.")]
        [Range(0.001f, 0.2f)]
        public float gaiaG18To20FixedLuminance = 0.16f;
        [FormerlySerializedAs("gaiaG18To20FadeStartFovDegrees")]
        [Tooltip("FOV where the fixed 18<=G<=20 dataset starts background prefetching without being drawn.")]
        [Range(0.2f, 10.0f)]
        public float gaiaG18To20PrefetchFovDegrees = 2.0f;
        [FormerlySerializedAs("gaiaG18To20FadeFullFovDegrees")]
        [Tooltip("The fixed 18<=G<=20 point layer is fully visible at and below this FOV and hidden above it.")]
        [Range(0.1f, 5.0f)]
        public float gaiaG18To20VisibilityFovDegrees = 1.0f;
        [Range(-2.0f, 20.0f)]
        [Tooltip("Maximum Gaia G magnitude loaded from runtime catalogs. Johnson B-V affects color only.")]
        public float maxLoadedMagnitude = 20.0f;
        [Range(1000, 100000)]
        public int starsPerMesh = 50000;
        public bool loadOnStart = true;
        [Range(0.0f, 10.0f)]
        public float zoneCullingPaddingDegrees = 1.0f;
        [Tooltip("Limits zone mesh creation spikes while panning or zooming. 0 means unlimited.")]
        public int maxNewZonesPerFrame = 128;
        [Tooltip("Loads and decodes visible zones on worker threads while the player is running. Editor validation remains synchronous for deterministic batch rendering.")]
        public bool useAsyncZoneLoading = true;
        [Range(1, 16)]
        public int maxConcurrentZoneLoads = 2;
        [Tooltip("Maximum completed zone payloads converted to Unity meshes per frame. 0 means unlimited.")]
        public int maxCompletedZonesPerFrame = 4;
        [Tooltip("Loads each visible zone slightly beyond the exact visible Gaia G limit, then reuses that coverage until the next bucket. The shader still applies the exact visibility limit.")]
        [Range(0.025f, 0.5f)]
        public float magnitudeLoadBucketSize = 0.1f;
        [Tooltip("Frames that an invisible zone remains resident for fast return panning before time-based eviction. The memory budget may evict it earlier.")]
        public int zoneCacheFrameRetention = 360;
        [Tooltip("Estimated resident star mesh budget in MiB. Invisible least-recently-used zones are evicted first. 0 means unlimited.")]
        public int zoneMeshCacheBudgetMegabytes = 256;

        [Header("View")]
        public ProjectionMode projection = ProjectionMode.Fisheye;
        [Range(0.1f, 220.0f)]
        public float fovDegrees = 70.0f;
        [Range(0.0f, 360.0f)]
        public float centerRightAscensionDegrees = 88.7929f;
        [Range(-89.9f, 89.9f)]
        public float centerDeclinationDegrees = 7.4071f;
        [Range(-180.0f, 180.0f)]
        public float rollDegrees = 0.0f;
        [Range(-2.0f, 20.0f)]
        [Tooltip("Manual cap in Manual Cap mode, or the explicit target Gaia G limit in Target Depth mode. Perceptual Auto ignores this value. Johnson B-V affects color only.")]
        public float magnitudeLimit = 10.5f;
        [Tooltip("Perceptual Auto and Manual Cap use an explicit magnitude cutoff derived from the Stellarium RCMag threshold. Target Depth uses the requested target magnitude directly. Appearance models do not decide visibility.")]
        public VisibleDepthMode visibleDepthMode = VisibleDepthMode.PerceptualAuto;
        [FormerlySerializedAs("useFovAdaptiveMagnitudeLimit")]
        [SerializeField, HideInInspector]
        private bool legacyUseFovAdaptiveMagnitudeLimit = true;
        [SerializeField, HideInInspector]
        private bool visibleDepthModeMigrated;
        public bool useFovAdaptiveMagnitudeLimit
        {
            get { return visibleDepthMode == VisibleDepthMode.PerceptualAuto; }
            set
            {
                visibleDepthMode = value
                    ? VisibleDepthMode.PerceptualAuto
                    : VisibleDepthMode.ManualCap;
                visibleDepthModeMigrated = true;
            }
        }
        [Tooltip("Runtime Gaia G cutoff derived from the global RCMag perceptual threshold. The shader uses this magnitude directly in Perceptual Auto and Manual Cap. It is diagnostic only in Target Depth.")]
        public float currentPerceptualMagnitudeLimit = 10.5f;
        [Tooltip("Runtime Gaia G limit selected by Visible Depth Mode and the loaded catalog cap.")]
        public float currentEffectiveMagnitudeLimit = 10.5f;

        [Header("Star Appearance")]
        [Tooltip("Legacy uses Stellarium's RCMag radius curve. Bounded uses a stable screen-space radius with a bright-star cap. Both share RCMag photometry; visibility is controlled independently by Visible Depth Mode.")]
        public StarSizeMode starSizeMode = StarSizeMode.BoundedPerceptual;
        [Range(0.1f, 4.0f)]
        public float pointScale = 1.0f;
        [Tooltip("Gaia G magnitude mapped to the maximum bounded radius.")]
        [Range(-4.0f, 4.0f)]
        public float boundedBrightMagnitude = -1.5f;
        [Tooltip("Gaia G magnitude mapped to the minimum bounded radius. Fainter visible stars retain the minimum radius and continue to use Stellarium luminance attenuation.")]
        [Range(4.0f, 20.0f)]
        public float boundedFaintMagnitude = 9.5f;
        [Tooltip("Minimum screen-space star radius in pixels before Point Scale.")]
        [Range(0.25f, 2.0f)]
        public float boundedMinRadiusPixels = 0.65f;
        [Tooltip("Maximum screen-space star radius in pixels before Point Scale.")]
        [Range(1.0f, 8.0f)]
        public float boundedMaxRadiusPixels = 4.0f;

        [Header("Adaptive Deep Stars")]
        [Tooltip("When using Bounded Perceptual sizing, progressively raises the faint-star pixel floor and exposure while zooming into deep fields.")]
        public bool useFovAdaptiveDeepStars = true;
        [Tooltip("FOV where deep-star adaptation starts. Wider views are unchanged.")]
        [Range(2.0f, 90.0f)]
        public float deepFovStartDegrees = 20.0f;
        [Tooltip("FOV where deep-star adaptation reaches full strength.")]
        [Range(0.1f, 20.0f)]
        public float deepFovFullDegrees = 2.0f;
        [Tooltip("Gaia G magnitude where the adaptive minimum-radius transition begins.")]
        [Range(4.0f, 20.0f)]
        public float deepSizeStartMagnitude = 8.0f;
        [Tooltip("Gaia G magnitude where the adaptive minimum radius reaches full weight.")]
        [Range(4.0f, 20.0f)]
        public float deepSizeFullMagnitude = 12.0f;
        [Tooltip("Deep-field radius at the start of the faint-size transition. This should be at least the deep minimum radius so size remains monotonic with Gaia G.")]
        [Range(0.5f, 2.5f)]
        public float deepSizeStartRadiusPixels = 1.25f;
        [Tooltip("Minimum radius in pixels at full deep-field adaptation, before Point Scale.")]
        [Range(0.5f, 2.0f)]
        public float deepMinRadiusPixels = 1.0f;
        [Tooltip("Gaia G magnitude where deep-star exposure compensation begins.")]
        [Range(8.0f, 20.0f)]
        public float deepExposureStartMagnitude = 15.5f;
        [Tooltip("Gaia G magnitude where deep-star exposure compensation reaches its configured maximum.")]
        [Range(8.0f, 20.0f)]
        public float deepExposureFullMagnitude = 18.0f;
        [Tooltip("Maximum exposure compensation in photographic stops. Two stops equals 4x luminance before clamping.")]
        [Range(0.0f, 4.0f)]
        public float deepExposureStops = 2.0f;
        [Tooltip("Applies a Gaia-G-dependent peak-luminance ceiling after deep exposure so numerous faint stars cannot visually equal bright stars.")]
        public bool preserveStarHierarchy = true;
        [Tooltip("Gaia G magnitude where the deep-field luminance ceiling begins to fall below 1.")]
        [Range(4.0f, 20.0f)]
        public float hierarchyStartMagnitude = 8.0f;
        [Tooltip("Gaia G magnitude where the faint luminance cap reaches full strength.")]
        [Range(4.0f, 20.0f)]
        public float hierarchyFullMagnitude = 18.0f;
        [Tooltip("Maximum peak luminance of the faintest stars at full deep-field adaptation.")]
        [Range(0.02f, 1.0f)]
        public float faintLuminanceCap = 0.16f;

        [Header("Target Depth Appearance")]
        [Tooltip("Minimum screen-space radius applied after the selected Legacy or Bounded appearance in Target Depth. It guarantees a non-zero target contribution without participating in visibility.")]
        [Range(0.25f, 2.0f)]
        public float targetDepthMinRadiusPixels = 0.65f;
        [Tooltip("Minimum linear peak luminance applied after RCMag photometry in Target Depth. The default matches RCMag's 0.05 perceptual boundary and guarantees a non-zero target contribution.")]
        [Range(0.001f, 0.2f)]
        public float targetDepthMinLuminance = 0.05f;

        [Header("Milky Way")]
        [Tooltip("Draws Stellarium's milkyway.png as an independent additive J2000 background pass.")]
        public bool useMilkyWay = true;
        [Tooltip("Stellarium's 2048x1024 milkyway.png equirectangular J2000 texture.")]
        public Texture2D milkyWayTexture;
        [Tooltip("Stellarium-compatible brightness multiplier. A value of 1 is the calibrated baseline.")]
        [Range(0.0f, 5.0f)]
        public float milkyWayIntensity = 1.0f;
        [Tooltip("Color saturation applied after the texture, tint and calibrated brightness are combined.")]
        [Range(0.0f, 2.0f)]
        public float milkyWaySaturation = 1.0f;
        public Color milkyWayTint = Color.white;
        [Tooltip("Below this FOV the Milky Way is hidden, matching Stellarium's close-zoom behavior.")]
        [Range(0.1f, 10.0f)]
        public float milkyWayFadeMinFovDegrees = 0.25f;
        [Tooltip("At and above this FOV the Milky Way reaches full configured intensity.")]
        [Range(0.1f, 20.0f)]
        public float milkyWayFadeMaxFovDegrees = 2.5f;

        [Header("Wide Field Unresolved Stars")]
        [FormerlySerializedAs("useWideFieldDensityFallback")]
        [Tooltip("Represents angularly unresolved faint catalog stars as an extended-source radiance background in wide fields.")]
        public bool useWideFieldUnresolvedStars = true;
        [Tooltip("Fades the unresolved-star background in and out with FOV. When disabled, an enabled background remains at full weight at every FOV.")]
        public bool useUnresolvedFovFade = true;
        [Tooltip("FOV where the unresolved-star background starts to fade in and faint point stars start to fade out.")]
        [Range(10.0f, 180.0f)]
        public float unresolvedFadeStartFovDegrees = 45.0f;
        [FormerlySerializedAs("densityFallbackFovThreshold")]
        [Tooltip("FOV where the unresolved-star background reaches full strength. This replaces the old hard density threshold.")]
        [Range(10.0f, 180.0f)]
        public float unresolvedFadeFullFovDegrees = 75.0f;
        [FormerlySerializedAs("densityPointLayerMinMagnitude")]
        [Tooltip("Stars at and fainter than this Gaia G magnitude are fully represented by the radiance map when the wide-field blend is complete.")]
        [Range(4.0f, 18.0f)]
        public float unresolvedPointCutoffMagnitude = 9.0f;
        [Tooltip("Gaia G interval below the cutoff used for a complementary point/background handoff. The radiance texture must be built with the same value.")]
        [Range(0.05f, 3.0f)]
        public float unresolvedMagnitudeBlendWidth = 1.0f;
        [Tooltip("Linear HDR equirectangular radiance map generated from the faint catalog after solid-angle normalization and angular smoothing.")]
        public Texture2D unresolvedStarRadianceTexture;
        [Range(0.0f, 4.0f)]
        public float unresolvedRadianceStrength = 0.1f;
        public Color unresolvedRadianceTint = Color.white;

        [Header("Tone Mapping")]
        public bool atmosphereEnabled = false;
        [Range(1, 9)]
        public int bortleIndex = 3;
        [Min(ToneAndColor.MinimumAdaptationLuminance)]
        public float worldAdaptationLuminance = 1.0f;
        [Min(ToneAndColor.MinimumAdaptationLuminance)]
        public float displayAdaptationLuminance = 50.0f;
        [Min(1.0f)]
        public float maxDisplayLuminance = 100.0f;
        [Min(0.1f)]
        public float displayGamma = 2.2222f;
        [Range(0.2f, 3.0f)]
        public float relativeStarScale = 1.0f;
        [Range(0.2f, 3.0f)]
        public float absoluteStarScale = 1.0f;

        [Header("Rendering")]
        [Tooltip("The camera that owns the background command buffer. If omitted, a Camera on this object or Camera.main is used.")]
        public Camera targetCamera;
        [Tooltip("BeforeForwardOpaque renders after the camera clear and before scene geometry. Use a solid-color camera clear so a later skybox pass does not cover the stars.")]
        public CameraEvent commandBufferEvent = CameraEvent.BeforeForwardOpaque;
        public Material starMaterial;
        public Texture2D starTexture;

        private readonly List<Mesh> generatedMeshes = new List<Mesh>();
        private readonly List<StarLayerIndex> catalogIndexes = new List<StarLayerIndex>();
        private readonly HashSet<StarLayerIndex> gaiaG18To20CatalogIndexes = new HashSet<StarLayerIndex>();
        private readonly Dictionary<ZoneKey, ZoneMeshCache> zoneCache = new Dictionary<ZoneKey, ZoneMeshCache>();
        private readonly Dictionary<ZoneKey, ZoneLoadRequest> pendingZoneLoads = new Dictionary<ZoneKey, ZoneLoadRequest>();
        private readonly ConcurrentQueue<ZoneLoadResult> completedZoneLoads = new ConcurrentQueue<ZoneLoadResult>();
        private readonly HashSet<ZoneKey> visibleZoneKeys = new HashSet<ZoneKey>();
        private readonly HashSet<ZoneKey> renderableZoneKeys = new HashSet<ZoneKey>();
        private readonly List<ZoneLoadCandidate> visibleZoneOrder = new List<ZoneLoadCandidate>(512);
        private readonly List<ZoneKey> zoneKeysToRemove = new List<ZoneKey>();
        private readonly List<ZoneKey> pendingZoneKeysToCancel = new List<ZoneKey>();
        private readonly List<int> visibleZoneScratch = new List<int>(512);
        private MaterialPropertyBlock starProperties;
        private MaterialPropertyBlock densityProperties;
        private MaterialPropertyBlock milkyWayProperties;
        private Material runtimeMaterial;
        private Material runtimeDensityMaterial;
        private Material runtimeMilkyWayMaterial;
        private Mesh densityMesh;
        private Mesh milkyWayMesh;
        private bool densityVisible;
        private bool milkyWayVisible;
        private bool perceptualMagnitudeCacheValid;
        private PerceptualMagnitudeState cachedPerceptualMagnitudeState;
        private float cachedPerceptualMagnitudeLimit;

        private struct PerceptualMagnitudeState : IEquatable<PerceptualMagnitudeState>
        {
            public float FovDegrees;
            public bool AtmosphereEnabled;
            public int BortleIndex;
            public float WorldAdaptationLuminance;
            public float DisplayAdaptationLuminance;
            public float MaxDisplayLuminance;
            public float DisplayGamma;
            public float RelativeStarScale;
            public float AbsoluteStarScale;

            public bool Equals(PerceptualMagnitudeState other)
            {
                return FovDegrees.Equals(other.FovDegrees) &&
                    AtmosphereEnabled == other.AtmosphereEnabled &&
                    BortleIndex == other.BortleIndex &&
                    WorldAdaptationLuminance.Equals(other.WorldAdaptationLuminance) &&
                    DisplayAdaptationLuminance.Equals(other.DisplayAdaptationLuminance) &&
                    MaxDisplayLuminance.Equals(other.MaxDisplayLuminance) &&
                    DisplayGamma.Equals(other.DisplayGamma) &&
                    RelativeStarScale.Equals(other.RelativeStarScale) &&
                    AbsoluteStarScale.Equals(other.AbsoluteStarScale);
            }
        }
        private CommandBuffer commandBuffer;
        private Camera attachedCamera;
        private CameraEvent attachedCameraEvent;
        private bool loaded;
        private int editorFrameCounter;
        private int catalogGeneration;
        private int completionBudgetFrame = -1;
        private int completedMeshesThisFrame;
        private CancellationTokenSource zoneLoadCancellation;
        private long estimatedZoneMeshCacheBytes;
        private int residentZoneStarCount;
        private int residentZoneMeshCount;

        private const long EstimatedMeshBytesPerStar = 152L;
        private const long EstimatedMeshObjectOverheadBytes = 1024L;

        public int LoadedStarCount { get; private set; }
        public int IndexedCatalogLayerCount { get; private set; }
        public int DeepestIndexedCatalogLevel { get; private set; } = -1;
        public int CurrentMaxSearchLevel { get; private set; } = -1;
        public int CommandBufferDrawCount { get; private set; }
        public float CurrentZoneSearchFovDegrees { get; private set; }
        public int ResidentZoneCount { get { return zoneCache.Count; } }
        public int ResidentZoneStarCount { get { return residentZoneStarCount; } }
        public int ResidentZoneMeshCount { get { return residentZoneMeshCount; } }
        public int PendingZoneLoadCount { get { return pendingZoneLoads.Count; } }
        public long EstimatedZoneMeshCacheBytes { get { return estimatedZoneMeshCacheBytes; } }
        public float CurrentMilkyWayFovWeight { get; private set; }
        public float CurrentMilkyWayBrightness { get; private set; }
        public bool CurrentMilkyWayPassVisible { get { return milkyWayVisible; } }
        public float CurrentUnresolvedBackgroundWeight { get; private set; }
        public float CurrentGaiaG18To20VisibilityWeight { get; private set; }
        public bool CurrentGaiaG18To20PrefetchActive { get; private set; }
        public float CurrentGaiaG18To20MagnitudeLimit { get; private set; } = 18.0f;
        public bool IsTargetDepthMode
        {
            get { return visibleDepthMode == VisibleDepthMode.TargetDepth; }
        }
        public bool IsWorldAdaptationActive
        {
            get { return !IsTargetDepthMode; }
        }
        public float CurrentDeepestVisibleMagnitudeLimit
        {
            get
            {
                return ComputeDeepestVisibleMagnitudeLimit(
                    ActiveGaiaG18To20Mode,
                    currentEffectiveMagnitudeLimit,
                    CurrentGaiaG18To20MagnitudeLimit,
                    CurrentGaiaG18To20VisibilityWeight,
                    enableGaiaG18To20Extension && GaiaG18To20IndexedStarCount > 0);
            }
        }
        public long GaiaPrimaryIndexedStarCount { get; private set; }
        public long GaiaG18ColorSupplementIndexedStarCount { get; private set; }
        public long GaiaG18To20IndexedStarCount { get; private set; }
        public string ResolvedGaiaCatalogExtensionsPath { get; private set; } = "";

        private readonly struct ZoneKey : IEquatable<ZoneKey>
        {
            public readonly int LayerIndex;
            public readonly int ZoneIndex;

            public ZoneKey(int layerIndex, int zoneIndex)
            {
                LayerIndex = layerIndex;
                ZoneIndex = zoneIndex;
            }

            public bool Equals(ZoneKey other)
            {
                return LayerIndex == other.LayerIndex && ZoneIndex == other.ZoneIndex;
            }

            public override bool Equals(object obj)
            {
                return obj is ZoneKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return (LayerIndex * 397) ^ ZoneIndex;
                }
            }
        }

        private readonly struct ZoneLoadCandidate
        {
            public readonly ZoneKey Key;
            public readonly float CenterPriority;

            public ZoneLoadCandidate(ZoneKey key, float centerPriority)
            {
                Key = key;
                CenterPriority = centerPriority;
            }
        }

        private sealed class ZoneMeshCache
        {
            public readonly List<Mesh> Meshes = new List<Mesh>();
            public int LastTouchedFrame;
            public int StarCount;
            public bool Visible;
            public float LoadedThroughMagnitude;
            public uint LoadedRecordCount;
            public bool ReachedEndOfZone;
            public long EstimatedBytes;
        }

        private sealed class ZoneLoadRequest
        {
            private readonly object cancellationLock = new object();
            private CancellationTokenSource cancellation;

            public int Generation;
            public float MagnitudeLimit;
            public uint StartRecordIndex;

            public ZoneLoadRequest(CancellationToken parentToken)
            {
                cancellation = CancellationTokenSource.CreateLinkedTokenSource(parentToken);
            }

            public CancellationToken Token
            {
                get
                {
                    lock (cancellationLock)
                    {
                        return cancellation != null
                            ? cancellation.Token
                            : new CancellationToken(true);
                    }
                }
            }

            public void Cancel()
            {
                lock (cancellationLock)
                {
                    if (cancellation != null && !cancellation.IsCancellationRequested)
                        cancellation.Cancel();
                }
            }

            public void DisposeCancellation()
            {
                lock (cancellationLock)
                {
                    if (cancellation == null)
                        return;

                    cancellation.Dispose();
                    cancellation = null;
                }
            }
        }

        private sealed class ZoneLoadResult
        {
            public ZoneKey Key;
            public int Generation;
            public float MagnitudeLimit;
            public uint StartRecordIndex;
            public uint LoadedRecordCount;
            public bool ReachedEndOfZone;
            public List<CatalogStar> Stars;
            public Exception Error;
        }

        private void MigrateLegacyVisibleDepthMode()
        {
            if (visibleDepthModeMigrated)
                return;

            if (visibleDepthMode == VisibleDepthMode.PerceptualAuto &&
                !legacyUseFovAdaptiveMagnitudeLimit)
            {
                visibleDepthMode = VisibleDepthMode.ManualCap;
            }

            visibleDepthModeMigrated = true;
        }

        private void OnEnable()
        {
            MigrateLegacyVisibleDepthMode();
            EnsurePropertyBlocks();
            EnsureMaterial();
            Camera.onPreCull += HandleCameraPreCull;
            EnsureCommandBufferAttached();
            if (loadOnStart && !loaded && Application.isPlaying)
                ReloadCatalogs();
            ApplyMaterialState();
            RebuildCommandBuffer();
        }

        private void Start()
        {
            MigrateLegacyVisibleDepthMode();
            EnsurePropertyBlocks();
            EnsureMaterial();
            EnsureCommandBufferAttached();
            if (loadOnStart && !loaded)
                ReloadCatalogs();
            ApplyMaterialState();
            RebuildCommandBuffer();
        }

        private void Update()
        {
            EnsureCommandBufferAttached();
            ApplyMaterialState();
            RebuildCommandBuffer();
        }

        private void OnValidate()
        {
            MigrateLegacyVisibleDepthMode();
            maxLoadedMagnitude = Mathf.Max(maxLoadedMagnitude, -2.0f);
            // magnitudeLimit is the requested visible cap. Keep it independent so a
            // temporary reduction of maxLoadedMagnitude can be reversed losslessly.
            starsPerMesh = Mathf.Max(1000, starsPerMesh);
            maxConcurrentZoneLoads = Mathf.Max(1, maxConcurrentZoneLoads);
            maxCompletedZonesPerFrame = Mathf.Max(0, maxCompletedZonesPerFrame);
            magnitudeLoadBucketSize = Mathf.Clamp(magnitudeLoadBucketSize, 0.025f, 0.5f);
            zoneCullingPaddingDegrees = Mathf.Clamp(zoneCullingPaddingDegrees, 0.0f, 10.0f);
            zoneCacheFrameRetention = Mathf.Max(-1, zoneCacheFrameRetention);
            zoneMeshCacheBudgetMegabytes = Mathf.Max(0, zoneMeshCacheBudgetMegabytes);
            gaiaG18To20FixedRadiusPixels = Mathf.Max(0.01f, gaiaG18To20FixedRadiusPixels);
            gaiaG18To20FixedLuminance = Mathf.Max(0.000001f, gaiaG18To20FixedLuminance);
            gaiaG18To20VisibilityFovDegrees = Mathf.Max(0.1f, gaiaG18To20VisibilityFovDegrees);
            gaiaG18To20PrefetchFovDegrees = Mathf.Max(
                gaiaG18To20VisibilityFovDegrees,
                gaiaG18To20PrefetchFovDegrees);
            boundedFaintMagnitude = Mathf.Max(boundedBrightMagnitude + 0.01f, boundedFaintMagnitude);
            boundedMinRadiusPixels = Mathf.Max(0.01f, boundedMinRadiusPixels);
            boundedMaxRadiusPixels = Mathf.Max(boundedMinRadiusPixels, boundedMaxRadiusPixels);
            deepFovFullDegrees = Mathf.Max(0.1f, deepFovFullDegrees);
            deepFovStartDegrees = Mathf.Max(deepFovFullDegrees + 0.01f, deepFovStartDegrees);
            deepSizeFullMagnitude = Mathf.Max(deepSizeStartMagnitude + 0.01f, deepSizeFullMagnitude);
            deepMinRadiusPixels = Mathf.Max(boundedMinRadiusPixels, deepMinRadiusPixels);
            deepSizeStartRadiusPixels = Mathf.Max(deepMinRadiusPixels, deepSizeStartRadiusPixels);
            deepExposureFullMagnitude = Mathf.Max(deepExposureStartMagnitude + 0.01f, deepExposureFullMagnitude);
            deepExposureStops = Mathf.Max(0.0f, deepExposureStops);
            hierarchyFullMagnitude = Mathf.Max(hierarchyStartMagnitude + 0.01f, hierarchyFullMagnitude);
            faintLuminanceCap = Mathf.Clamp(faintLuminanceCap, 0.01f, 1.0f);
            targetDepthMinRadiusPixels = Mathf.Max(0.25f, targetDepthMinRadiusPixels);
            targetDepthMinLuminance = Mathf.Clamp(targetDepthMinLuminance, 0.001f, 1.0f);
            worldAdaptationLuminance = Mathf.Max(
                ToneAndColor.MinimumAdaptationLuminance,
                worldAdaptationLuminance);
            displayAdaptationLuminance = Mathf.Max(
                ToneAndColor.MinimumAdaptationLuminance,
                displayAdaptationLuminance);
            milkyWayIntensity = Mathf.Max(0.0f, milkyWayIntensity);
            milkyWaySaturation = Mathf.Max(0.0f, milkyWaySaturation);
            milkyWayFadeMinFovDegrees = Mathf.Max(0.1f, milkyWayFadeMinFovDegrees);
            milkyWayFadeMaxFovDegrees = Mathf.Max(
                milkyWayFadeMinFovDegrees + 0.01f,
                milkyWayFadeMaxFovDegrees);
            unresolvedFadeStartFovDegrees = Mathf.Clamp(unresolvedFadeStartFovDegrees, 0.1f, 179.99f);
            unresolvedFadeFullFovDegrees = Mathf.Clamp(
                unresolvedFadeFullFovDegrees,
                unresolvedFadeStartFovDegrees + 0.01f,
                180.0f);
            unresolvedMagnitudeBlendWidth = Mathf.Max(0.01f, unresolvedMagnitudeBlendWidth);
            unresolvedRadianceStrength = Mathf.Max(0.0f, unresolvedRadianceStrength);
            EnsureCommandBufferAttached();
            ApplyMaterialState();
            RebuildCommandBuffer();
        }

        private void HandleCameraPreCull(Camera camera)
        {
            if (camera == null || camera != ResolveTargetCamera())
                return;

            EnsureCommandBufferAttached();
            ApplyMaterialState();
            RebuildCommandBuffer();
        }

        [ContextMenu("Reload StarSky Catalog")]
        public void ReloadCatalogs()
        {
            EnsureMaterial();

            string extensionsRoot = ResolveGaiaCatalogExtensionsRoot();
            string runtimeRoot = Path.Combine(extensionsRoot, "runtime");
            var nextCatalogIndexes = new List<StarLayerIndex>();
            var nextGaiaG18To20CatalogIndexes = new HashSet<StarLayerIndex>();

            List<StarLayerIndex> primaryIndexes = StarCatalog.LoadGaiaRuntimeCatalogIndexes(
                Path.Combine(runtimeRoot, "unified_j2000"),
                maxLoadedMagnitude,
                Debug.Log,
                "gaia-g-lt-18-primary-mixed");
            nextCatalogIndexes.AddRange(primaryIndexes);
            long primaryStarCount = SumIndexedStars(primaryIndexes);
            long colorSupplementStarCount = AppendOptionalGaiaExtensionIndexes(
                nextCatalogIndexes,
                null,
                enableGaiaG18ColorSupplement,
                Path.Combine(runtimeRoot, "gaia_g_lt_18_color_supplement"),
                "gaia-g-lt-18-color-supplement",
                "Gaia G<18 colour supplement");
            long deepExtensionStarCount = AppendOptionalGaiaExtensionIndexes(
                nextCatalogIndexes,
                nextGaiaG18To20CatalogIndexes,
                enableGaiaG18To20Extension,
                Path.Combine(runtimeRoot, "gaia_g_18_20"),
                "gaia-g-18-to-20",
                "Gaia 18<=G<=20 extension");

            ClearGeneratedObjects();
            catalogIndexes.AddRange(nextCatalogIndexes);
            gaiaG18To20CatalogIndexes.UnionWith(nextGaiaG18To20CatalogIndexes);
            GaiaPrimaryIndexedStarCount = primaryStarCount;
            GaiaG18ColorSupplementIndexedStarCount = colorSupplementStarCount;
            GaiaG18To20IndexedStarCount = deepExtensionStarCount;
            ResolvedGaiaCatalogExtensionsPath = extensionsRoot;

            long totalStars = 0;
            for (int i = 0; i < catalogIndexes.Count; i++)
            {
                totalStars += catalogIndexes[i].TotalStars;
                DeepestIndexedCatalogLevel = Mathf.Max(DeepestIndexedCatalogLevel, catalogIndexes[i].Level);
            }
            IndexedCatalogLayerCount = catalogIndexes.Count;
            LoadedStarCount = totalStars > int.MaxValue ? int.MaxValue : (int)totalStars;
            loaded = true;
            ApplyMaterialState();
            RebuildCommandBuffer();
        }

        private void EnsureMaterial()
        {
            if (starTexture == null)
                starTexture = Resources.Load<Texture2D>("StarSkyStarHalo");
            if (milkyWayTexture == null)
                milkyWayTexture = Resources.Load<Texture2D>("StarSkyMilkyWay");
            if (unresolvedStarRadianceTexture == null)
                unresolvedStarRadianceTexture = Resources.Load<Texture2D>("StarSkyUnresolvedStarRadiance");

            if (starMaterial != null)
                return;

            Shader shader = Shader.Find("StarSky/Star Billboard");
            if (shader == null)
                return;

            if (runtimeMaterial == null)
            {
                runtimeMaterial = new Material(shader)
                {
                    name = "Runtime StarSky Star Billboard"
                };
            }

            starMaterial = runtimeMaterial;
        }

        private void ApplyMaterialState()
        {
            if (starMaterial == null)
                return;

            EnsurePropertyBlocks();
            starProperties.Clear();
            if (starTexture != null)
                starProperties.SetTexture(StarTextureId, starTexture);

            currentPerceptualMagnitudeLimit = GetPerceptualMagnitudeLimit();
            currentEffectiveMagnitudeLimit = GetEffectiveMagnitudeLimit(currentPerceptualMagnitudeLimit);
            CurrentGaiaG18To20MagnitudeLimit = GetGaiaG18To20MagnitudeLimit();
            CurrentGaiaG18To20PrefetchActive = GetGaiaG18To20PrefetchActive();
            CurrentGaiaG18To20VisibilityWeight = GetGaiaG18To20VisibilityWeight();
            CurrentUnresolvedBackgroundWeight =
                useWideFieldUnresolvedStars && unresolvedStarRadianceTexture != null
                    ? ComputeUnresolvedBackgroundWeight(
                        fovDegrees,
                        unresolvedFadeStartFovDegrees,
                        unresolvedFadeFullFovDegrees,
                        useUnresolvedFovFade)
                    : 0.0f;
            Vector2 viewportSize = GetViewportSize();
            float viewportDiameter = Mathf.Max(1.0f, Mathf.Min(viewportSize.x, viewportSize.y));
            starProperties.SetFloat(ProjectionModeId, (float)projection);
            starProperties.SetFloat(FovDegreesId, Mathf.Max(0.1f, fovDegrees));
            starProperties.SetFloat(MagnitudeLimitId, currentEffectiveMagnitudeLimit);
            starProperties.SetFloat(VisibleDepthModeId, (float)visibleDepthMode);
            starProperties.SetFloat(PointScaleId, pointScale);
            starProperties.SetFloat(StarSizeModeId, (float)starSizeMode);
            starProperties.SetFloat(BoundedBrightMagnitudeId, boundedBrightMagnitude);
            starProperties.SetFloat(BoundedFaintMagnitudeId, Mathf.Max(boundedBrightMagnitude + 0.01f, boundedFaintMagnitude));
            starProperties.SetFloat(BoundedMinRadiusId, Mathf.Max(0.01f, boundedMinRadiusPixels));
            starProperties.SetFloat(BoundedMaxRadiusId, Mathf.Max(boundedMinRadiusPixels, boundedMaxRadiusPixels));
            starProperties.SetFloat(AdaptiveDeepStarsEnabledId, useFovAdaptiveDeepStars ? 1.0f : 0.0f);
            starProperties.SetFloat(DeepFovStartId, Mathf.Max(deepFovFullDegrees + 0.01f, deepFovStartDegrees));
            starProperties.SetFloat(DeepFovFullId, Mathf.Max(0.1f, deepFovFullDegrees));
            starProperties.SetFloat(DeepSizeStartMagnitudeId, deepSizeStartMagnitude);
            starProperties.SetFloat(DeepSizeFullMagnitudeId, Mathf.Max(deepSizeStartMagnitude + 0.01f, deepSizeFullMagnitude));
            starProperties.SetFloat(DeepSizeStartRadiusId, Mathf.Max(deepMinRadiusPixels, deepSizeStartRadiusPixels));
            starProperties.SetFloat(DeepMinRadiusId, Mathf.Max(boundedMinRadiusPixels, deepMinRadiusPixels));
            starProperties.SetFloat(DeepExposureStartMagnitudeId, deepExposureStartMagnitude);
            starProperties.SetFloat(DeepExposureFullMagnitudeId, Mathf.Max(deepExposureStartMagnitude + 0.01f, deepExposureFullMagnitude));
            starProperties.SetFloat(DeepExposureStopsId, Mathf.Max(0.0f, deepExposureStops));
            starProperties.SetFloat(PreserveStarHierarchyId, preserveStarHierarchy ? 1.0f : 0.0f);
            starProperties.SetFloat(HierarchyStartMagnitudeId, hierarchyStartMagnitude);
            starProperties.SetFloat(HierarchyFullMagnitudeId, Mathf.Max(hierarchyStartMagnitude + 0.01f, hierarchyFullMagnitude));
            starProperties.SetFloat(FaintLuminanceCapId, Mathf.Clamp(faintLuminanceCap, 0.01f, 1.0f));
            starProperties.SetFloat(TargetDepthMinRadiusId, Mathf.Max(0.25f, targetDepthMinRadiusPixels));
            starProperties.SetFloat(TargetDepthMinLuminanceId, Mathf.Clamp(targetDepthMinLuminance, 0.001f, 1.0f));
            starProperties.SetFloat(UnresolvedBackgroundWeightId, CurrentUnresolvedBackgroundWeight);
            starProperties.SetFloat(UnresolvedPointCutoffId, unresolvedPointCutoffMagnitude);
            starProperties.SetFloat(UnresolvedMagnitudeBlendWidthId, Mathf.Max(0.01f, unresolvedMagnitudeBlendWidth));
            starProperties.SetFloat(
                GaiaG18To20FixedAppearanceEnabledId,
                GaiaG18To20IndexedStarCount > 0 ? 1.0f : 0.0f);
            starProperties.SetFloat(GaiaG18To20FixedRadiusId, Mathf.Max(0.01f, gaiaG18To20FixedRadiusPixels));
            starProperties.SetFloat(GaiaG18To20FixedLuminanceId, Mathf.Max(0.0f, gaiaG18To20FixedLuminance));
            starProperties.SetFloat(GaiaG18To20VisibilityWeightId, CurrentGaiaG18To20VisibilityWeight);
            starProperties.SetFloat(GaiaG18To20MagnitudeLimitId, CurrentGaiaG18To20MagnitudeLimit);
            starProperties.SetFloat(ViewportDiameterId, viewportDiameter);
            starProperties.SetVector(ViewportSizeId, new Vector4(viewportSize.x, viewportSize.y, 0.0f, 0.0f));
            starProperties.SetMatrix(ViewRotationId, BuildViewRotation());
            ToneAndColor.ApplyToneUniforms(
                starProperties,
                fovDegrees,
                atmosphereEnabled,
                bortleIndex,
                GetActiveWorldAdaptationLuminance(),
                displayAdaptationLuminance,
                maxDisplayLuminance,
                displayGamma,
                GetActiveRelativeStarScale(),
                GetActiveAbsoluteStarScale());

            UpdateMilkyWayRenderer();

            UpdateDensityRenderer();
            UpdateStreamedZones();
        }

        private float GetPerceptualMagnitudeLimit()
        {
            var state = new PerceptualMagnitudeState
            {
                FovDegrees = fovDegrees,
                AtmosphereEnabled = atmosphereEnabled,
                BortleIndex = bortleIndex,
                WorldAdaptationLuminance = worldAdaptationLuminance,
                DisplayAdaptationLuminance = displayAdaptationLuminance,
                MaxDisplayLuminance = maxDisplayLuminance,
                DisplayGamma = displayGamma,
                RelativeStarScale = relativeStarScale,
                AbsoluteStarScale = absoluteStarScale
            };

            if (!perceptualMagnitudeCacheValid || !cachedPerceptualMagnitudeState.Equals(state))
            {
                cachedPerceptualMagnitudeLimit = ToneAndColor.ComputeLimitMagnitude(
                    state.FovDegrees,
                    state.AtmosphereEnabled,
                    state.BortleIndex,
                    state.WorldAdaptationLuminance,
                    state.DisplayAdaptationLuminance,
                    state.MaxDisplayLuminance,
                    state.DisplayGamma,
                    state.RelativeStarScale,
                    state.AbsoluteStarScale);
                cachedPerceptualMagnitudeState = state;
                perceptualMagnitudeCacheValid = true;
            }

            return cachedPerceptualMagnitudeLimit;
        }

        private float GetEffectiveMagnitudeLimit(float perceptualMagnitudeLimit)
        {
            return ComputeEffectiveMagnitudeLimit(
                visibleDepthMode,
                magnitudeLimit,
                perceptualMagnitudeLimit,
                maxLoadedMagnitude);
        }

        public static float ComputeEffectiveMagnitudeLimit(
            VisibleDepthMode mode,
            float requestedMagnitudeLimit,
            float perceptualMagnitudeLimit,
            float loadedMagnitudeLimit)
        {
            switch (mode)
            {
                case VisibleDepthMode.ManualCap:
                    return Mathf.Min(requestedMagnitudeLimit, perceptualMagnitudeLimit, loadedMagnitudeLimit);
                case VisibleDepthMode.TargetDepth:
                    return Mathf.Min(requestedMagnitudeLimit, loadedMagnitudeLimit);
                default:
                    return Mathf.Min(perceptualMagnitudeLimit, loadedMagnitudeLimit);
            }
        }

        private float GetGaiaG18To20MagnitudeLimit()
        {
            if (!enableGaiaG18To20Extension ||
                GaiaG18To20IndexedStarCount <= 0)
            {
                return 18.0f;
            }

            return ComputeGaiaG18To20MagnitudeLimit(
                ActiveGaiaG18To20Mode,
                currentEffectiveMagnitudeLimit,
                magnitudeLimit,
                maxLoadedMagnitude,
                true);
        }

        public static float ComputeGaiaG18To20MagnitudeLimit(
            GaiaG18To20Mode mode,
            float effectiveMagnitudeLimit,
            float requestedMagnitudeLimit,
            float loadedMagnitudeLimit,
            bool datasetAvailable = true)
        {
            if (!datasetAvailable)
                return 18.0f;

            float modeLimit = mode == GaiaG18To20Mode.FovGatedTier
                ? requestedMagnitudeLimit
                : effectiveMagnitudeLimit;
            return Mathf.Min(modeLimit, loadedMagnitudeLimit, 20.0f);
        }

        public static float ComputeDeepestVisibleMagnitudeLimit(
            GaiaG18To20Mode mode,
            float effectiveMagnitudeLimit,
            float gaiaG18To20MagnitudeLimit,
            float gaiaG18To20VisibilityWeight,
            bool datasetAvailable = true)
        {
            bool fullTierVisible = datasetAvailable &&
                mode == GaiaG18To20Mode.FovGatedTier &&
                gaiaG18To20VisibilityWeight > 0.5f;
            return fullTierVisible
                ? Mathf.Max(effectiveMagnitudeLimit, gaiaG18To20MagnitudeLimit)
                : effectiveMagnitudeLimit;
        }

        private bool GetGaiaG18To20PrefetchActive()
        {
            return UsesFovGatedGaiaG18To20Mode &&
                CurrentGaiaG18To20MagnitudeLimit > 18.001f &&
                fovDegrees <= gaiaG18To20PrefetchFovDegrees;
        }

        private float GetGaiaG18To20VisibilityWeight()
        {
            if (!UsesFovGatedGaiaG18To20Mode)
            {
                return enableGaiaG18To20Extension &&
                    GaiaG18To20IndexedStarCount > 0 &&
                    CurrentGaiaG18To20MagnitudeLimit >= 18.0f
                        ? 1.0f
                        : 0.0f;
            }

            return ComputeGaiaG18To20VisibilityWeight(
                fovDegrees,
                gaiaG18To20VisibilityFovDegrees,
                CurrentGaiaG18To20PrefetchActive);
        }

        public static float ComputeGaiaG18To20VisibilityWeight(
            float fovDegrees,
            float visibilityFovDegrees,
            bool datasetAvailable = true)
        {
            if (!datasetAvailable)
                return 0.0f;
            return fovDegrees <= Mathf.Max(0.1f, visibilityFovDegrees) ? 1.0f : 0.0f;
        }

        public static float ComputeUnresolvedBackgroundWeight(
            float fovDegrees,
            float fadeStartFovDegrees,
            float fadeFullFovDegrees)
        {
            return ComputeUnresolvedBackgroundWeight(
                fovDegrees,
                fadeStartFovDegrees,
                fadeFullFovDegrees,
                true);
        }

        public static float ComputeUnresolvedBackgroundWeight(
            float fovDegrees,
            float fadeStartFovDegrees,
            float fadeFullFovDegrees,
            bool useFovFade)
        {
            if (!useFovFade)
                return 1.0f;

            float start = Mathf.Max(0.1f, fadeStartFovDegrees);
            float full = Mathf.Max(start + 0.0001f, fadeFullFovDegrees);
            float t = Mathf.Clamp01((fovDegrees - start) / (full - start));
            return t * t * (3.0f - 2.0f * t);
        }

        public static float ComputeMilkyWayFovWeight(
            float fovDegrees,
            float fadeMinFovDegrees,
            float fadeMaxFovDegrees)
        {
            float minFov = Mathf.Max(0.0f, fadeMinFovDegrees);
            float maxFov = Mathf.Max(minFov + 0.0001f, fadeMaxFovDegrees);
            return Mathf.Clamp01((fovDegrees - minFov) / (maxFov - minFov));
        }

        public static Vector2 ComputeMilkyWayTextureCoordinates(Vector3 j2000Direction)
        {
            Vector3 direction = j2000Direction.sqrMagnitude > 0.0f
                ? j2000Direction.normalized
                : Vector3.right;
            float longitude = Mathf.Atan2(direction.x, direction.y);
            float u = Mathf.Repeat(longitude / (2.0f * Mathf.PI), 1.0f);
            float v = Mathf.Asin(Mathf.Clamp(direction.z, -1.0f, 1.0f)) / Mathf.PI + 0.5f;
            return new Vector2(u, v);
        }

        public static float ComputeUnresolvedMagnitudeWeight(
            float magnitude,
            float pointCutoffMagnitude,
            float magnitudeBlendWidth)
        {
            float width = Mathf.Max(0.0001f, magnitudeBlendWidth);
            float transitionStart = pointCutoffMagnitude - width;
            float t = Mathf.Clamp01((magnitude - transitionStart) / width);
            return t * t * (3.0f - 2.0f * t);
        }

        public static float ComputeUnresolvedPointWeight(
            float magnitude,
            float backgroundWeight,
            float pointCutoffMagnitude,
            float magnitudeBlendWidth)
        {
            float magnitudeWeight = ComputeUnresolvedMagnitudeWeight(
                magnitude,
                pointCutoffMagnitude,
                magnitudeBlendWidth);
            return 1.0f - Mathf.Clamp01(backgroundWeight) * magnitudeWeight;
        }

        private bool IsAsyncZoneLoadingActive
        {
            get { return useAsyncZoneLoading && Application.isPlaying; }
        }

        private string ResolveGaiaCatalogExtensionsRoot()
        {
            if (!string.IsNullOrWhiteSpace(gaiaCatalogExtensionsPath))
            {
                return ValidateGaiaCatalogExtensionsRoot(
                    gaiaCatalogExtensionsPath,
                    nameof(gaiaCatalogExtensionsPath));
            }

            const string environmentVariable = "STARSKY_GAIA_CATALOG_EXTENSIONS_PATH";
            string environmentPath = Environment.GetEnvironmentVariable(environmentVariable);
            if (!string.IsNullOrWhiteSpace(environmentPath))
                return ValidateGaiaCatalogExtensionsRoot(environmentPath, environmentVariable);

            DirectoryInfo projectDirectory = Directory.GetParent(Application.dataPath);
            if (projectDirectory != null)
            {
                string workspaceCandidate = Path.GetFullPath(Path.Combine(
                    projectDirectory.FullName,
                    "..",
                    "GaiaCatalogExtensions"));
                string manifestPath = GetPrimaryManifestPath(workspaceCandidate);
                if (File.Exists(manifestPath))
                    return workspaceCandidate;
            }

            throw new InvalidOperationException(
                "No GaiaCatalogExtensions root is configured. Set " +
                "StarSkyRenderer.gaiaCatalogExtensionsPath or " +
                "STARSKY_GAIA_CATALOG_EXTENSIONS_PATH.");
        }

        private static string ValidateGaiaCatalogExtensionsRoot(string path, string sourceName)
        {
            if (!Path.IsPathRooted(path))
            {
                throw new InvalidDataException(string.Format(
                    "{0} must contain an absolute GaiaCatalogExtensions root path.",
                    sourceName));
            }

            string root = Path.GetFullPath(path);
            string manifestPath = GetPrimaryManifestPath(root);
            if (!File.Exists(manifestPath))
            {
                throw new FileNotFoundException(
                    "The GaiaCatalogExtensions root is missing runtime/unified_j2000/gaiaRuntimeCatalog.json.",
                    manifestPath);
            }
            return root;
        }

        private static string GetPrimaryManifestPath(string root)
        {
            return Path.Combine(root, "runtime", "unified_j2000", "gaiaRuntimeCatalog.json");
        }

        private long AppendOptionalGaiaExtensionIndexes(
            ICollection<StarLayerIndex> destination,
            ISet<StarLayerIndex> registeredIndexes,
            bool enabled,
            string directory,
            string expectedDatasetId,
            string displayName)
        {
            if (!enabled)
                return 0;

            string manifestPath = Path.Combine(directory, "gaiaRuntimeCatalog.json");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning(string.Format(
                    "Optional {0} is enabled, but its runtime manifest was not found at {1}.",
                    displayName,
                    manifestPath),
                    this);
                return 0;
            }

            List<StarLayerIndex> indexes = StarCatalog.LoadGaiaRuntimeCatalogIndexes(
                directory,
                maxLoadedMagnitude,
                Debug.Log,
                expectedDatasetId,
                false);
            long totalStars = 0;
            for (int i = 0; i < indexes.Count; i++)
            {
                destination.Add(indexes[i]);
                registeredIndexes?.Add(indexes[i]);
                totalStars += indexes[i].TotalStars;
            }
            Debug.Log(string.Format(
                "Enabled optional {0}: {1:n0} indexed stars across {2} runtime layers.",
                displayName,
                totalStars,
                indexes.Count),
                this);
            return totalStars;
        }

        private static long SumIndexedStars(IReadOnlyList<StarLayerIndex> indexes)
        {
            long totalStars = 0;
            for (int i = 0; i < indexes.Count; i++)
                totalStars += indexes[i].TotalStars;
            return totalStars;
        }

        private void UpdateStreamedZones()
        {
            if (!loaded || catalogIndexes.Count == 0)
                return;

            int currentFrame = Application.isPlaying ? Time.frameCount : ++editorFrameCounter;
            visibleZoneKeys.Clear();
            renderableZoneKeys.Clear();
            visibleZoneOrder.Clear();

            Vector3 viewCenter = SphericalToRect(
                centerRightAscensionDegrees * Mathf.Deg2Rad,
                centerDeclinationDegrees * Mathf.Deg2Rad).normalized;
            Vector2 viewportSize = GetViewportSize();
            CurrentZoneSearchFovDegrees = ComputeViewportSearchFovDegrees(
                projection,
                fovDegrees,
                viewportSize.x,
                viewportSize.y);
            CurrentMaxSearchLevel = -1;

            for (int layerIndex = 0; layerIndex < catalogIndexes.Count; layerIndex++)
            {
                StarLayerIndex layer = catalogIndexes[layerIndex];
                bool renderLayer = ShouldRenderPointLayer(layer);
                if (!renderLayer && !ShouldStreamPointLayer(layer))
                    continue;
                CurrentMaxSearchLevel = Mathf.Max(CurrentMaxSearchLevel, layer.Level);

                GeodesicGrid.SearchVisibleZones(
                    layer.Level,
                    viewCenter,
                    CurrentZoneSearchFovDegrees,
                    zoneCullingPaddingDegrees,
                    visibleZoneScratch);

                int globalZone = layer.GlobalZoneIndex;
                if (globalZone >= 0 && globalZone < layer.ZoneCount && layer.ZoneSizes[globalZone] > 0)
                    visibleZoneScratch.Add(globalZone);

                for (int i = 0; i < visibleZoneScratch.Count; i++)
                {
                    int zoneIndex = visibleZoneScratch[i];
                    if (zoneIndex < 0 || zoneIndex >= layer.ZoneCount || layer.ZoneSizes[zoneIndex] == 0)
                        continue;

                    var key = new ZoneKey(layerIndex, zoneIndex);
                    if (visibleZoneKeys.Add(key))
                    {
                        visibleZoneOrder.Add(new ZoneLoadCandidate(
                            key,
                            GetZoneCenterPriority(layer, zoneIndex, viewCenter)));
                    }
                    if (renderLayer)
                        renderableZoneKeys.Add(key);
                }
            }

            visibleZoneOrder.Sort(CompareZoneLoadCandidates);
            CancelOffscreenZoneLoads();
            ProcessCompletedZoneLoads(currentFrame);

            int loadsRemaining = maxNewZonesPerFrame <= 0 ? int.MaxValue : maxNewZonesPerFrame;
            for (int i = 0; i < visibleZoneOrder.Count; i++)
            {
                ZoneKey key = visibleZoneOrder[i].Key;
                StarLayerIndex layer = catalogIndexes[key.LayerIndex];
                float magnitudeLimitForLayer = GetLayerMagnitudeLimit(layer);
                zoneCache.TryGetValue(key, out ZoneMeshCache cached);
                if (cached != null)
                {
                    cached.LastTouchedFrame = currentFrame;
                    SetCacheActive(cached, renderableZoneKeys.Contains(key));
                }

                if (!TryGetZoneLoadTarget(
                        layer,
                        key.ZoneIndex,
                        magnitudeLimitForLayer,
                        cached,
                        out float magnitudeLimitForLoad))
                {
                    continue;
                }

                if (pendingZoneLoads.ContainsKey(key) || loadsRemaining <= 0)
                    continue;

                uint startRecordIndex = cached != null ? cached.LoadedRecordCount : 0;

                if (IsAsyncZoneLoadingActive)
                {
                    if (pendingZoneLoads.Count >= Mathf.Max(1, maxConcurrentZoneLoads))
                        continue;
                    ScheduleZoneLoad(key, startRecordIndex, magnitudeLimitForLoad);
                }
                else
                {
                    StarZoneReadResult readResult = StarCatalog.LoadZoneRange(
                        layer,
                        key.ZoneIndex,
                        startRecordIndex,
                        magnitudeLimitForLoad);
                    AppendZoneMeshes(
                        key,
                        readResult.Stars,
                        currentFrame,
                        startRecordIndex,
                        readResult.LoadedRecordCount,
                        magnitudeLimitForLoad,
                        readResult.ReachedEndOfZone,
                        gaiaG18To20CatalogIndexes.Contains(layer));
                }

                loadsRemaining--;
            }

            zoneKeysToRemove.Clear();
            foreach (KeyValuePair<ZoneKey, ZoneMeshCache> pair in zoneCache)
            {
                if (visibleZoneKeys.Contains(pair.Key))
                    continue;

                SetCacheActive(pair.Value, false);
                if (zoneCacheFrameRetention >= 0 &&
                    currentFrame - pair.Value.LastTouchedFrame > zoneCacheFrameRetention)
                {
                    zoneKeysToRemove.Add(pair.Key);
                }
            }

            for (int i = 0; i < zoneKeysToRemove.Count; i++)
                DestroyCachedZone(zoneKeysToRemove[i]);

            EnforceZoneMeshCacheBudget();
        }

        private static int CompareZoneLoadCandidates(ZoneLoadCandidate left, ZoneLoadCandidate right)
        {
            int priorityOrder = right.CenterPriority.CompareTo(left.CenterPriority);
            if (priorityOrder != 0)
                return priorityOrder;

            int layerOrder = left.Key.LayerIndex.CompareTo(right.Key.LayerIndex);
            return layerOrder != 0
                ? layerOrder
                : left.Key.ZoneIndex.CompareTo(right.Key.ZoneIndex);
        }

        private static float GetZoneCenterPriority(
            StarLayerIndex layer,
            int zoneIndex,
            Vector3 viewCenter)
        {
            if (zoneIndex == layer.GlobalZoneIndex)
                return 2.0f;

            return GeodesicGrid.TryGetZoneCenter(layer.Level, zoneIndex, out Vector3 zoneCenter)
                ? Vector3.Dot(viewCenter, zoneCenter)
                : -2.0f;
        }

        private void CancelOffscreenZoneLoads()
        {
            if (pendingZoneLoads.Count == 0)
                return;

            pendingZoneKeysToCancel.Clear();
            foreach (KeyValuePair<ZoneKey, ZoneLoadRequest> pair in pendingZoneLoads)
            {
                if (!visibleZoneKeys.Contains(pair.Key))
                    pendingZoneKeysToCancel.Add(pair.Key);
            }

            for (int i = 0; i < pendingZoneKeysToCancel.Count; i++)
            {
                ZoneKey key = pendingZoneKeysToCancel[i];
                if (!pendingZoneLoads.TryGetValue(key, out ZoneLoadRequest request))
                    continue;

                pendingZoneLoads.Remove(key);
                request.Cancel();
            }
        }

        private bool TryGetZoneLoadTarget(
            StarLayerIndex layer,
            int zoneIndex,
            float requestedMagnitudeLimit,
            ZoneMeshCache cached,
            out float magnitudeLimitForLoad)
        {
            magnitudeLimitForLoad = 0.0f;
            if (cached != null &&
                (cached.ReachedEndOfZone || cached.LoadedRecordCount >= layer.ZoneSizes[zoneIndex]))
            {
                return false;
            }

            float requiredMagnitudeLimit = requestedMagnitudeLimit;
            bool hasZoneMagnitudeRange = layer.TryGetZoneMagnitudeRange(
                zoneIndex,
                out float zoneMinMagnitude,
                out float zoneMaxMagnitude);
            if (hasZoneMagnitudeRange)
            {
                if (requiredMagnitudeLimit + 0.001f < zoneMinMagnitude)
                    return false;
                requiredMagnitudeLimit = Mathf.Min(requiredMagnitudeLimit, zoneMaxMagnitude);
            }
            else if (!float.IsPositiveInfinity(layer.MaxMagnitude))
            {
                requiredMagnitudeLimit = Mathf.Min(requiredMagnitudeLimit, layer.MaxMagnitude);
            }

            if (cached != null &&
                requiredMagnitudeLimit <= cached.LoadedThroughMagnitude + 0.001f)
            {
                return false;
            }

            float bucketSize = Mathf.Max(0.001f, magnitudeLoadBucketSize);
            magnitudeLimitForLoad = Mathf.Ceil(requiredMagnitudeLimit / bucketSize) * bucketSize;
            magnitudeLimitForLoad = Mathf.Max(requiredMagnitudeLimit, magnitudeLimitForLoad);
            if (hasZoneMagnitudeRange)
                magnitudeLimitForLoad = Mathf.Min(magnitudeLimitForLoad, zoneMaxMagnitude);
            else if (!float.IsPositiveInfinity(layer.MaxMagnitude))
                magnitudeLimitForLoad = Mathf.Min(magnitudeLimitForLoad, layer.MaxMagnitude);
            magnitudeLimitForLoad = Mathf.Min(magnitudeLimitForLoad, maxLoadedMagnitude);
            return cached == null ||
                magnitudeLimitForLoad > cached.LoadedThroughMagnitude + 0.001f;
        }

        private void ScheduleZoneLoad(
            ZoneKey key,
            uint startRecordIndex,
            float magnitudeLimitForLoad)
        {
            StarLayerIndex layer = catalogIndexes[key.LayerIndex];
            int generation = catalogGeneration;
            var request = new ZoneLoadRequest(EnsureZoneLoadCancellation().Token)
            {
                Generation = generation,
                MagnitudeLimit = magnitudeLimitForLoad,
                StartRecordIndex = startRecordIndex
            };
            CancellationToken token = request.Token;
            pendingZoneLoads.Add(key, request);

            Task.Run(() =>
            {
                try
                {
                    token.ThrowIfCancellationRequested();
                    StarZoneReadResult readResult = StarCatalog.LoadZoneRange(
                        layer,
                        key.ZoneIndex,
                        startRecordIndex,
                        magnitudeLimitForLoad,
                        0,
                        token);
                    token.ThrowIfCancellationRequested();
                    completedZoneLoads.Enqueue(new ZoneLoadResult
                    {
                        Key = key,
                        Generation = generation,
                        MagnitudeLimit = magnitudeLimitForLoad,
                        StartRecordIndex = startRecordIndex,
                        LoadedRecordCount = readResult.LoadedRecordCount,
                        ReachedEndOfZone = readResult.ReachedEndOfZone,
                        Stars = readResult.Stars
                    });
                }
                catch (OperationCanceledException)
                {
                    // Catalog reloads and component shutdown intentionally cancel outstanding reads.
                }
                catch (Exception exception)
                {
                    if (!token.IsCancellationRequested)
                    {
                        completedZoneLoads.Enqueue(new ZoneLoadResult
                        {
                            Key = key,
                            Generation = generation,
                            MagnitudeLimit = magnitudeLimitForLoad,
                            StartRecordIndex = startRecordIndex,
                            Error = exception
                        });
                    }
                }
                finally
                {
                    request.DisposeCancellation();
                }
            });
        }

        private void ProcessCompletedZoneLoads(int currentFrame)
        {
            if (completionBudgetFrame != currentFrame)
            {
                completionBudgetFrame = currentFrame;
                completedMeshesThisFrame = 0;
            }

            int meshBuildBudget = maxCompletedZonesPerFrame <= 0
                ? int.MaxValue
                : Mathf.Max(0, maxCompletedZonesPerFrame - completedMeshesThisFrame);
            while (meshBuildBudget > 0 && completedZoneLoads.TryDequeue(out ZoneLoadResult result))
            {
                if (result.Generation != catalogGeneration)
                    continue;

                if (!pendingZoneLoads.TryGetValue(result.Key, out ZoneLoadRequest request) ||
                    request.Generation != result.Generation ||
                    request.StartRecordIndex != result.StartRecordIndex ||
                    Mathf.Abs(request.MagnitudeLimit - result.MagnitudeLimit) > 0.001f)
                {
                    continue;
                }

                pendingZoneLoads.Remove(result.Key);
                if (result.Error != null)
                {
                    Debug.LogException(result.Error, this);
                    continue;
                }

                if (!visibleZoneKeys.Contains(result.Key) || result.Stars == null)
                    continue;

                if (zoneCache.TryGetValue(result.Key, out ZoneMeshCache cached))
                {
                    if (cached.LoadedRecordCount != result.StartRecordIndex)
                        continue;
                }
                else if (result.StartRecordIndex != 0)
                {
                    continue;
                }

                int addedMeshCount = AppendZoneMeshes(
                    result.Key,
                    result.Stars,
                    currentFrame,
                    result.StartRecordIndex,
                    result.LoadedRecordCount,
                    result.MagnitudeLimit,
                    result.ReachedEndOfZone,
                    gaiaG18To20CatalogIndexes.Contains(catalogIndexes[result.Key.LayerIndex]));
                if (addedMeshCount > 0)
                {
                    completedMeshesThisFrame++;
                    meshBuildBudget--;
                }
            }
        }

        private CancellationTokenSource EnsureZoneLoadCancellation()
        {
            if (zoneLoadCancellation == null)
                zoneLoadCancellation = new CancellationTokenSource();
            return zoneLoadCancellation;
        }

        private bool ShouldRenderPointLayer(StarLayerIndex layer)
        {
            if (IsGaiaG18To20Layer(layer))
            {
                if (UsesFovGatedGaiaG18To20Mode)
                {
                    return CurrentGaiaG18To20VisibilityWeight > 0.5f &&
                        layer.MinMagnitude <= CurrentGaiaG18To20MagnitudeLimit + 0.05f;
                }

                // Effective-limit mode changes only loading and per-star visibility.
                // The marked extension still uses the fixed Gaia 18-20 appearance.
                return layer.MinMagnitude <= currentEffectiveMagnitudeLimit + 0.05f;
            }

            if (layer.MinMagnitude > currentEffectiveMagnitudeLimit + 0.05f)
                return false;

            bool fullyRepresentedByBackground = !IsTargetDepthMode &&
                CurrentUnresolvedBackgroundWeight >= 0.999f &&
                layer.MinMagnitude >= unresolvedPointCutoffMagnitude;

            if (fullyRepresentedByBackground)
                return false;

            return true;
        }

        private bool ShouldStreamPointLayer(StarLayerIndex layer)
        {
            if (IsFovGatedGaiaG18To20Layer(layer))
            {
                return CurrentGaiaG18To20PrefetchActive &&
                    layer.MinMagnitude <= CurrentGaiaG18To20MagnitudeLimit + 0.05f;
            }

            return false;
        }

        private float GetLayerMagnitudeLimit(StarLayerIndex layer)
        {
            return IsGaiaG18To20Layer(layer)
                ? CurrentGaiaG18To20MagnitudeLimit
                : currentEffectiveMagnitudeLimit;
        }

        private bool IsFovGatedGaiaG18To20Layer(StarLayerIndex layer)
        {
            return UsesFovGatedGaiaG18To20Mode &&
                IsGaiaG18To20Layer(layer);
        }

        private bool IsGaiaG18To20Layer(StarLayerIndex layer)
        {
            return gaiaG18To20CatalogIndexes.Contains(layer);
        }

        public bool UsesFovGatedGaiaG18To20Mode
        {
            get { return ActiveGaiaG18To20Mode == GaiaG18To20Mode.FovGatedTier; }
        }

        public GaiaG18To20Mode ActiveGaiaG18To20Mode
        {
            get
            {
                return IsTargetDepthMode
                    ? GaiaG18To20Mode.EffectiveMagnitudeLimit
                    : gaiaG18To20Mode;
            }
        }

        public bool UsesFixedGaiaG18To20Mode
        {
            get { return UsesFovGatedGaiaG18To20Mode; }
        }

        private int AppendZoneMeshes(
            ZoneKey key,
            IReadOnlyList<CatalogStar> stars,
            int currentFrame,
            uint startRecordIndex,
            uint loadedRecordCount,
            float magnitudeLimitForLoad,
            bool reachedEndOfZone,
            bool markGaiaG18To20Extension)
        {
            if (!zoneCache.TryGetValue(key, out ZoneMeshCache cache))
            {
                if (startRecordIndex != 0)
                    return 0;

                cache = new ZoneMeshCache
                {
                    LoadedThroughMagnitude = float.NegativeInfinity
                };
                zoneCache.Add(key, cache);
            }
            else if (cache.LoadedRecordCount != startRecordIndex)
            {
                return 0;
            }

            cache.LastTouchedFrame = currentFrame;
            SetCacheActive(cache, renderableZoneKeys.Contains(key));

            int addedMeshCount = 0;
            int chunkSize = Mathf.Clamp(starsPerMesh, 1000, 100000);
            for (int start = 0; start < stars.Count; start += chunkSize)
            {
                int count = Mathf.Min(chunkSize, stars.Count - start);
                Mesh mesh = BuildMeshChunk(stars, start, count, markGaiaG18To20Extension);
                cache.Meshes.Add(mesh);
                generatedMeshes.Add(mesh);
                addedMeshCount++;
            }

            long addedBytes = stars.Count * EstimatedMeshBytesPerStar +
                addedMeshCount * EstimatedMeshObjectOverheadBytes;
            cache.StarCount += stars.Count;
            cache.LoadedRecordCount = loadedRecordCount;
            cache.LoadedThroughMagnitude = Mathf.Max(
                cache.LoadedThroughMagnitude,
                magnitudeLimitForLoad);
            cache.ReachedEndOfZone = cache.ReachedEndOfZone || reachedEndOfZone;
            cache.EstimatedBytes += addedBytes;
            estimatedZoneMeshCacheBytes += addedBytes;
            residentZoneStarCount += stars.Count;
            residentZoneMeshCount += addedMeshCount;
            return addedMeshCount;
        }

        private static void SetCacheActive(ZoneMeshCache cache, bool active)
        {
            cache.Visible = active;
        }

        private void DestroyCachedZone(ZoneKey key)
        {
            if (!zoneCache.TryGetValue(key, out ZoneMeshCache cache))
                return;

            for (int i = 0; i < cache.Meshes.Count; i++)
            {
                if (cache.Meshes[i] != null)
                {
                    generatedMeshes.Remove(cache.Meshes[i]);
                    DestroyUnityObject(cache.Meshes[i]);
                }
            }

            estimatedZoneMeshCacheBytes = Math.Max(0L, estimatedZoneMeshCacheBytes - cache.EstimatedBytes);
            residentZoneStarCount = Math.Max(0, residentZoneStarCount - cache.StarCount);
            residentZoneMeshCount = Math.Max(0, residentZoneMeshCount - cache.Meshes.Count);
            zoneCache.Remove(key);
        }

        private void EnforceZoneMeshCacheBudget()
        {
            if (zoneMeshCacheBudgetMegabytes <= 0)
                return;

            long budgetBytes = zoneMeshCacheBudgetMegabytes * 1024L * 1024L;
            while (estimatedZoneMeshCacheBytes > budgetBytes)
            {
                bool found = false;
                ZoneKey oldestKey = default;
                int oldestFrame = int.MaxValue;
                foreach (KeyValuePair<ZoneKey, ZoneMeshCache> pair in zoneCache)
                {
                    ZoneMeshCache cache = pair.Value;
                    if (cache.Visible || cache.LastTouchedFrame >= oldestFrame)
                        continue;

                    found = true;
                    oldestKey = pair.Key;
                    oldestFrame = cache.LastTouchedFrame;
                }

                if (!found)
                    break;

                DestroyCachedZone(oldestKey);
            }
        }

        private void UpdateMilkyWayRenderer()
        {
            CurrentMilkyWayFovWeight = ComputeMilkyWayFovWeight(
                fovDegrees,
                milkyWayFadeMinFovDegrees,
                milkyWayFadeMaxFovDegrees);
            CurrentMilkyWayBrightness = useMilkyWay
                ? ToneAndColor.ComputeMilkyWayBrightness(
                    fovDegrees,
                    atmosphereEnabled,
                    bortleIndex,
                    GetActiveWorldAdaptationLuminance(),
                    displayAdaptationLuminance,
                    maxDisplayLuminance,
                    milkyWayIntensity,
                    milkyWayFadeMinFovDegrees,
                    milkyWayFadeMaxFovDegrees)
                : 0.0f;

            if (!useMilkyWay ||
                milkyWayTexture == null ||
                CurrentMilkyWayBrightness <= 0.000001f)
            {
                milkyWayVisible = false;
                return;
            }

            EnsureMilkyWayRenderer();
            if (runtimeMilkyWayMaterial == null || milkyWayMesh == null)
            {
                milkyWayVisible = false;
                return;
            }

            milkyWayVisible = true;

            Vector2 viewportSize = GetViewportSize();
            milkyWayProperties.Clear();
            milkyWayProperties.SetTexture(StarTextureId, milkyWayTexture);
            milkyWayProperties.SetFloat(ProjectionModeId, (float)projection);
            milkyWayProperties.SetFloat(FovDegreesId, Mathf.Max(0.1f, fovDegrees));
            milkyWayProperties.SetMatrix(ViewRotationId, BuildViewRotation());
            milkyWayProperties.SetFloat(ViewportDiameterId, Mathf.Max(1.0f, Mathf.Min(viewportSize.x, viewportSize.y)));
            milkyWayProperties.SetVector(ViewportSizeId, new Vector4(viewportSize.x, viewportSize.y, 0.0f, 0.0f));
            milkyWayProperties.SetFloat(MilkyWayBrightnessId, CurrentMilkyWayBrightness);
            milkyWayProperties.SetFloat(MilkyWaySaturationId, milkyWaySaturation);
            milkyWayProperties.SetColor(MilkyWayTintId, milkyWayTint);
        }

        private void EnsureMilkyWayRenderer()
        {
            if (runtimeMilkyWayMaterial == null)
            {
                Shader milkyWayShader = Shader.Find("StarSky/Milky Way");
                if (milkyWayShader == null)
                    return;

                runtimeMilkyWayMaterial = new Material(milkyWayShader)
                {
                    name = "Runtime StarSky Milky Way"
                };
            }

            if (milkyWayMesh != null)
                return;

            milkyWayMesh = CreateBackgroundQuad("StarSky Milky Way Quad");
            generatedMeshes.Add(milkyWayMesh);
        }

        private void UpdateDensityRenderer()
        {
            if (!useWideFieldUnresolvedStars ||
                unresolvedStarRadianceTexture == null ||
                CurrentUnresolvedBackgroundWeight <= 0.0001f)
            {
                densityVisible = false;
                return;
            }

            EnsureDensityRenderer();
            if (runtimeDensityMaterial == null || densityMesh == null)
            {
                densityVisible = false;
                return;
            }

            densityVisible = true;

            Vector2 viewportSize = GetViewportSize();
            densityProperties.Clear();
            densityProperties.SetTexture(StarTextureId, unresolvedStarRadianceTexture);
            densityProperties.SetFloat(ProjectionModeId, (float)projection);
            densityProperties.SetFloat(FovDegreesId, Mathf.Max(0.1f, fovDegrees));
            densityProperties.SetMatrix(ViewRotationId, BuildViewRotation());
            densityProperties.SetFloat(ViewportDiameterId, Mathf.Max(1.0f, Mathf.Min(viewportSize.x, viewportSize.y)));
            densityProperties.SetVector(ViewportSizeId, new Vector4(viewportSize.x, viewportSize.y, 0.0f, 0.0f));
            densityProperties.SetFloat(DensityStrengthId, unresolvedRadianceStrength);
            densityProperties.SetColor(DensityTintId, unresolvedRadianceTint);
            densityProperties.SetFloat(UnresolvedBackgroundWeightId, CurrentUnresolvedBackgroundWeight);
            ToneAndColor.ApplyToneUniforms(
                densityProperties,
                fovDegrees,
                atmosphereEnabled,
                bortleIndex,
                GetActiveWorldAdaptationLuminance(),
                displayAdaptationLuminance,
                maxDisplayLuminance,
                displayGamma,
                GetActiveRelativeStarScale(),
                GetActiveAbsoluteStarScale());
        }

        private float GetActiveWorldAdaptationLuminance()
        {
            return IsTargetDepthMode ? 1.0f : worldAdaptationLuminance;
        }

        private float GetActiveRelativeStarScale()
        {
            return IsTargetDepthMode ? 1.0f : relativeStarScale;
        }

        private float GetActiveAbsoluteStarScale()
        {
            return IsTargetDepthMode ? 1.0f : absoluteStarScale;
        }

        private void EnsureDensityRenderer()
        {
            if (runtimeDensityMaterial == null)
            {
                Shader densityShader = Shader.Find("StarSky/Unresolved Star Radiance");
                if (densityShader == null)
                    return;

                runtimeDensityMaterial = new Material(densityShader)
                {
                    name = "Runtime StarSky Unresolved Star Radiance"
                };
            }

            if (densityMesh != null)
                return;

            densityMesh = CreateBackgroundQuad("StarSky Unresolved Star Radiance Quad");
            generatedMeshes.Add(densityMesh);
        }

        private static Mesh CreateBackgroundQuad(string meshName)
        {
            var mesh = new Mesh
            {
                name = meshName
            };
            mesh.vertices = new[]
            {
                new Vector3(-1.0f, -1.0f, 0.0f),
                new Vector3( 1.0f, -1.0f, 0.0f),
                new Vector3( 1.0f,  1.0f, 0.0f),
                new Vector3(-1.0f,  1.0f, 0.0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0.0f, 0.0f),
                new Vector2(1.0f, 0.0f),
                new Vector2(1.0f, 1.0f),
                new Vector2(0.0f, 1.0f)
            };
            mesh.SetIndices(new[] { 0, 1, 2, 0, 2, 3 }, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000000.0f);
            return mesh;
        }

        private void EnsurePropertyBlocks()
        {
            if (starProperties == null)
                starProperties = new MaterialPropertyBlock();
            if (densityProperties == null)
                densityProperties = new MaterialPropertyBlock();
            if (milkyWayProperties == null)
                milkyWayProperties = new MaterialPropertyBlock();
        }

        private Vector2 GetViewportSize()
        {
            Camera camera = ResolveTargetCamera();
            if (camera != null)
            {
                if (camera.targetTexture != null)
                {
                    return new Vector2(
                        Mathf.Max(1.0f, camera.targetTexture.width * camera.rect.width),
                        Mathf.Max(1.0f, camera.targetTexture.height * camera.rect.height));
                }

                return new Vector2(
                    Mathf.Max(1.0f, camera.pixelWidth),
                    Mathf.Max(1.0f, camera.pixelHeight));
            }

            return new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }

        public static float ComputeViewportSearchFovDegrees(
            ProjectionMode projectionMode,
            float verticalFovDegrees,
            float viewportWidth,
            float viewportHeight)
        {
            double width = Math.Max(1.0, viewportWidth);
            double height = Math.Max(1.0, viewportHeight);
            double diameter = Math.Min(width, height);
            double halfFov = Math.Max(0.0001, verticalFovDegrees) * Math.PI / 360.0;

            // Hammer-Aitoff is not radially symmetric. Until viewport half-space culling is
            // implemented, searching the full sphere is the conservative no-missing-stars path.
            if (projectionMode == ProjectionMode.HammerAitoff)
                return 360.0f;

            double projectionScale;
            switch (projectionMode)
            {
                case ProjectionMode.Perspective:
                    if (halfFov >= Math.PI * 0.5)
                        return 360.0f;
                    projectionScale = Math.Tan(halfFov);
                    break;
                case ProjectionMode.EqualArea:
                    projectionScale = 2.0 * Math.Sin(halfFov * 0.5);
                    break;
                case ProjectionMode.Stereographic:
                    if (halfFov >= Math.PI)
                        return 360.0f;
                    projectionScale = 2.0 * Math.Tan(halfFov * 0.5);
                    break;
                default:
                    projectionScale = halfFov;
                    break;
            }

            double projectedX = projectionScale * width / diameter;
            double projectedY = projectionScale * height / diameter;
            double projectedCornerRadius = Math.Sqrt(
                projectedX * projectedX + projectedY * projectedY);

            double cornerAngle;
            switch (projectionMode)
            {
                case ProjectionMode.Perspective:
                    cornerAngle = Math.Atan(projectedCornerRadius);
                    break;
                case ProjectionMode.EqualArea:
                    cornerAngle = projectedCornerRadius >= 2.0
                        ? Math.PI
                        : 2.0 * Math.Asin(projectedCornerRadius * 0.5);
                    break;
                case ProjectionMode.Stereographic:
                    cornerAngle = 2.0 * Math.Atan(projectedCornerRadius * 0.5);
                    break;
                default:
                    cornerAngle = Math.Min(Math.PI, projectedCornerRadius);
                    break;
            }

            return Mathf.Clamp((float)(cornerAngle * 2.0 * 180.0 / Math.PI), 0.1f, 360.0f);
        }

        private Matrix4x4 BuildViewRotation()
        {
            float ra = centerRightAscensionDegrees * Mathf.Deg2Rad;
            float dec = centerDeclinationDegrees * Mathf.Deg2Rad;
            float roll = rollDegrees * Mathf.Deg2Rad;

            Vector3 center = SphericalToRect(ra, dec).normalized;
            Vector3 east = new Vector3(-Mathf.Sin(ra), Mathf.Cos(ra), 0.0f).normalized;
            Vector3 north = new Vector3(
                -Mathf.Cos(ra) * Mathf.Sin(dec),
                -Mathf.Sin(ra) * Mathf.Sin(dec),
                Mathf.Cos(dec)).normalized;

            float cosRoll = Mathf.Cos(roll);
            float sinRoll = Mathf.Sin(roll);
            Vector3 right = (cosRoll * east + sinRoll * north).normalized;
            Vector3 up = (-sinRoll * east + cosRoll * north).normalized;
            Vector3 forwardAsNegativeZ = -center;

            var matrix = Matrix4x4.identity;
            matrix.SetRow(0, new Vector4(right.x, right.y, right.z, 0.0f));
            matrix.SetRow(1, new Vector4(up.x, up.y, up.z, 0.0f));
            matrix.SetRow(2, new Vector4(forwardAsNegativeZ.x, forwardAsNegativeZ.y, forwardAsNegativeZ.z, 0.0f));
            matrix.SetRow(3, new Vector4(0.0f, 0.0f, 0.0f, 1.0f));
            return matrix;
        }

        private static Vector3 SphericalToRect(float ra, float dec)
        {
            float cosDec = Mathf.Cos(dec);
            return new Vector3(cosDec * Mathf.Cos(ra), cosDec * Mathf.Sin(ra), Mathf.Sin(dec));
        }

        private static Mesh BuildMeshChunk(
            IReadOnlyList<CatalogStar> stars,
            int start,
            int count,
            bool markGaiaG18To20Extension = false)
        {
            var vertices = new Vector3[count * 4];
            var colors = new Color32[count * 4];
            var corners = new Vector2[count * 4];
            var data = new Vector2[count * 4];
            var indices = new int[count * 6];

            for (int i = 0; i < count; i++)
            {
                CatalogStar star = stars[start + i];
                Color32 color = ToneAndColor.ColorForBVIndex(star.BVIndex);
                int vertexBase = i * 4;
                int indexBase = i * 6;

                vertices[vertexBase + 0] = star.Direction;
                vertices[vertexBase + 1] = star.Direction;
                vertices[vertexBase + 2] = star.Direction;
                vertices[vertexBase + 3] = star.Direction;

                colors[vertexBase + 0] = color;
                colors[vertexBase + 1] = color;
                colors[vertexBase + 2] = color;
                colors[vertexBase + 3] = color;

                corners[vertexBase + 0] = new Vector2(-1.0f, -1.0f);
                corners[vertexBase + 1] = new Vector2(1.0f, -1.0f);
                corners[vertexBase + 2] = new Vector2(1.0f, 1.0f);
                corners[vertexBase + 3] = new Vector2(-1.0f, 1.0f);

                float datasetMarker = markGaiaG18To20Extension ? 1.0f : 0.0f;
                data[vertexBase + 0] = new Vector2(star.Magnitude, datasetMarker);
                data[vertexBase + 1] = new Vector2(star.Magnitude, datasetMarker);
                data[vertexBase + 2] = new Vector2(star.Magnitude, datasetMarker);
                data[vertexBase + 3] = new Vector2(star.Magnitude, datasetMarker);

                indices[indexBase + 0] = vertexBase + 0;
                indices[indexBase + 1] = vertexBase + 1;
                indices[indexBase + 2] = vertexBase + 2;
                indices[indexBase + 3] = vertexBase + 0;
                indices[indexBase + 4] = vertexBase + 2;
                indices[indexBase + 5] = vertexBase + 3;
            }

            var mesh = new Mesh
            {
                name = "StarSky Star Mesh",
                indexFormat = IndexFormat.UInt32
            };
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.uv = corners;
            mesh.uv2 = data;
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000000.0f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private Camera ResolveTargetCamera()
        {
            if (targetCamera != null)
                return targetCamera;

            Camera localCamera = GetComponent<Camera>();
            return localCamera != null ? localCamera : Camera.main;
        }

        private void EnsureCommandBufferAttached()
        {
            if (!isActiveAndEnabled)
                return;

            Camera camera = ResolveTargetCamera();
            if (camera == attachedCamera && commandBuffer != null && attachedCameraEvent == commandBufferEvent)
                return;

            if (attachedCamera != null && commandBuffer != null)
                attachedCamera.RemoveCommandBuffer(attachedCameraEvent, commandBuffer);

            attachedCamera = camera;
            attachedCameraEvent = commandBufferEvent;
            if (attachedCamera == null)
                return;

            if (commandBuffer == null)
            {
                commandBuffer = new CommandBuffer
                {
                    name = "StarSky Star Background"
                };
            }

            attachedCamera.AddCommandBuffer(attachedCameraEvent, commandBuffer);
        }

        private void RebuildCommandBuffer()
        {
            CommandBufferDrawCount = 0;
            if (commandBuffer == null || starMaterial == null)
                return;

            commandBuffer.Clear();

            if (milkyWayVisible && milkyWayMesh != null && runtimeMilkyWayMaterial != null)
            {
                commandBuffer.DrawMesh(
                    milkyWayMesh,
                    Matrix4x4.identity,
                    runtimeMilkyWayMaterial,
                    0,
                    -1,
                    milkyWayProperties);
                CommandBufferDrawCount++;
            }

            if (densityVisible && densityMesh != null && runtimeDensityMaterial != null)
            {
                commandBuffer.DrawMesh(
                    densityMesh,
                    Matrix4x4.identity,
                    runtimeDensityMaterial,
                    0,
                    -1,
                    densityProperties);
                CommandBufferDrawCount++;
            }

            foreach (KeyValuePair<ZoneKey, ZoneMeshCache> pair in zoneCache)
            {
                ZoneMeshCache cache = pair.Value;
                if (!cache.Visible)
                    continue;

                for (int meshIndex = 0; meshIndex < cache.Meshes.Count; meshIndex++)
                {
                    Mesh mesh = cache.Meshes[meshIndex];
                    if (mesh == null)
                        continue;

                    commandBuffer.DrawMesh(mesh, Matrix4x4.identity, starMaterial, 0, -1, starProperties);
                    CommandBufferDrawCount++;
                }
            }
        }

        private void DetachCommandBuffer()
        {
            if (attachedCamera != null && commandBuffer != null)
                attachedCamera.RemoveCommandBuffer(attachedCameraEvent, commandBuffer);

            attachedCamera = null;
            if (commandBuffer != null)
            {
                commandBuffer.Release();
                commandBuffer = null;
            }
            CommandBufferDrawCount = 0;
        }

        private void ClearGeneratedObjects()
        {
            CancelPendingZoneLoads();
            if (commandBuffer != null)
                commandBuffer.Clear();
            zoneCache.Clear();
            catalogIndexes.Clear();
            gaiaG18To20CatalogIndexes.Clear();
            visibleZoneKeys.Clear();
            renderableZoneKeys.Clear();
            visibleZoneOrder.Clear();
            densityMesh = null;
            milkyWayMesh = null;
            densityVisible = false;
            milkyWayVisible = false;
            for (int i = generatedMeshes.Count - 1; i >= 0; i--)
            {
                if (generatedMeshes[i] == null)
                    continue;
                DestroyUnityObject(generatedMeshes[i]);
            }
            generatedMeshes.Clear();
            estimatedZoneMeshCacheBytes = 0;
            residentZoneStarCount = 0;
            residentZoneMeshCount = 0;
            CurrentZoneSearchFovDegrees = 0.0f;
            CurrentMaxSearchLevel = -1;
            LoadedStarCount = 0;
            IndexedCatalogLayerCount = 0;
            DeepestIndexedCatalogLevel = -1;
            GaiaPrimaryIndexedStarCount = 0;
            GaiaG18ColorSupplementIndexedStarCount = 0;
            GaiaG18To20IndexedStarCount = 0;
            ResolvedGaiaCatalogExtensionsPath = "";
            CurrentMilkyWayFovWeight = 0.0f;
            CurrentMilkyWayBrightness = 0.0f;
            CurrentUnresolvedBackgroundWeight = 0.0f;
            CurrentGaiaG18To20VisibilityWeight = 0.0f;
            CurrentGaiaG18To20PrefetchActive = false;
            CurrentGaiaG18To20MagnitudeLimit = 18.0f;
            loaded = false;
        }

        private void CancelPendingZoneLoads()
        {
            catalogGeneration++;
            foreach (KeyValuePair<ZoneKey, ZoneLoadRequest> pair in pendingZoneLoads)
                pair.Value.Cancel();

            if (zoneLoadCancellation != null)
            {
                zoneLoadCancellation.Cancel();
                zoneLoadCancellation.Dispose();
                zoneLoadCancellation = null;
            }

            pendingZoneLoads.Clear();
            pendingZoneKeysToCancel.Clear();
            completionBudgetFrame = -1;
            completedMeshesThisFrame = 0;
            while (completedZoneLoads.TryDequeue(out _))
            {
            }
        }

        private void OnDisable()
        {
            Camera.onPreCull -= HandleCameraPreCull;
            DetachCommandBuffer();
            ClearGeneratedObjects();
        }

        private void OnDestroy()
        {
            Camera.onPreCull -= HandleCameraPreCull;
            DetachCommandBuffer();
            ClearGeneratedObjects();
            if (runtimeMaterial != null)
                DestroyUnityObject(runtimeMaterial);
            if (runtimeDensityMaterial != null)
                DestroyUnityObject(runtimeDensityMaterial);
            if (runtimeMilkyWayMaterial != null)
                DestroyUnityObject(runtimeMilkyWayMaterial);
        }

        private static void DestroyUnityObject(UnityEngine.Object target)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(target);
            else
                UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
