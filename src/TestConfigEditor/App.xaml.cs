using System.Threading;
using System.Windows;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor;

public partial class App : Application
{
    private Mutex? _singleInstance;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _singleInstance = new Mutex(true, @"Local\TestConfigEditor.SingleInstance", out var createdNew);
        if (!createdNew) { MessageBox.Show("程序已经运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information); Shutdown(); return; }
        var logging = new LoggingService(); logging.Initialize();
        if (logging.InitializationWarning is not null) MessageBox.Show(logging.InitializationWarning, "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
        var validation = new ValidationService(); var json = new JsonConfigService(validation); var files = new FileService(); var dialogs = new WpfDialogService(files, json);
        var picked = await dialogs.PickConfigAsync();
        if (picked is null) { Shutdown(); return; }
        var vm = new MainWindowViewModel(picked.Path, picked.Config!, json, validation, files, new UndoService(), dialogs);
        var window = new MainWindow(vm); MainWindow = window; ShutdownMode = ShutdownMode.OnMainWindowClose; window.Show();
    }
    protected override void OnExit(ExitEventArgs e) { try { _singleInstance?.ReleaseMutex(); } catch { } _singleInstance?.Dispose(); base.OnExit(e); }
}
