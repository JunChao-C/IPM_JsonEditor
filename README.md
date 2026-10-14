# 测试配置编辑器

用于编辑 `D:\PrjFolder\Prj_Config` 下各项目子项目录中的 `SequenceParamCFG.json`。应用采用 WPF、.NET 8 和 MVVM，支持配置校验、安全保存、未知字段保留及撤销。

## 环境要求

- Windows 10/11 x64
- 源码构建需要 .NET 8 SDK
- `publish\win-x64` 中的发布版为 self-contained，运行时无需另行安装 .NET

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
```

发布目录包含 `TestConfigEditor.exe`、运行依赖及 `配置说明.txt`。

## 配置约定

- 固定根目录：`D:\PrjFolder\Prj_Config`
- 根目录的第一层文件夹是项目目录，项目目录的直接子文件夹是可选配置子项
- 选择窗口先选择项目目录，再列出该项目的直接子项目录，并忽略 `FamilyCFG`（不区分大小写）
- 也可通过“直接选择 JSON 文件”打开固定根目录以外的配置文件
- 数值字段 `SetVal`、`Low`、`High` 以字符串保存，校验时按普通十进制数解析
- 每条 ParamCFG 必须满足 `Low ≤ SetVal ≤ High`
- `CompType` 在界面显示中文，保存时写回约定的英文代码
- 未知 JSON 字段不显示、不允许编辑，但保存时会置于已知字段之后重新写回
- JSON 使用 UTF-8 和统一缩进，数组顺序不会自动调整

## 操作说明

- 配置选择：先选择项目，再选择子项目录；也可直接浏览并选择 JSON 文件
- 工具栏：打开配置、重新加载、保存、校验配置
- 快捷键：`Ctrl+S` 保存，`Ctrl+Z` 撤销
- 顶层项目及子测试项结构只读，不支持新增、删除或重命名
- 右侧按“顶层项目 → 已启用子测试项 → Enable 通道”显示整个文件的启用状态；通道默认折叠在子测试项下
- 顶部工具栏的“全部开启”和“全部关闭”作用于当前文件内所有 Enable 通道，并可通过 `Ctrl+Z` 整体撤销
- 修改 `Comment` 时允许多行输入，保存时换行转换为空格，并保留其他空格
- 有校验错误时底部错误面板自动显示；点击“定位”可跳转到对应项目和字段

## 项目结构

- `src/TestConfigEditor`：WPF 应用、Models、ViewModels、Services、Commands、Controls 和 Views
- `tests/TestConfigEditor.Tests`：xUnit 自动化测试

## 配套文档

- `output/pdf/使用操作说明.pdf`：面向配置维护人员的完整操作手册
- `output/pdf/软件维护规范.pdf`：当前架构、数据、校验、测试与维护约束
- `output/pdf/安装包制作与发布教程.pdf`：自包含发布、Inno Setup、签名和目标机验收流程
- `docs/*.md`：上述文档的可编辑源稿

安装 Python 和 ReportLab 后，可运行以下命令重新生成 PDF：

```powershell
python .\tools\build_documentation_pdfs.py
```
