using System.Diagnostics;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaRuntimeLogWindowService : IRuntimeLogWindowService
{
    private readonly INotificationService _notificationService;

    public AvaloniaRuntimeLogWindowService(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public void ShowWindow()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = RuntimeDiagnostics.ErrorLogFilePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _notificationService.ShowNotification("Runtime log", ex.Message, isError: true);
        }
    }
}