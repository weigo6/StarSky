# StarSky 使用手册

本文档适用于 StarSky `1.1.0`，涵盖 Windows Player、相机操作、运行时控制面板全部参数、状态诊断和常见问题。

English edition: [USER_MANUAL.en.md](USER_MANUAL.en.md).

## 1. 启动前准备

StarSky 的恒星数据不随程序分发。启动前必须准备兼容的 `GaiaCatalogExtensions` 根目录，其中至少包含：

```text
GaiaCatalogExtensions/
└─ runtime/
   ├─ unified_j2000/
   ├─ gaia_g_lt_18_color_supplement/
   └─ gaia_g_18_20/
```

推荐通过环境变量配置：

```powershell
$env:STARSKY_GAIA_CATALOG_EXTENSIONS_PATH = 'D:\Astronomy\GaiaCatalogExtensions'
.\StarSky.exe
```

开发环境也可以在 Unity Inspector 中设置 `StarSkyRenderer.gaiaCatalogExtensionsPath`。

## 2. Windows 窗口与清晰度

### 2.1 默认行为

首次运行 `1.1.0` 时，Player 默认使用：

- 窗口化模式；
- 首选客户区 1600×900；
- 窗口不超过当前显示器宽高的 88%；
- 可通过系统窗口边框自由调整尺寸；
- 窗口变化时同步更新 Unity 渲染分辨率，避免低分辨率画面被系统拉伸；
- `Alt+Enter` 可在窗口和全屏之间切换。

程序只在当前用户配置中首次运行时应用一次默认窗口设置，之后允许 Unity 和用户保留自己的显示选择。

### 2.2 命令行覆盖

Unity 标准参数优先于 StarSky 默认值：

```powershell
.\StarSky.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

常用参数：

| 参数 | 作用 |
| --- | --- |
| `-screen-width N` | 指定启动渲染宽度 |
| `-screen-height N` | 指定启动渲染高度 |
| `-screen-fullscreen 0` | 窗口化启动 |
| `-screen-fullscreen 1` | 全屏启动 |
| `-starsky-reset-display` | 忽略 StarSky 已记录的首次启动标记，重新应用安全窗口默认值 |

如果升级前的 Player 曾保存错误的全屏或低分辨率状态，可运行：

```powershell
.\StarSky.exe -starsky-reset-display
```

### 2.3 控制面板尺寸

- `F2`：显示或隐藏完整控制面板。
- 面板标题栏：拖动面板位置。
- 面板右下角 `↘`：拖动改变面板宽高。
- `Reset panel size`：恢复 420×720 的推荐面板尺寸。
- `Hide (F2)`：收起完整面板。
- 面板收起后，右上角保留 `Controls V2 (F2)` 按钮。

面板会自动限制在当前渲染窗口内部。在较小窗口中，面板尺寸会被压缩，内容通过滚动条访问。

## 3. 相机操作

| 操作 | 功能 |
| --- | --- |
| 按住鼠标左键拖动 | 改变赤经和赤纬中心，浏览天球 |
| 鼠标滚轮 | 连续缩放视场角 |
| 方向键或 Horizontal/Vertical 输入轴 | 按时间连续平移视角 |
| `F2` | 显示或隐藏控制面板 |
| `Alt+Enter` | Windows Player 窗口/全屏切换 |

鼠标位于控制面板或收起按钮上时，拖动和滚轮不会传递给星空相机。

## 4. 控制面板顶部信息

| 显示项 | 含义 |
| --- | --- |
| `STAR VIEW` | 当前视图摘要 |
| 大号角度值 | 当前 Field of View |
| `DEEPEST VISIBLE` | 当前实际可见的最深 Gaia G 星等 |
| `PERCEPTUAL AUTO / MANUAL CAP / TARGET DEPTH` | 当前深度控制模式 |
| `BOUNDED STARS / LEGACY STARS` | 当前恒星尺寸模型 |

这些顶部项目用于显示状态，不是独立参数。

## 5. View 页

### 5.1 Quick View

| 参数 | 范围/选项 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Field of view` | 0.1°–180° | 70° | 视场角。数值越小，放大倍率越高，需要加载的深空恒星通常越多 |
| `Wide 70°` | 按钮 | — | 广角预设 |
| `Mid 10°` | 按钮 | — | 中等视场预设 |
| `Deep 2°` | 按钮 | — | 深空预设 |
| `Ultra 1°` | 按钮 | — | 超深空预设，会显著增加加载和 GPU 压力 |

