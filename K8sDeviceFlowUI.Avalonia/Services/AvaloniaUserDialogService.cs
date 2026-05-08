using Avalonia.Controls;
using Avalonia.Threading;
using K8sDeviceFlowUI.Avalonia.Views;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaUserDialogService : IUserDialogService
{
    private readonly Func<Window?> _ownerProvider;

    public AvaloniaUserDialogService(Func<Window?> ownerProvider)
    {
        _ownerProvider = ownerProvider;
    }

    public void ShowError(string title, string message)
    {
        Show(title, message);
    }

    public void ShowInfo(string title, string message)
    {
        Show(title, message);
    }

    public Task<bool> ShowConfirmationAsync(string title, string message)
    {
        var tcs = new TaskCompletionSource<bool>();
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                var window = new ConfirmWindow(title, message);
                var owner = _ownerProvider();
                bool result = false;
                if (owner != null)
                    result = await window.ShowDialog<bool>(owner);
                tcs.SetResult(result);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        return tcs.Task;
    }

    private void Show(string title, string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var window = new MessageWindow(title, message);
            var owner = _ownerProvider();
            if (owner != null)
                window.Show(owner);
            else
                window.Show();
        });
    }
}