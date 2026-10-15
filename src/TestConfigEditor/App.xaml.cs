using System.Threading;
using System.Windows;
using System.Windows.Threading;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;
using TestConfigEditor.Views;

namespace TestConfigEditor;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private LoggingService? _logging;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _singleInstance = new Mutex(true, @"Local\TestConfigEditor.SingleInstance", out var createdNew);
        if (!createdNew) { MessageBox.Show("程序已经运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information); Shutdown(); return; }

        _logging = new LoggingService(); _logging.Initialize();
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        if (_logging.InitializationWarning is not null) MessageBox.Show(_logging.InitializationWarning, "警告", MessageBoxButton.OK, MessageBoxImage.Warning);

        var validation = new ValidationService();
        var json = new JsonConfigService(validation);
        var files = new FileService();
        var dialogs = new WpfDialogService(files, json);
        var selectViewModel = new ConfigSelectViewModel(files, json, dialogs);
        var selectWindow = new ConfigSelectWindow(selectViewModel);
        var transitioned = false;

        selectViewModel.ErrorRaised += (_, message) => dialogs.ShowError("配置加载失败", message);
        selectViewModel.ConfigAccepted += (_, picked) =>
        {
            if (picked.Config is null) return;
            try
            {
                var viewModel = new MainWindowViewModel(picked.Path, picked.Config, json, validation, files,
                    new UndoService(), dialogs, new EditorSettingsStore());
                var editorWindow = new MainWindow(viewModel);
                MainWindow = editorWindow;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                editorWindow.Show();
                transitioned = true;
                selectWindow.Close();
            }
            catch (Exception ex)
            {
                _logging?.Error(ex.ToString());
                dialogs.ShowError("打开编辑器失败", ex.Message);
            }
        };
        selectWindow.Closed += (_, _) => { if (!transitioned) Shutdown(); };
        MainWindow = selectWindow;
        selectWindow.Show();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logging?.Error(e.Exception.ToString());
        MessageBox.Show($"程序发生未处理错误：{e.Exception.Message}", "程序错误", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _singleInstance?.ReleaseMutex(); } catch { }
        _singleInstance?.Dispose(); base.OnExit(e);
    }
}