### 5.2 Visibility

| 参数 | 选项/范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Depth mode` | Perceptual Auto / Manual Cap / Target Depth | Perceptual Auto | 决定最终可见星等的控制方式 |
| `Perceptual Auto` | 模式 | 默认 | 根据视场角、环境适应和显示参数计算感知星等上限 |
| `Manual Cap` | 模式 | — | 在感知上限之上再施加一个更浅的人工上限，不能让可见深度超过感知上限 |
| `Target Depth` | 模式 | — | 直接使用目标 Gaia G 截止值，并启用目标深度的半径/亮度下限 |
| `Manual Gaia G cap` | −2–Loaded Gaia G cap | 20 | 仅在 Manual Cap 中出现 |
| `Target Gaia G` | −2–Loaded Gaia G cap | 20 | 仅在 Target Depth 中出现 |
| `Current effective` | 只读 | — | 当前真正送入可见性判断的星等上限 |
| `Perceptual reference` | 只读 | — | 当前感知模型计算出的参考上限 |

Gaia G 数值越大代表恒星越暗、可见深度越深。

### 5.3 Quick Appearance

| 参数 | 选项/范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Star appearance` | Legacy / Bounded | Bounded | 恒星屏幕尺寸模型 |
| `Legacy` | 模式 | — | 使用原始 RCMag 派生半径，适合对照历史表现 |
| `Bounded` | 模式 | 默认 | 在配置的最小/最大像素半径之间映射，视觉和性能更稳定 |
| `Final star size` | 0.25×–2.00× | 1.00× | 对最终恒星半径统一缩放 |
| `Milky Way` | 开/关 | 开 | 控制银河背景 Pass |
| `Unresolved star radiance` | 开/关 | 开 | 控制未解析恒星辐亮度背景 |
| `Enable Bortle response` | 开/关 | 关 | 让环境亮度和 Bortle 等级影响感知深度与亮度 |
| `Bortle index` | 1–9 | 3 | 1 表示暗空，9 表示高光污染；仅在 Bortle response 开启时生效 |

### 5.4 Background Details

| 参数 | 选项/范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Background rendering` | Fullscreen / Tessellated | Tessellated | 背景投影采样路径 |
| `Fullscreen` | 模式 | — | 保留逐像素逆投影的旧路径，精确但开销较高 |
| `Tessellated` | 模式 | 默认 | 使用屏幕局部网格在顶点阶段计算逆投影。内部兼容名为 `CubeFaces`，但不是真正 Cubemap |
| `Projection grid rows` | 4–64 | 24 | Tessellated 垂直网格行数，水平列数为两倍。越高越平滑、顶点开销越大 |
| `Milky Way brightness` | 0–5× | 1× | 银河背景亮度 |
| `Radiance strength` | 0–4× | 0.1× | 未解析恒星背景强度 |
| `Fade with FOV` | 开/关 | 开 | 是否根据视场角淡入未解析背景 |
| `Fade starts at FOV` | 10°–170° | 45° | 高于此 FOV 开始增强未解析背景 |
| `Full strength at FOV` | 10°–180° | 75° | 达到此 FOV 后未解析背景为全强度，必须大于 Fade starts |
| `Current unresolved weight` | 只读 | — | 当前 FOV 下最终淡入权重 |

### 5.5 Restore recommended appearance

恢复项目推荐的恒星尺寸、深空增强、银河、未解析背景、背景投影、GPU LOD 和 Gaia G=18–20 外观参数。不会修改星表根目录，也不会自动重新加载已改变的数据集开关。

## 6. Advanced 页

### 6.1 Bounded Star Mapping

仅在 `Bounded` 恒星模型下生效。

| 参数 | 范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Bright mapping Gaia G` | −3–2 | −1.5 | 达到最大半径一侧的明亮星等参考 |
| `Faint mapping Gaia G` | 4–20 | 9.5 | 达到最小半径一侧的暗星参考 |
| `Minimum radius` | 0.25–1.5 px | 0.65 px | 普通暗星最小屏幕半径 |
| `Maximum radius` | 1–8 px | 4 px | 明亮星最大基础半径 |

### 6.2 Target Depth Appearance

仅在 `Target Depth` 下可编辑。

