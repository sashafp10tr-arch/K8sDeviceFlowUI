using System.Windows;

namespace K8sDeviceFlowUI;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private Services.NotificationService? _notificationService;
    private ViewModels.MainViewModel? _mainViewModel;
    private Services.RuntimeLogTerminalService? _runtimeLogWindowService;
    private Services.LogFollowManager? _logFollowManager;

    protected override void OnStartup(StartupEventArgs e)
    {
        Services.RuntimeDiagnostics.StartNewSession();

        // Simple service locator – for real DI use something like Microsoft.Extensions.DependencyInjection
        var kubernetes = new Services.KubernetesService();
        _notificationService = new Services.NotificationService();
        var clipboardService = new Services.ClipboardService();
        var logViewer = new Services.LogViewerService(clipboardService, _notificationService);
        var statusMessageParser = new Services.StatusMessageParser();
        var settingsService = new Services.AppSettingsService();
        var skinService = new Services.SkinService();
        var userDialogService = new Services.UserDialogService();
        var settingsState = settingsService.Load();
        Services.RuntimeDiagnostics.ConfigureCommandLogging(
            settingsState.DevelopmentSettings.LogAllCommands,
            settingsState.DevelopmentSettings.LogShortCommandsOnly);
        _logFollowManager = new Services.LogFollowManager();
        _runtimeLogWindowService = new Services.RuntimeLogTerminalService();

        _mainViewModel = new ViewModels.MainViewModel(
            kubernetes,
            logViewer,
            _notificationService,
            clipboardService,
            statusMessageParser,
            settingsService,
            _logFollowManager,
            _runtimeLogWindowService,
            skinService,
            userDialogService,
            settingsState);

        if (!string.IsNullOrWhiteSpace(_mainViewModel.SelectedSkin))
            skinService.ApplySkin(_mainViewModel.SelectedSkin);

        var mainWindow = new MainWindow { DataContext = _mainViewModel };
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainViewModel?.SaveSettings();
        _logFollowManager?.Dispose();
        _runtimeLogWindowService?.Dispose();
        _notificationService?.Dispose();
        base.OnExit(e);
    }
}

