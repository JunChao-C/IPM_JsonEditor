# 测试配置编辑器

用于编辑 `D:\PrjFolder\Prj_Config` 下各项目子项目录中的 `SequenceParamCFG.json`。应用采用 WPF、.NET 8 和 MVVM，支持客户模式与全编辑模式、配置校验、安全保存、未知字段保留及撤销。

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
- `Enable` 数组元素固定使用 `{ "Name": "通道名", "Val": true }`；`Val` 必须是 JSON 布尔值，保存时同样写为布尔值
- 每条 ParamCFG 必须满足 `Low ≤ SetVal ≤ High`
- `CompType` 在界面显示中文，保存时写回约定的英文代码
- 未知 JSON 字段不显示、不允许编辑，但保存时会置于已知字段之后重新写回
- JSON 使用 UTF-8 和统一缩进，数组顺序不会自动调整

## 操作说明

- 配置选择：先选择项目，再选择子项目录；也可直接浏览并选择 JSON 文件
- 工具栏：打开配置、重新加载、保存、校验配置
- 快捷键：`Ctrl+S` 保存，`Ctrl+Z` 撤销，`Ctrl+F2` 打开编辑模式设置
- 默认客户模式可编辑 Unit，但名称和配置结构保持受限；全编辑模式进一步开放名称及主项、子项、Enable、ParamCFG 与 Limits 的新增、删除和重命名
- Unit 支持 `p/n/µ/m/无前缀/k/M/G` 与 `A、V、W、Ω、H、F、Hz`；界面使用工程单位，JSON 始终保存基本单位（`Ω` 保存为 `Ohm`）
- 全编辑模式的结构操作集中在左侧项目树、Enable 区域、ParamCFG 表格和 Limits 表格的右键菜单中
- 新增主项或子项时从当前 JSON 的任意同类项目选择模板；新增 ParamCFG 或 Limits 时从当前子项选择模板
- 全编辑模式仅用于防止误操作，不是身份认证或安全权限边界；“下次启动时无需再次选择”只保存在当前 Windows 用户设置中
- 右侧按“顶层项目 → 已启用子测试项 → Enable 通道”显示整个文件的启用状态；通道默认折叠在子测试项下
- 顶部工具栏的“全部开启”和“全部关闭”作用于当前文件内所有 Enable 通道，并可通过 `Ctrl+Z` 整体撤销
- 修改 `Comment` 时允许多行输入，保存时换行转换为空格，并保留其他空格
- 有校验错误时底部错误面板自动显示；点击“定位”可跳转到对应项目和字段

## 项目结构

- `src/TestConfigEditor`：WPF 应用、Models、ViewModels、Services、Commands、Controls 和 Views
- `tests/TestConfigEditor.Tests`：xUnit 自动化测试
- `installer/TestConfigEditor.iss`：Inno Setup 安装包脚本
- `docs`：可编辑维护文档
- `tools`：文档生成等维护工具
- `Userfile_In` 与 `output`：仅存在于本地工作区，已从 Git 排除

## 配套文档

- `docs/客户使用操作说明.md`：仅包含客户日常可见功能
- `docs/内部使用操作说明.md`：包含全编辑模式及全部结构维护功能
- `docs/软件维护规范.md`：代码架构、校验、测试和发布维护约束

PDF 由源稿生成到本地 `output/pdf`，该目录不会提交到 Git。

安装 Python 和 ReportLab 后，可运行以下命令重新生成三份 PDF：

```powershell
python .\tools\build_documentation_pdfs.py
```
