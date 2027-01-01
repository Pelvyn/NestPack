# NestPack

**把一个完整的应用文件夹，装进一个 EXE。** 真 WinUI 3 界面，33 种界面语言，AGPL-3.0-or-later，内置安全与免责声明。

NestPack 是一个 Windows x64 单文件打包器：选择一个包含主程序的文件夹（主程序可以是启动器，也可以是应用本体），NestPack 会把整个目录树——主 EXE、DLL、插件、资源、空文件夹——压缩并封装成一个独立的 `.exe`。生成的 EXE 带有自定义图标与版本信息，可以直接发给没有安装 .NET 的用户。

> **真实 WinUI 3**：界面由 Windows App SDK / WinUI 3 原生控件构成（`NavigationView`、`InfoBar`、`ContentDialog`、`ProgressBar`、原生 Picker 等），不是 WPF 或自绘控件。

<!-- LANG_LINKS_START -->
**语言 / Languages:** [English](README.en.md) · [简体中文](README.md) · [繁體中文](docs/i18n/README.zh-Hant.md) · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Español](docs/i18n/README.es.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Italiano](docs/i18n/README.it.md) · [Português (Brasil)](docs/i18n/README.pt-BR.md) · [Português (Portugal)](docs/i18n/README.pt-PT.md) · [Русский](docs/i18n/README.ru.md) · [Українська](docs/i18n/README.uk.md) · [Polski](docs/i18n/README.pl.md) · [Nederlands](docs/i18n/README.nl.md) · [Svenska](docs/i18n/README.sv.md) · [Dansk](docs/i18n/README.da.md) · [Norsk bokmål](docs/i18n/README.nb.md) · [Suomi](docs/i18n/README.fi.md) · [Čeština](docs/i18n/README.cs.md) · [Slovenčina](docs/i18n/README.sk.md) · [Magyar](docs/i18n/README.hu.md) · [Română](docs/i18n/README.ro.md) · [Български](docs/i18n/README.bg.md) · [Ελληνικά](docs/i18n/README.el.md) · [Türkçe](docs/i18n/README.tr.md) · [العربية](docs/i18n/README.ar.md) · [עברית](docs/i18n/README.he.md) · [हिन्दी](docs/i18n/README.hi.md) · [Bahasa Indonesia](docs/i18n/README.id.md) · [Bahasa Melayu](docs/i18n/README.ms.md) · [ไทย](docs/i18n/README.th.md) · [Tiếng Việt](docs/i18n/README.vi.md)

**安全声明 / Disclaimers:** [中文 / English](DISCLAIMER.md) · [繁體中文](docs/i18n/DISCLAIMER.zh-Hant.md) · [日本語](docs/i18n/DISCLAIMER.ja.md) · [한국어](docs/i18n/DISCLAIMER.ko.md) · [Español](docs/i18n/DISCLAIMER.es.md) · [Français](docs/i18n/DISCLAIMER.fr.md) · [Deutsch](docs/i18n/DISCLAIMER.de.md) · [Italiano](docs/i18n/DISCLAIMER.it.md) · [Português (Brasil)](docs/i18n/DISCLAIMER.pt-BR.md) · [Português (Portugal)](docs/i18n/DISCLAIMER.pt-PT.md) · [Русский](docs/i18n/DISCLAIMER.ru.md) · [Українська](docs/i18n/DISCLAIMER.uk.md) · [Polski](docs/i18n/DISCLAIMER.pl.md) · [Nederlands](docs/i18n/DISCLAIMER.nl.md) · [Svenska](docs/i18n/DISCLAIMER.sv.md) · [Dansk](docs/i18n/DISCLAIMER.da.md) · [Norsk bokmål](docs/i18n/DISCLAIMER.nb.md) · [Suomi](docs/i18n/DISCLAIMER.fi.md) · [Čeština](docs/i18n/DISCLAIMER.cs.md) · [Slovenčina](docs/i18n/DISCLAIMER.sk.md) · [Magyar](docs/i18n/DISCLAIMER.hu.md) · [Română](docs/i18n/DISCLAIMER.ro.md) · [Български](docs/i18n/DISCLAIMER.bg.md) · [Ελληνικά](docs/i18n/DISCLAIMER.el.md) · [Türkçe](docs/i18n/DISCLAIMER.tr.md) · [العربية](docs/i18n/DISCLAIMER.ar.md) · [עברית](docs/i18n/DISCLAIMER.he.md) · [हिन्दी](docs/i18n/DISCLAIMER.hi.md) · [Bahasa Indonesia](docs/i18n/DISCLAIMER.id.md) · [Bahasa Melayu](docs/i18n/DISCLAIMER.ms.md) · [ไทย](docs/i18n/DISCLAIMER.th.md) · [Tiếng Việt](docs/i18n/DISCLAIMER.vi.md)
<!-- LANG_LINKS_END -->

