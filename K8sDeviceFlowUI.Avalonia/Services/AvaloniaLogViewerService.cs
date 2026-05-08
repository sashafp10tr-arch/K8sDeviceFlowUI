using System.Diagnostics;
using System.IO;
using System.Text;
using Avalonia.Controls;
using Avalonia.Threading;
using K8sDeviceFlowUI.Services;
using K8sDeviceFlowUI.ViewModels;
using K8sDeviceFlowUI.Avalonia.Views;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaLogViewerService : ILogViewerService
{
    private readonly Func<Window?> _ownerProvider;
    private readonly INotificationService _notificationService;
    private readonly LogCopyService _logCopyService;

    public AvaloniaLogViewerService(Func<Window?> ownerProvider, INotificationService notificationService, IClipboardService clipboardService)
    {
        _ownerProvider = ownerProvider;
        _notificationService = notificationService;
        _logCopyService = new LogCopyService(clipboardService, notificationService);
    }

    public Task ShowLogsAsync(string podName, string logContent)
    {
        return ShowTextWindowAsync($"Logs - {podName}", logContent);
    }

    public void OpenInExternalViewer(string logContent)
    {
        try
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.log");
            File.WriteAllText(tempFile, logContent, Encoding.UTF8);
            Process.Start(new ProcessStartInfo
            {
                FileName = tempFile,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _notificationService.ShowNotification("External viewer", ex.Message, isError: true);
        }
    }

    public Task ShowMcLikeViewerAsync(string podName, string logContent)
    {
        return ShowLogsAsync(podName, logContent);
    }

    public Task ShowMcFileBrowserAsync(string podName, string namespaceName, string kubeConfigPath)
    {
        return Dispatcher.UIThread.InvokeAsync(() =>
        {
            var window = new FileBrowserWindow
            {
                Title = $"MC Viewer - {podName}",
                DataContext = new FileBrowserViewModel(podName, namespaceName, kubeConfigPath, "/")
            };

            var owner = _ownerProvider();
            if (owner != null)
                window.Show(owner);
            else
                window.Show();
        }).GetTask();
    }

    private Task ShowTextWindowAsync(string title, string content)
    {
        return Dispatcher.UIThread.InvokeAsync(() =>
        {
            var window = new TextViewerWindow(title, content, _logCopyService);
            var owner = _ownerProvider();
            if (owner != null)
                window.Show(owner);
            else
                window.Show();
        }).GetTask();
    }
}