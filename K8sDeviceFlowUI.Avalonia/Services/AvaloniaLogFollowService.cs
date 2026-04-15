using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaLogFollowService : ILogFollowService
{
    private readonly INotificationService _notificationService;

    public AvaloniaLogFollowService(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public void Start(string namespaceName, string podName, string kubeConfigPath)
    {
    }

    public void Stop(string namespaceName, string podName, string kubeConfigPath)
    {
    }

    public void ShowWindow(string namespaceName, string podName, string kubeConfigPath)
    {
        _notificationService.ShowNotification("Follow logs", $"Live follow is not wired in the Avalonia shell yet for {podName}.");
    }
}