## 核心特性

- **真 WinUI 3 桌面应用**：Windows App SDK 自包含，Mica 背景（Windows 11；Windows 10 自动退回纯色），原生标题栏，跟随系统深浅色。
- **一个文件夹 → 一个 EXE**：保留目录结构、空文件夹；自动收集主程序、依赖 DLL、插件与资源。
- **首次准备一次，之后零解压**：原生 C++ 启动器（stub）首次启动时校验并释放到 `%LOCALAPPDATA%\NestPack\Cache\<指纹>\`，之后启动直接 `CreateProcess` 主程序，不再解压、不再重复校验。
- **主程序自由选择**：文件夹里若有多个 `.exe`，可在列表中指定哪一个作为启动目标（启动器或应用本体均可）。
- **图标与版本信息**：默认从主程序提取图标；也可以选择自己的 `.ico`；把应用名、版本号写入生成 EXE 的 `RT_VERSION` 与图标资源。
- **33 种界面语言**：English、简体中文、繁體中文、日本語、한국어、Español、Français、Deutsch、Italiano、Português (Brasil/Portugal)、Русский、Українська、Polski、Nederlands、Svenska、Dansk、Norsk bokmål、Suomi、Čeština、Slovenčina、Magyar、Română、Български、Ελληνικά、Türkçe、العربية、עברית、हिन्दी、Bahasa Indonesia、Bahasa Melayu、ไทย、Tiếng Việt。**默认语言只使用中文或英文**：中文 Windows 默认简体/繁体中文，其他系统默认英文；其余 31 种语言可在「关于 → 界面语言」手动选择；阿拉伯语自动 RTL。
- **缓存管理**：查看、打开、删除单个应用的缓存或一键清空；不会影响已经生成的 EXE。
- **CLI**：同一个 `NestPack.exe` 也支持命令行打包，方便 CI。
- **手写 SVG 图标**：`assets/icon.svg` 为手写矢量图标（渐变圆角方块 + 白色“碗形 nest” + 等距立方体），由 Edge headless 离线渲染为 PNG/ICO，**没有使用任何 AI 图像生成**。
- **安全与责任声明**：打包页摘要区和「关于 → 安全与责任」均显示本地化免责声明；仓库根目录 [DISCLAIMER.md](DISCLAIMER.md) 提供完整中英文条款，其他语言译本见 [docs/i18n](docs/i18n/)。NestPack 仅封装你选择的文件，不扫描、不审核、不背书其内容，打包与分发责任由使用者自行承担。

## 它是怎么工作的

```
┌──────────────────────────── NestPack.exe ─────────────────────────────┐
│  原始 Win32 资源（图标 / 版本信息，打包时被修补）                        │
│  ┌──────────────┐  ┌──────────────────────────────────────────────┐   │
│  │ 原生 C++ stub │  │ 压缩数据（逐文件 raw Deflate）+ 清单 + SHA-256 │   │
│  └──────────────┘  └──────────────────────────────────────────────┘   │
│  footer: NESTPKF1 + index                                              │
└────────────────────────────────────────────────────────────────────────┘
```

1. **打包**：`BundlePacker` 扫描文件夹，生成清单（路径、大小、CRC32、SHA-256），按所选压缩级别写入数据区，把 `stub.exe` 作为模板拼接数据，再用 `StubResourcePatcher` 写入图标与版本信息。
2. **首次启动**：stub 检查 `%LOCALAPPDATA%\NestPack\Cache\<指纹>\.ready`；没有则显示启动画面，校验并解压到临时目录后原子改名为最终缓存目录，再写 `.ready`。同一指纹用互斥锁 `Local\NestPack.Cache.<指纹>` 串行化，多个实例同时启动不会重复解压。
3. **后续启动**：`.ready` 命中后直接以缓存目录为工作目录启动主程序，不读压缩数据、不解压。
4. **为什么叫“不需要实时解压”**：Windows 不能在完全“不落盘”的情况下运行任意多文件应用，所以首次启动必须准备一次缓存；之后每次启动都是直接运行缓存中的主程序。删除缓存后，下次启动会重新准备一次。

### 边界与限制

- 输出为 **Windows x64**，支持 Windows 10 / 11 x64；生成的 EXE 使用原生 C++ 启动器，**不需要 .NET 运行时**。
- **不支持** 32 位 / ARM64 目标；单文件上限 **2 GB**；符号链接与目录联接（junction）会被跳过。
- 生成的 EXE **默认没有代码签名**，首次分发可能触发 SmartScreen 提示；正式发布请使用自己的代码签名证书签名。
- 若主程序依赖系统 WebView2 Runtime、VC++ 运行库等外部组件，这些环境依赖仍由目标机器提供。
- 缓存目录位置：`%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`；旧版本 EXE 的缓存会一直保留，直到在「缓存」页手动清理。

## 使用

### 图形界面

直接运行 `NestPack.exe`：

1. 把应用文件夹拖进虚线框，或点击选择文件夹。
2. 在「主程序」下拉框里选择要启动的 `.exe`（默认是根目录最大的 EXE）。
3. 按需修改应用名称、版本号、输出路径、压缩级别和图标。
4. 点击「生成单文件 EXE」。首次出现同名输出时会请求确认覆盖。
5. 生成的 EXE 可以直接复制到其它机器运行；「缓存」页可查看和管理本机缓存。

### 命令行（CLI）

```powershell
NestPack.exe pack <source-folder> -o <output.exe> [options]
```

| 选项 | 说明 |
| --- | --- |
| `-o, --output <file>` | 输出 EXE 路径（必填） |
| `--exe <relative>` | 主程序相对源文件夹的路径（默认：根目录最大的 `.exe`） |
| `--name <name>` | 应用显示名称（默认：主程序文件名） |
| `--version <version>` | 应用版本（默认：主程序版本或 `1.0.0`） |
| `--publisher <name>` | 写入版本信息的发布者 |
| `--compress <mode>` | `none` / `fast` / `optimal`（默认）/ `smallest` |
| `--icon <file.ico>` | 自定义图标（默认从主程序提取） |
| `--workdir-root` | 启动时使用缓存根目录作为工作目录（默认使用主程序所在子目录） |
| `--quiet` | 只输出最终结果 |
| `-h, --help` | 显示帮助 |

> `NestPack.exe` 是 GUI 子系统程序，在 PowerShell 中直接运行 CLI 时 stdout 不会回显到当前控制台；可加 `--quiet` 以外的输出重定向或使用 `cmd /c start /wait` 获取输出。把 `NestPack.exe` 改名为任意名称仍可正常使用 CLI。

## 构建

### 依赖

- .NET SDK 10（`net10.0-windows10.0.19041.0`）
- Windows App SDK / WinUI 3 的 NuGet 包（项目引用 `Microsoft.WindowsAppSDK` 2.7.2 与 `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654）
- MinGW-w64（g++、windres，**可选**）：只在需要从 C++ 源码重新编译原生 stub 时使用；不安装时会自动使用仓库自带的预编译 stub（以 Base64 文本存储）

