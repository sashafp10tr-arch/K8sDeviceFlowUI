namespace K8sDeviceFlowUI.Services;

public interface IUserDialogService
{
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
    Task<bool> ShowConfirmationAsync(string title, string message);
}