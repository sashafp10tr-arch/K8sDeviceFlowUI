using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using K8sDeviceFlowUI.Services;
using K8sDeviceFlowUI.ViewModels;
using K8sDeviceFlowUI.Avalonia.Services;
using K8sDeviceFlowUI.Avalonia.Views;

namespace K8sDeviceFlowUI.Avalonia;

public partial class App : Application
{
    private MainViewModel? _mainViewModel;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            RuntimeDiagnostics.StartNewSession();

            var kubernetes = new KubernetesService();
            var settingsService = new AppSettingsService();
            var settingsState = settingsService.Load();
            RuntimeDiagnostics.ConfigureCommandLogging(
                settingsState.DevelopmentSettings.LogAllCommands,
                settingsState.DevelopmentSettings.LogShortCommandsOnly);

            var skinService = new AvaloniaSkinService();
            var clipboardService = new AvaloniaClipboardService(() => desktop.MainWindow);
            var dialogService = new AvaloniaUserDialogService(() => desktop.MainWindow);
            var notificationService = new AvaloniaNotificationService(dialogService);
            var runtimeLogWindowService = new AvaloniaRuntimeLogWindowService(notificationService);
            var logViewerService = new AvaloniaLogViewerService(() => desktop.MainWindow, notificationService, clipboardService);
            var logFollowService = new AvaloniaLogFollowService(notificationService);

            _mainViewModel = new MainViewModel(
                kubernetes,
                logViewerService,
                notificationService,
                clipboardService,
                new StatusMessageParser(),
                settingsService,
                logFollowService,
                runtimeLogWindowService,
                skinService,
                dialogService,
                settingsState);

            if (!string.IsNullOrWhiteSpace(_mainViewModel.SelectedSkin))
                skinService.ApplySkin(_mainViewModel.SelectedSkin);

            desktop.MainWindow = new MainWindow
            {
                DataContext = _mainViewModel
            };

            desktop.Exit += (_, __) => _mainViewModel?.SaveSettings();
        }

        base.OnFrameworkInitializationCompleted();
    }
}