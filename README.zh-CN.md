# StarSky

StarSky 是一个基于 Unity 6 的实时星空渲染工程，面向外部提供的 GaiaCatalogExtensions 运行时数据包。它组合 Hipparcos–Gaia 混合主数据集、Gaia 颜色补全数据集和超深空数据集，按可见测地区域从磁盘流式读取恒星数据，并在广角与深空视图下渲染点状恒星、银河纹理和未解析恒星辐亮度背景。

英文说明见 [README.md](README.md)。

![image](Docs/README.assets/image.png)

## 主要能力

- 读取 GaiaCatalogExtensions 中按星等排序、按测地区域组织的主数据集、颜色补全数据集和 Gaia G=18–20 数据集。
- 按视野异步加载可见区域，并通过全局 GPU 恒星源缓冲、有界缓存和 Range Table 控制内存与提交开销。
- 支持稳定 GPU LOD、亮度分桶和分层 Indirect Draw，并保留 Geometry Shader 兼容回退。
- 支持透视、等面积、立体、鱼眼和 Hammer–Aitoff 投影。
- 支持基于 B−V 色指数的恒星颜色、星等感知点源渲染和色调适应。
- 支持广角银河背景与未解析恒星背景。
- 提供默认窗口化、可调整尺寸的高 DPI 友好 Windows Player。
- 提供可移动/缩放的运行时控制面板、相机浏览操作和 GPU 诊断。

## 环境要求

- Unity `6000.0.58f2`。
- 一个兼容的 GaiaCatalogExtensions 根目录，其中包含 `runtime/unified_j2000`、`runtime/gaia_g_lt_18_color_supplement` 和 `runtime/gaia_g_18_20`。
- Unity 内置渲染管线及本仓库 Shader 所支持的图形平台。

## 数据集下载

所需的 `GaiaCatalogExtensions` 运行时数据集可通过百度网盘下载：

- 链接：`https://pan.baidu.com/s/1K-y_CPnaBd5JVYU_482wNw?pwd=s212`
- 提取码：`s212`

## 快速开始

1. 在本机准备 GaiaCatalogExtensions 运行时数据包。
2. 将环境变量 `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH` 指向其根目录，或在场景 Inspector 中为 `StarSkyRenderer.gaiaCatalogExtensionsPath` 填写绝对根路径。在当前工作区开发时，StarSky 也会自动发现同级的 `GaiaCatalogExtensions` 目录。
3. 使用 Unity `6000.0.58f2` 打开 `Assets/StarSky.unity`。
4. 进入 Play 模式。
5. 按 `F2` 显示或隐藏运行时控制面板。

打包后的 Windows Player 首次启动默认为可调整尺寸的 1600×900 窗口。拖动控制面板右下角可以改变面板尺寸，`Alt+Enter` 可以切换窗口和全屏。

PowerShell 示例：

```powershell
$env:STARSKY_GAIA_CATALOG_EXTENSIONS_PATH = 'D:\Astronomy\GaiaCatalogExtensions'
```

macOS 或 Linux 示例：

```bash
export STARSKY_GAIA_CATALOG_EXTENSIONS_PATH=/data/astronomy/GaiaCatalogExtensions
```

星表位置属于部署配置。请勿把星表文件、原始数据分片、凭据或机器专用绝对路径提交到仓库。

## 基本操作

- 按住鼠标左键拖动：浏览天球。
- 鼠标滚轮：调整视场角。
- 方向键或 Unity 配置的水平/垂直输入轴：平移视角。
- `F2`：显示或隐藏控制面板。

控制面板每个参数、窗口命令行选项和故障排查见 [完整中文使用手册](Docs/USER_MANUAL.zh-CN.md)，也可阅读 [English User Manual](Docs/USER_MANUAL.en.md)。简要说明见 [Docs/CONTROLS.md](Docs/CONTROLS.md)。

## 项目文档

- [架构说明](Docs/ARCHITECTURE.md)
- [外部星表接口](Docs/CATALOG.md)
- [运行时控制](Docs/CONTROLS.md)
- [完整中文使用手册](Docs/USER_MANUAL.zh-CN.md)
- [English User Manual](Docs/USER_MANUAL.en.md)
- [发布与部署说明](Docs/RELEASE_GUIDE.zh-CN.md)
- [GPU-driven 恒星管线](Docs/GPU_DRIVEN_STAR_PIPELINE.md)
- [许可证与分发说明](Docs/LICENSING.md)
- [贡献指南](CONTRIBUTING.md)
- [安全策略](SECURITY.md)
- [声明与署名](NOTICE.md)
- [第三方声明](THIRD_PARTY_NOTICES.md)
- [变更日志](CHANGELOG.md)

## 许可证

StarSky 采用 GNU General Public License version 2 或任一更高版本发布，即 `GPL-2.0-or-later`。详情见 [LICENSE](LICENSE)、[NOTICE.md](NOTICE.md) 和 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

Unity Editor、Unity 运行时、外部天文星表及其他单独获取的组件不因本仓库而被重新许可。分发源码或编译后的 Player 前，请阅读 [Docs/LICENSING.md](Docs/LICENSING.md)。