| 参数 | 范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Target radius floor` | 0.25–2 px | 0.65 px | Target Depth 中任何可见点星的最小半径 |
| `Target luminance floor` | 0.001–0.2 | 0.05 | Target Depth 中任何可见点星的最低峰值亮度 |

这两个值只改变外观，不决定星等可见性。

### 6.3 Adaptive Deep Stars

仅适用于 Bounded 模型。

| 参数 | 范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Enable enhancement` | 开/关 | 开 | 启用随 FOV 和星等变化的深空点星增强 |
| `Start FOV` | 2°–90° | 20° | 低于此 FOV 开始增强 |
| `Full FOV` | 0.1°–20° | 2° | 低于此 FOV 达到全增强，必须小于 Start FOV |
| `Size starts at G` | 4–19.9 | 8 | 从此星等开始应用深空尺寸包络 |
| `Size full at G` | 4–20 | 12 | 到此星等达到完整深空尺寸包络 |
| `Deep minimum radius` | 0.5–2 px | 1 px | 极暗深空恒星的尺寸下限 |
| `Deep start radius` | 0.5–2.5 px | 1.25 px | 深空增强开始时的目标半径 |
| `Exposure starts at G` | 8–19.9 | 15.5 | 从此星等开始增加深空曝光 |
| `Exposure full at G` | 8.1–20 | 18 | 到此星等达到完整曝光提升 |
| `Deep exposure` | 0–4 stops | 2 stops | 最深处最大曝光增益 |
| `Preserve hierarchy` | 开/关 | 开 | 限制暗星亮度，防止大量暗星压过亮星层级 |
| `Hierarchy starts at G` | 4–19.9 | 8 | 开始应用亮度上限的星等 |
| `Hierarchy full at G` | 4–20 | 18 | 达到完整亮度上限的星等 |
| `Faint luminance cap` | 0.02–1 | 0.16 | 最暗层级允许的最大峰值亮度 |

### 6.4 Background Calibration

| 参数 | 范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Milky Way saturation` | 0–2 | 1 | 银河纹理色彩饱和度 |
| `Milky Way hidden below` | 0.1°–5° | 0.25° | 小于此 FOV 时隐藏银河，避免极深空视图中过度放大背景 |
| `Milky Way full at` | 0.2°–20° | 2.5° | 达到此 FOV 后银河为完整强度 |
| `Unresolved point cutoff G` | 6–14 | 9 | 点星向未解析背景交接的星等中心 |
| `Magnitude handoff width` | 0.05–3 mag | 1 mag | 点星与未解析背景之间的平滑交接宽度 |

Cutoff 和 handoff width 应与生成未解析辐亮度纹理时使用的配置一致。

### 6.5 Tone and Star Scale

在 `Target Depth` 中这些值会被保留，但运行时使用中性化输入。

| 参数 | 范围 | 默认 | 说明 |
| --- | --- | --- | --- |
| `World adaptation` | 0.0001–10 | 1 | 世界适应亮度，可影响感知自动星等上限 |
| `Relative star scale` | 0.2×–3× | 1× | 感知模型中的相对恒星尺度 |
| `Absolute star scale` | 0.2×–3× | 1× | 感知模型中的绝对恒星尺度 |

## 7. Data 页

### 7.1 Gaia Catalog Extensions

| 参数 | 范围/选项 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Complete G<18 sources` | 开/关 | 开 | 加载缺少或不支持 BP/RP 颜色信息的 Gaia G<18 补全集 |
| `Ultra-deep G=18-20 tier` | 开/关 | 开 | 加载独立打包的 Gaia G=18–20 超深空层 |
| `Loaded Gaia G cap` | −2–20 | 20 | 磁盘加载的最大 Gaia G。降低可减少索引、I/O、CPU 和 GPU 压力 |

改变上述数据集开关或 Loaded cap 后，需要点击 `Apply changes and reload catalogs`。

### 7.2 G=18-20 Appearance

