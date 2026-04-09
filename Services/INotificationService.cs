namespace K8sDeviceFlowUI.Services;

public interface INotificationService
{
    void ShowNotification(string title, string message, bool isError = false);
}