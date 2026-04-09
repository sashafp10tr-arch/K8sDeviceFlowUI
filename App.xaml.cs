using System.Windows;

namespace K8sDeviceFlowUI;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private Services.NotificationService? _notificationService;
    private ViewModels.MainViewModel? _mainViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Simple service locator – for real DI use something like Microsoft.Extensions.DependencyInjection
        var kubernetes = new Services.KubernetesService();
        var logViewer = new Services.LogViewerService();
        _notificationService = new Services.NotificationService();
        var clipboardService = new Services.ClipboardService();
        var statusMessageParser = new Services.StatusMessageParser();
        var settingsService = new Services.AppSettingsService();
        var settingsState = settingsService.Load();

        _mainViewModel = new ViewModels.MainViewModel(
            kubernetes,
            logViewer,
            _notificationService,
            clipboardService,
            statusMessageParser,
            settingsService,
            settingsState);

        if (!string.IsNullOrWhiteSpace(_mainViewModel.SelectedSkin))
            Services.SkinManager.ApplySkin(_mainViewModel.SelectedSkin);

        var mainWindow = new MainWindow { DataContext = _mainViewModel };
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainViewModel?.SaveSettings();
        _notificationService?.Dispose();
        base.OnExit(e);
    }
}