| 参数 | 范围/选项 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Ultra-deep visibility mode` | FOV-Gated Tier / Effective G | FOV-Gated Tier | G=18–20 层的加载与可见方式 |
| `FOV-Gated Tier` | 模式 | 默认 | 仅在深视场附近预取并显示完整超深层 |
| `Effective G` | 模式 | — | 跟随当前有效 Gaia G 上限流式加载和剔除 |
| `Fixed radius` | 0.25–2 px | 1 px | G=18–20 恒星的固定基础半径 |
| `Fixed luminance` | 0.001–0.2 | 0.16 | G=18–20 恒星的固定峰值亮度 |
| `Prefetch FOV` | 0.2°–10° | 2° | FOV-Gated 模式开始后台预取的外层 FOV |
| `Visible at FOV` | 0.1°–5° | 1° | FOV-Gated 模式开始显示超深层的阈值，不能大于 Prefetch FOV |

Target Depth 会强制该层使用 Effective G 逻辑。

### 7.3 Streaming Performance

| 参数 | 范围/选项 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Point-star rendering` | Auto / GPU Indirect / Geometry | Auto | 恒星点渲染后端 |
| `Auto` | 模式 | 默认 | 优先 GPU-driven；不支持或超容量时回退 Geometry |
| `GPU Indirect` | 模式 | — | 请求 GPU Range Table、GPU LOD 和分层间接绘制；失败时仍会安全回退 |
| `Geometry` | 模式 | — | 强制兼容 Geometry Shader 路径 |
| `Background loaders` | 1–16 | 2 | 同时执行的 Zone 后台解码任务数 |
| `Completed zones/frame` | 0–64 | 4 | 每帧接收并注册的已完成 Zone 数。0 表示不限制此项 |
| `Zones per draw batch` | 1–32 | 16 | 一个逻辑 Range 中包含的连续 Zone 数 |
| `GPU upload budget` | 0–256 MiB/frame | 16 | 每帧允许写入全局恒星源缓冲的数据量。0 表示不限制 |
| `GPU star LOD` | 开/关 | 开 | 在候选数量很大时稳定稀疏 Medium/Faint 恒星，Bright 永不主动删除 |
| `LOD starts at` | 0–2,000,000 | 350,000 | 开始降低 Medium/Faint 保留率的候选数 |
| `LOD full at` | 1–4,194,304 | 1,800,000 | 达到最低 Faint 保留率的候选数 |
| `Minimum faint retention` | 0.05–1 | 0.28 | 满 LOD 压力下 Faint 层最低保留比例 |
| `Bright bucket threshold` | 0.05–1 | 0.35 | 最终峰值亮度高于此值时进入 Bright |
| `Medium bucket threshold` | 0.001–0.35 | 0.05 | 高于此值且低于 Bright 时进入 Medium |
| `Star cache budget` | 0–2048 MiB | 256 | CPU Record Chunk 与逻辑 GPU Range 的组合缓存预算。0 表示不限制 |
| `Zone edge prefetch` | 0°–10° | 1° | 可见边缘之外额外预取的角度 |
| `Cache retention` | 0–3600 frames | 360 | 不可见 Zone 在普通情况下继续保留的帧数；预算压力可提前驱逐 |

### 7.4 Current Catalog

以下均为只读诊断：

| 显示项 | 含义 |
| --- | --- |
| `Primary dataset` | 主混合数据集索引恒星数 |
| `G<18 supplement` | 颜色补全集索引恒星数 |
| `G=18-20 tier` | 超深层索引恒星数 |
| `Indexed layers` | 已索引空间层数 |
| `Indexed stars` | 所有启用数据集索引恒星总数 |
| `Ultra-deep mode` | 当前超深层模式 |

## 8. Status 页

Status 页不修改参数，用于定位可见性、流式加载和 GPU 性能问题。

### 8.1 Display

| 显示项 | 含义 |
| --- | --- |
| `Render resolution` | Unity 当前实际渲染客户区像素数 |
| `Window mode` | Windowed、Fullscreen Window 或 Exclusive Fullscreen |
| `Desktop resolution` | 当前主显示器系统分辨率 |
| `Panel size` | 控制面板当前 IMGUI/渲染坐标宽高 |
| `Reported DPI` | Unity/操作系统报告的显示 DPI；不可用时显示 Unavailable |

如果 Render resolution 明显低于窗口实际客户区物理像素，最终画面可能被系统或全屏模式缩放。

### 8.2 Visibility

| 显示项 | 含义 |
| --- | --- |
| `Magnitude system` | 当前使用 Gaia G |
| `Depth mode` | 当前深度模式 |
| `Requested value` | 用户请求的 Manual/Target 数值 |
| `Perceptual cap` | 感知模型上限 |
| `Effective cap` | 真正用于点星剔除的最终上限 |
| `World adaptation` | 世界适应是否参与当前模式 |
| `Search level` | 当前 Geodesic Grid 搜索层级 |
| `Search FOV` | 包含预取边缘后的 Zone 搜索视场 |

