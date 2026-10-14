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
        Assert.DoesNotContain("ContextMenu", text);
        Assert.Contains("Text=\"{Binding Location, Mode=OneWay}\"", text);
        Assert.Contains("Text=\"{Binding Message, Mode=OneWay}\"", text);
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
    private static int CountOccurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;
    private static string SourcePath(params string[] parts)
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(System.IO.Path.Combine(root, "TestConfigEditor.sln"))) root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException();
        return System.IO.Path.Combine([root, .. parts]);
    }
}
