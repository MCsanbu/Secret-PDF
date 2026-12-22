# Secret-Note

> 以文档为中心的跨平台软件：统一的文档阅读、手写书写、批注与演示体验。

Secret-Note 是 [Secret-PDF](https://github.com/MCsanbu/Secret-PDF) 的继任项目。它在保留原项目"流畅手写批注"这一核心价值的基础上，**重构为跨平台架构**，采用传统 Office Ribbon 风格界面，并引入 Office 文档处理、临时笔记、演示模式、AI 辅助与自动更新能力。

---

## 当前状态（如实说明）

本项目处于 **Phase 1–5**：已完成架构重构、共享核心层、Ribbon UI、**PDF 渲染（PDFium）**、**Office 文档（LibreOffice）**、**手写画布**与**更新下载器**，并在本仓库所声明的 Linux 环境**真实编译、运行、测试通过**；**Windows x64 自包含发布包已产出**（真机运行待 Windows 环境）。

| 能力 | 状态 |
|---|---|
| 跨平台架构（Core 共享层 + 平台适配） | ✅ 已完成 |
| 共享核心层（文档/批注/绘图/撤销重做/设置/.tnote/更新/AI 抽象） | ✅ 已完成，40 项单元测试通过 |
| Office Ribbon UI（8 个选项卡） | ✅ 已完成，可编译运行（含截图） |
| 图片文档（png/jpg）打开、缩放、缩略图 | ✅ 已完成，真实验证 |
| PDF 渲染（PDFium，Docnet.Core） | ✅ 已完成，真实验证（多页渲染 + 截图） |
| Word/Excel/PPT（LibreOffice → PDF → PDFium） | ✅ 已完成，真实验证（需系统安装 LibreOffice） |
| 手写批注（画布/压感/橡皮/图形/撤销重做） | ✅ 已完成，真实验证（截图 + 几何单测） |
| 更新下载器（进度/续传/SHA-256/安全解压） | ✅ 已完成，端到端单测通过 |
| Windows x64 自包含发布包 | ✅ 已产出 ZIP（真机运行待 Windows 环境） |
| Android / iPadOS | ⚠️ 仅项目骨架，未构建验证 |

> 详见 [测试报告](docs/测试报告.md) 与 [开发分析报告](docs/开发分析报告.md)。**未在本环境验证的能力均明确标注，不做虚报。**

---

## 项目结构

```
Secret-Note/
├── src/
│   ├── SecretNote.Core/            # 纯逻辑共享层（无 UI/平台依赖）
│   │   ├── Documents/              # 文档模型、适配器接口、管理器、最近文件
│   │   ├── Annotations/            # 笔迹/图形/文本/便签批注 + .snote 持久化
│   │   ├── Drawing/                # 笔迹点、笔参数、坐标变换、空间索引
│   │   ├── Commands/               # 命令式撤销/重做（≥100 步）
│   │   ├── Input/                  # 鼠标/手指/触控笔输入模型
│   │   ├── Notes/                  # .tnote 临时笔记格式
│   │   ├── AI/                     # AIProvider 抽象（本地/云端）
│   │   ├── Settings/               # 设置模型 + JSON 持久化
│   │   └── Updates/                # 语义版本、Manifest、SHA-256 校验
│   ├── SecretNote.App/             # Avalonia 桌面应用（Windows/Linux 共享 Ribbon UI）
│   ├── SecretNote.Tests/           # xUnit 单元测试（Linux 真实执行）
│   ├── SecretNote.Platform.Android/# Android 骨架（实验性）
│   ├── SecretNote.Platform.iOS/    # iPadOS 骨架（实验性）
│   └── SecretNote.Updater/         # Windows 独立更新程序
├── scripts/                        # DEB 打包 / Manifest 生成
├── .github/workflows/              # CI/CD（测试 + 各平台构建 + Release）
├── docs/                           # 架构、LibreOffice、AI、更新、测试报告
├── Resources/                      # Icons / Themes / Fonts
└── SecretNote.sln
```

---

## 技术栈

- **C# / .NET 8**
- **Avalonia UI 11**（跨平台桌面 UI，Windows/Linux 共享一套 Ribbon 界面）
- **LibreOffice**（Office 文档处理，CLI 进程方式）
- **PDFium**（PDF 渲染，Docnet.Core 绑定）/ **PDFsharp**（矢量批注导出，待接入）
- 纯逻辑共享层 + 平台适配层

> 框架选型对比见 [开发分析报告](docs/开发分析报告.md) §4。

---

## 快速开始

### 环境要求

- .NET 8 SDK（8.0.x）
- Linux 桌面运行需 X11/Wayland；无显示环境可用 `xvfb-run`

### 构建与运行

```bash
# 构建
dotnet build Secret-Note.sln -c Release

# 运行（Linux，可附带文件路径直接打开）
dotnet run --project src/SecretNote.App -c Release -- /path/to/file.png

# 运行测试
dotnet test src/SecretNote.Tests/SecretNote.Tests.csproj -c Release
```

### 发布

```bash
# Windows x64 自包含（App 为目录 + pdfium.dll，Updater 为单文件）
dotnet publish src/SecretNote.App -c Release -r win-x64 --self-contained true
dotnet publish src/SecretNote.Updater -c Release -r win-x64 --self-contained true

# Linux x64 自包含
dotnet publish src/SecretNote.App -c Release -r linux-x64 --self-contained true
```

---

## 平台支持矩阵

| 平台 | 目标系统 | 发布形式 | 状态 |
|---|---|---|---|
| Windows | Windows 10/11 x64 | EXE / ZIP | ✅ 可编译，待真机验证 |
| Linux | Debian 系 | DEB | ✅ 已实测运行（Ubuntu 24.04） |
| Android | 平板/手机 | APK | ⚠️ 骨架，需 Android workload |
| iPadOS | iPad | IPA / App Store | ⚠️ 骨架，需 macOS + 签名 |

---

## 文档索引

- [开发分析报告](docs/开发分析报告.md) — 原仓库分析、技术选型、分阶段计划
- [跨平台架构说明](docs/跨平台架构说明.md)
- [LibreOffice 集成说明](docs/LibreOffice-集成说明.md)
- [AI 功能设计](docs/AI-功能设计.md)
- [自动更新说明](docs/自动更新说明.md)
- [测试报告](docs/测试报告.md) — 实测结果与已知问题

---

## 命名规范

| 项目 | 名称 |
|---|---|
| 软件名称 | Secret-Note |
| Windows 主程序 | Secret-Note.exe |
| 更新程序 | SecretNoteUpdater.exe |
| 解决方案 | Secret-Note.sln |
| 发布包 | Secret-Note-v&lt;版本&gt;-&lt;平台标识&gt; |

原项目名 Secret-PDF 仅作为历史项目名保留。

---

## 许可证

本项目仅供学习与个人使用。第三方组件许可见发布包内说明：PDFium（BSD-3-Clause）、PDFsharp（MIT）、.NET Runtime（MIT）、Avalonia UI（MIT）、LibreOffice（MPL-2.0）。