### 8.3 Streaming

| 显示项 | 含义 |
| --- | --- |
| `Resident zones` | 当前驻留 Zone 数 |
| `Resident stars` | 当前驻留点星记录数 |
| `Draw batches` | 当前逻辑 Range/Batch 数 |
| `Star backend` | 实际运行的 GPU Indirect 或 Geometry |
| `Star submissions` | 本帧恒星 Draw 提交数；GPU-driven 有候选时通常为 3 |
| `GPU candidates` | 本帧送入 GPU Range 剔除的已上传候选数 |
| `GPU ranges` | 本帧 Range Table 行数 |
| `Compute dispatches` | GPU-driven 稳态通常为 2 |
| `Global source capacity` | 全局恒星源缓冲可容纳的记录数 |
| `Bucket capacity B/M/F` | Bright/Medium/Faint 输出容量 |
| `LOD retention M/F` | 当前 Medium/Faint 实际保留率 |
| `Pending loads` | 等待完成的后台 Zone 加载任务 |
| `Pending GPU upload` | 等待写入全局源缓冲的数据量 |
| `Star cache` | CPU Record 与逻辑 GPU Range 的估算总缓存 |

### 8.4 Background Passes

| 显示项 | 含义 |
| --- | --- |
| `Bortle response` | Bortle 响应是否启用 |
| `Bortle index` | 当前 Bortle 等级 |
| `Milky Way` | 银河 Pass 是否实际提交 |
| `Projection path` | Fullscreen 或 Tessellated |
| `Milky Way brightness` | FOV 淡入后当前实际银河亮度 |
| `Unresolved FOV fade` | 未解析背景 FOV 淡入是否启用 |
| `Unresolved weight` | 当前未解析背景权重 |

### 8.5 Appearance Inputs

| 显示项 | 含义 |
| --- | --- |
| `Star size model` | Legacy 或 Bounded |
| `Relative star scale` | 当前相对尺度输入 |
| `Absolute star scale` | 当前绝对尺度输入 |
| `Target radius floor` | Target Depth 半径下限 |
| `Target luminance floor` | Target Depth 亮度下限 |

## 9. 常见问题

### 9.1 Player 整体发糊，控制面板也被放大

1. 使用 `1.1.0` 或更高版本。
2. 运行 `StarSky.exe -starsky-reset-display`。
3. 确认窗口标题栏和可调整边框存在。
4. 如果手工进入全屏，优先使用显示器原生分辨率。
5. 在 Windows 的 EXE“兼容性 → 更改高 DPI 设置”中，不要强制使用“系统”或“系统（增强）”缩放；让应用程序自行处理 DPI。

### 9.2 面板占用太大

- 从右下角 `↘` 缩小；
- 点击 `Reset panel size`；
- 按 `F2` 收起；
- 增大 Player 窗口尺寸。

### 9.3 没有恒星或启动时报找不到 GaiaCatalogExtensions

检查环境变量是否指向包含 `runtime` 子目录的根目录，而不是某个具体数据集目录。

### 9.4 GPU Indirect 没有启用

查看 Status → Streaming → Star backend。以下情况会回退 Geometry：

- 不支持 Compute Shader、Indirect Arguments 或 GPU Instancing；
- Compute kernel 不受当前图形 API 支持；
- GPU 候选数超过安全容量；
- Buffer 分配失败；
- Dispatch 轴长度超过平台上限。

### 9.5 深空缩放时短暂缺星

查看 `Pending loads` 和 `Pending GPU upload`。增加 Background loaders、Completed zones/frame 或 GPU upload budget 可以缩短收敛时间，但可能增加 CPU、I/O 或帧时间峰值。

## 10. 推荐起点

普通桌面 GPU 推荐保持：

```text
Star backend                 Auto
Zones per draw batch          16
GPU upload budget             16 MiB/frame
GPU star LOD                  On
LOD starts at                 350,000
LOD full at                 1,800,000
Minimum faint retention       0.28
Star cache budget             256 MiB
Background rendering          Tessellated
Projection grid rows          24
```

超深空或性能测试前，建议先记录 Status 页数据，再逐项调整，避免同时改变星等深度、缓存、LOD 和亮度映射而无法判断瓶颈来源。
