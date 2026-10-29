using System.Xml.Linq;
namespace TestConfigEditor.Tests;
public sealed class UiContractTests
{
    [Fact]
    public void MainWindowDeclaresRequiredSizeCommandsAndRegions()
    {
        var path = SourcePath("src", "TestConfigEditor", "MainWindow.xaml"); var doc = XDocument.Load(path); var root = doc.Root!;
        Assert.Equal("1400", root.Attribute("Width")?.Value); Assert.Equal("900", root.Attribute("Height")?.Value);
        var text = File.ReadAllText(path); Assert.Contains("打开配置", text); Assert.Contains("重新加载", text); Assert.Contains("校验配置", text); Assert.Contains("全文件已启用子项", text); Assert.Contains("全部开启", text); Assert.Contains("全部关闭", text); Assert.Equal(1, CountOccurrences(text, "EnableAllCommand")); Assert.Equal(1, CountOccurrences(text, "DisableAllCommand")); Assert.Contains("Key=\"S\" Modifiers=\"Control\"", text); Assert.Contains("Key=\"Z\" Modifiers=\"Control\"", text);
        Assert.Contains("Key=\"F2\" Modifiers=\"Control\"", text);
        Assert.Contains("OpenEditModeCommand", text);
        Assert.Contains("新增主项", text);
        Assert.Contains("新增子项", text);
        Assert.Contains("新增 Enable 通道", text);
        Assert.Contains("TreeView.ContextMenu", text);
        Assert.Contains("DataGrid.ContextMenu", text);
        Assert.Contains("ContextMenuService.IsEnabled=\"{Binding IsFullEditEnabled}\"", text);
        Assert.Contains("PreviewMouseWheel=\"DetailScroller_OnPreviewMouseWheel\"", text);
        Assert.DoesNotContain("<Button Content=\"新增", text);
        Assert.DoesNotContain("<Button Content=\"删除", text);
        Assert.Contains("Text=\"{Binding Location, Mode=OneWay}\"", text);
        Assert.Contains("Text=\"{Binding Message, Mode=OneWay}\"", text);
        var codeBehind = File.ReadAllText(SourcePath("src", "TestConfigEditor", "MainWindow.xaml.cs"));
        Assert.Contains("FindAncestor<TreeViewItem>(source)", codeBehind);
        Assert.Equal(2, CountOccurrences(text, "PreparingCellForEdit=\"DataGrid_OnPreparingCellForEdit\""));
        Assert.Equal(2, CountOccurrences(text, "ItemsSource=\"{x:Static services:UnitCatalog.PrefixOptions}\""));
        Assert.Equal(2, CountOccurrences(text, "ItemsSource=\"{x:Static services:UnitCatalog.BaseOptions}\""));
        Assert.Equal(2, CountOccurrences(text, "SelectedValue=\"{Binding UnitPrefix"));
        Assert.Equal(2, CountOccurrences(text, "IsEditable=\"True\" ItemsSource=\"{x:Static services:UnitCatalog.BaseOptions}"));
        Assert.Equal(2, CountOccurrences(text, "Padding=\"7,5,24,5\" ItemsSource=\"{x:Static services:UnitCatalog.PrefixOptions}"));
        Assert.Contains("comboBox.DropDownOpened += ComboBox_OnDropDownOpened", codeBehind);
        Assert.Contains("_openEditorComboBox?.IsDropDownOpen == true", codeBehind);
        Assert.Contains("scroller.ScrollToVerticalOffset(targetOffset)", codeBehind);
        Assert.Contains("ScrollTargetIntoDetailView(target)", codeBehind);
        Assert.DoesNotContain("ContainerFromElement(ProjectTree, source)", codeBehind);
    }
    [Fact]
    public void ConfigWindowDeclaresRequiredSize()
    {
        var path = SourcePath("src", "TestConfigEditor", "Views", "ConfigSelectWindow.xaml");
        var root = XDocument.Load(path).Root!;
        Assert.Equal("760", root.Attribute("Width")?.Value); Assert.Equal("520", root.Attribute("Height")?.Value);
        var text = File.ReadAllText(path);
        Assert.Contains("Background=\"#F3F5F8\"", text);
        Assert.Contains("CornerRadius=\"9\"", text);
        Assert.Contains("ItemsSource=\"{Binding Projects}\"", text);
        Assert.Contains("ItemsSource=\"{Binding SubDirectories}\"", text);
        Assert.Contains("直接选择 JSON 文件", text);
    }
    [Fact]
    public void AppDefinesUnifiedComboBoxTheme()
    {
        var text = File.ReadAllText(SourcePath("src", "TestConfigEditor", "App.xaml"));
        Assert.Contains("TargetType=\"ComboBox\"", text);
        Assert.Contains("TargetType=\"ComboBoxItem\"", text);
        Assert.Contains("PART_Popup", text);
        Assert.Contains("PART_EditableTextBox", text);
        Assert.Contains("Property=\"IsEditable\" Value=\"True\"", text);
        Assert.Contains("CornerRadius=\"6\"", text);
        Assert.Contains("#2478F2", text);
    }
    [Fact]
    public void ProjectUsesProvidedApplicationIcon()
    {
        var projectPath = SourcePath("src", "TestConfigEditor", "TestConfigEditor.csproj");
        var project = XDocument.Load(projectPath);
        var iconPath = project.Descendants("ApplicationIcon").Single().Value;
        var absoluteIconPath = Path.GetFullPath(iconPath, Path.GetDirectoryName(projectPath)!);
        Assert.True(File.Exists(absoluteIconPath));
        Assert.Equal([0, 0, 1, 0], File.ReadAllBytes(absoluteIconPath)[..4]);
    }

    [Fact]
    public void ProjectAndInstallerDeclareVersion112()
    {
        var projectText = File.ReadAllText(SourcePath("src", "TestConfigEditor", "TestConfigEditor.csproj"));
        var installerText = File.ReadAllText(SourcePath("installer", "TestConfigEditor.iss"));
        Assert.Contains("<Version>1.1.2</Version>", projectText);
        Assert.Contains("#define MyAppVersion \"1.1.2\"", installerText);
    }

    [Theory]
    [InlineData("EditModeSettingsWindow.xaml")]
    [InlineData("TemplateNameWindow.xaml")]
    [InlineData("NameInputWindow.xaml")]
    public void FullEditDialogsSizeToContentWithoutFixedHeight(string fileName)
    {
        var root = XDocument.Load(SourcePath("src", "TestConfigEditor", "Views", fileName)).Root!;
        Assert.Equal("Height", root.Attribute("SizeToContent")?.Value);
        Assert.Null(root.Attribute("Height"));
    }
    private static int CountOccurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;
    private static string SourcePath(params string[] parts)
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(System.IO.Path.Combine(root, "TestConfigEditor.sln"))) root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException();
        return System.IO.Path.Combine([root, .. parts]);
    }
}
