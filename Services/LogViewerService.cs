using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using K8sDeviceFlowUI.ViewModels;
using K8sDeviceFlowUI.Views;

namespace K8sDeviceFlowUI.Services;

public class LogViewerService : ILogViewerService
{
    private readonly LogCopyService _logCopyService;

    public LogViewerService(IClipboardService clipboardService, INotificationService notificationService)
    {
        _logCopyService = new LogCopyService(clipboardService, notificationService);
    }

    public Task ShowLogsAsync(string podName, string logContent)
    {
        var vm = new LogsViewModel(podName, logContent, this, _logCopyService);
        var window = new LogsWindow { DataContext = vm };
        window.ShowDialog();
        return Task.CompletedTask;
    }

    public void OpenInExternalViewer(string logContent)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.log");
        File.WriteAllText(tempFile, logContent, Encoding.UTF8);

        Process.Start(new ProcessStartInfo
        {
            FileName = tempFile,
            UseShellExecute = true
        });
    }

    public Task ShowMcFileBrowserAsync(string podName, string namespaceName, string kubeConfigPath)
    {
        var vm = new FileBrowserViewModel(podName, namespaceName, kubeConfigPath, "/");
        var window = new FileBrowserWindow { DataContext = vm };
        window.ShowDialog();
        return Task.CompletedTask;
    }

    public Task ShowMcLikeViewerAsync(string podName, string logContent) => Task.CompletedTask;
}
