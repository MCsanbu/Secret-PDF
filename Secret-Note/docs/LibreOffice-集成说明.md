# LibreOffice 集成说明

## 1. 集成方式

Office 文档处理以 **LibreOffice** 为基础方案，采用**独立进程 + 命令行**方式：

```
soffice --headless --convert-to pdf --outdir <输出目录> <输入文件>
```

文档渲染统一走「Office → PDF → PDF 渲染管线」，避免为 Word/Excel/PPT 分别设计独立引擎。

## 2. 代码位置

`src/SecretNote.App/Services/LibreOfficeAdapter.cs`

- `Detect()`：在 PATH 与常见安装位置探测 `soffice` / `libreoffice`；
- `ConvertToPdfAsync()`：进程启动、3 分钟超时、退出码检查、残留进程清理。

## 3. 依赖关系

| 平台 | 部署方式 |
|---|---|
| Windows | 用户安装 LibreOffice，或随应用分发便携版（`LibreOfficePortable`） |
| Linux | `apt install libreoffice`（或 snap），`Detect()` 自动发现 |
| Android / iPadOS | **无法直接嵌入桌面 LibreOffice**，Office 能力受限 |

## 4. 能力边界（如实）

- 桌面端可提供：文档打开（转 PDF 后阅读）、格式转换、PDF 导出、打印；
- 文档**编辑**以 LibreOffice 实际支持为准，未经完整测试前不宣称"完整 Office 编辑"；
- 未安装 LibreOffice 时，应用在状态栏显示 `LibreOffice: False`，Office 打开功能不可用并给出明确提示；
- 移动端 Office 功能受限，以「查看 + 批注 + 导出」为主。

## 5. 进程管理要点

- 使用 `Process` + `WaitForExitAsync` 等待，超时 `Kill(entireProcessTree: true)`；
- `finally` 中确保进程退出，避免程序关闭后残留 soffice 进程；
- 转换失败时读取标准错误并抛出明确异常，而非静默失败。
