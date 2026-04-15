using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaNotificationService : INotificationService
{
    private readonly IUserDialogService _dialogService;

    public AvaloniaNotificationService(IUserDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    public void ShowNotification(string title, string message, bool isError = false)
    {
        if (isError)
            RuntimeDiagnostics.LogError($"Notification: {title}: {message}");

        if (isError)
            _dialogService.ShowError(title, message);
        else
            _dialogService.ShowInfo(title, message);
    }
}