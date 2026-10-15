# 测试配置编辑器

用于编辑 `D:\PrjFolder\Prj_Config` 下各项目子项目录中的 `SequenceParamCFG.json`。应用采用 WPF、.NET 8 和 MVVM，支持配置校验、安全保存、未知字段保留及撤销。

## 环境要求

- Windows 10/11 x64
- 源码构建需要 .NET 8 SDK
- 自包含发布版无需在目标电脑另行安装 .NET

## 构建与测试

```powershell
dotnet build .\TestConfigEditor.sln -c Release
dotnet test .\TestConfigEditor.sln -c Release
```

## 发布

```powershell
dotnet publish .\src\TestConfigEditor\TestConfigEditor.csproj `
  -c Release -r win-x64 --self-contained true `
  -o .\publish\win-x64

ISCC.exe .\installer\TestConfigEditor.iss
```

发布目录包含 `TestConfigEditor.exe`、运行依赖及 `配置说明.txt`，安装程序生成到 `release` 目录。

## 配置约定

- 固定根目录：`D:\PrjFolder\Prj_Config`
- 根目录的第一层文件夹是项目目录，项目目录的直接子文件夹是可选配置子项
- 选择窗口忽略 `FamilyCFG`（不区分大小写），也支持直接选择 JSON 文件
- 数值字段 `SetVal`、`Low`、`High` 以字符串保存，校验时按普通十进制数解析
- 每条 ParamCFG 必须满足 `Low ≤ SetVal ≤ High`
- `CompType` 在界面显示中文，保存时写回约定的英文代码
- 未知 JSON 字段不显示、不允许编辑，但保存时会保留

## 主要操作

- `Ctrl+S` 保存，`Ctrl+Z` 撤销
- 顶层项目及子测试项结构只读，不支持新增、删除或重命名
- 右侧显示整个文件中已启用的子测试项及 Enable 通道
- “全部开启”和“全部关闭”作用于当前文件内全部 Enable 通道
- 校验错误会显示在底部错误面板，可点击“定位”跳转

## 项目结构

- `src/TestConfigEditor`：WPF 应用源码
- `tests/TestConfigEditor.Tests`：xUnit 自动化测试
- `installer/TestConfigEditor.iss`：Inno Setup 安装包脚本
- `docs`：用户、维护和发布文档
- `tools`：文档生成等维护工具

## 文档

- [使用操作说明（PDF）](docs/使用操作说明.pdf)
- [使用操作说明（Markdown）](docs/使用操作说明.md)
- [软件维护规范](docs/软件维护规范.md)
- [安装包制作与发布教程](docs/安装包制作与发布教程.md)