### 一键构建

```powershell
pwsh -File build.ps1
```

脚本会：

1. 运行 `tools/prepare-assets.ps1`，从 `src/NestPack.Gui/Assets/*.b64` 解码生成 `app.ico`、`app-icon.png` 与 `stub.exe`（文件已存在且较新时跳过）；
2. 如果检测到 MinGW，用 `windres` + `g++` 编译 `src/NestPack.Stub/nestpack_stub.cpp` 并更新 `src/NestPack.Gui/Assets/stub.exe`；否则沿用上一步解码出的预编译 stub；
3. 用 `dotnet build -c Debug -p:Platform=x64` 构建 WinUI 3 界面。

也可直接只构建界面（MSBuild 会在需要时自动调用 `prepare-assets.ps1`）：

```powershell
dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64
```

> 二进制资源说明：为了让仓库能通过纯文本方式镜像，`app.ico`、`app-icon.png` 与 `stub.exe` 以 `.b64` 文本副本保存在 `src/NestPack.Gui/Assets/`；解码后的真实文件已被 `.gitignore` 忽略。改动这些二进制资源后，请重新生成对应的 `.b64` 文件（行宽 120 列的 Base64 文本）。

### 发布

```powershell
dotnet publish src/NestPack.Gui/NestPack.Gui.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained true
```

> WinUI 3 自包含发布体积较大（Windows App SDK 运行时会带出数百 MB 文件），这是未安装 Windows App Runtime 的机器直接运行真 WinUI 3 的代价；如需减小体积，可改为框架依赖发布并要求目标机器安装 Windows App Runtime。

## 项目结构

```
NestPack/
├─ assets/                      手写 SVG 图标（PNG/ICO 由 tools/build-icons.py 本地生成）
├─ src/
│  ├─ NestPack.Stub/            原生 C++ 启动器（stub）
│  │  ├─ nestpack_stub.cpp      首次准备缓存 + 之后直接启动
│  │  ├─ stub_locales.inc       启动器 33 种语言文本表
│  │  └─ third_party/           miniz（MIT）
│  └─ NestPack.Gui/             WinUI 3 打包器
│     ├─ MainWindow.xaml(.cs)   真 WinUI 3 界面
│     ├─ Bundle/                打包格式、压缩、图标、版本信息、资源修补
│     ├─ Localization/          33 种语言包与本地化服务
│     ├─ Services/              缓存、最近记录、设置
│     └─ Assets/                应用图标与 stub（含 *.b64 文本副本）
├─ tests/sample-src/            测试用样本应用源码
├─ tools/
│  ├─ prepare-assets.ps1        从 *.b64 还原二进制资源
│  └─ build-icons.py            图标缩放/ICO 生成脚本
├─ build.ps1                    解码资源 + 可选编译 stub + 构建 GUI
├─ docs/i18n/                   31 种其他语言的 README 与免责声明译本（机器翻译）
├─ DISCLAIMER.md                安全与免责声明（中英文，权威版本）
├─ LICENSE                      AGPL-3.0-or-later 全文
├─ README.md                    中文 README
└─ README.en.md                 英文 README
```

## 语言与翻译

- 语言包位于 `src/NestPack.Gui/Localization/Locales/*.json`，文件名即语言代码，作为嵌入资源打包。
- 共 33 种：`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`es`、`fr`、`de`、`it`、`pt-BR`、`pt-PT`、`ru`、`uk`、`pl`、`nl`、`sv`、`da`、`nb`、`fi`、`cs`、`sk`、`hu`、`ro`、`bg`、`el`、`tr`、`ar`、`he`、`hi`、`id`、`ms`、`th`、`vi`。
- 英文与简体中文为手工维护的基准文案；其余语言包由 Bing Translator 批量生成初稿后做占位符与路径完整性校验，欢迎母语者提交校对 PR。
- 33 个语言包已全部随程序嵌入，并通过键名一致、无空值、占位符与缓存路径完整性校验；「关于 → 界面语言」中的选择会写入 `%LOCALAPPDATA%\NestPack\settings.json`，重启后保持。未保存设置时，界面默认语言为中文（中文 Windows）或英文（其他系统），不会自动选择其他 31 种语言。
- stub 启动画面/错误提示默认同样为中文或英文（中文 Windows 用中文，其他系统用英文）。
- 仓库文档也已多语言化：根目录提供中文 [README.md](README.md) 与英文 [README.en.md](README.en.md)，`docs/i18n/` 提供其余 31 种语言的 `README.<语言>.md` 与 `DISCLAIMER.<语言>.md`；这些译本由机器翻译生成，仅供阅读参考，如有歧义以中文、英文版本为准。顶部语言链接区可快速切换。

## 安全与免责声明

NestPack 只做本地压缩封装，**不会扫描、审核或背书你打包的任何内容**。你对自己打包、生成和分发的程序负全部责任；请只打包你信任的软件，遵守适用法律与第三方许可证，并在分发前自行进行安全扫描、代码审计和数字签名。生成的 EXE 默认未签名，可能触发 Windows SmartScreen 提示；严禁将本软件用于制作或传播恶意软件及其他违法活动。

完整中英文条款见 [DISCLAIMER.md](DISCLAIMER.md)（权威版本，中英文具有同等效力）；其他语言译本见 `docs/i18n/DISCLAIMER.<语言>.md`，均为机器翻译，仅供参考，如有歧义以中英文版本为准。软件内的打包页摘要区与「关于 → 安全与责任」也会显示这份声明的本地化摘要。仓库顶部的语言链接区可以直接跳转到各语言 README 与声明。

## 许可

NestPack 以 **GNU Affero General Public License v3.0 or later（AGPL-3.0-or-later）** 发布，全文见 [LICENSE](LICENSE)。安全与免责声明见 [DISCLAIMER.md](DISCLAIMER.md)。

- 你可以自由使用、研究、分享和修改本软件；
- 修改后的版本、通过网络提供服务的版本也必须以同一许可开源；
- 生成的单文件应用（你打包的自有软件）不受 AGPL 约束，可自由分发。

第三方组件：启动器内嵌 [miniz](https://github.com/richgel999/miniz)（MIT）；界面基于 Windows App SDK / WinUI 3（MIT）。

## 图标

`assets/icon.svg` 是手写 SVG（无 AI 图像生成）；`tools/build-icons.py` 使用 Pillow 将 Edge headless 渲染的 1024px PNG 生成多尺寸 ICO/PNG。仓库只提交文本资源；Windows 构建所需的 `app.ico` 与 `app-icon.png` 会在构建时由 `tools/prepare-assets.ps1` 从 `.b64` 还原。
