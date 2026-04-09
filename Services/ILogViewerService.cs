using System.Threading.Tasks;

namespace K8sDeviceFlowUI.Services;

public interface ILogViewerService
{
    Task ShowLogsAsync(string podName, string logContent);
    void OpenInExternalViewer(string logContent);
    Task ShowMcLikeViewerAsync(string podName, string logContent);
    Task ShowMcFileBrowserAsync(string podName, string namespaceName, string kubeConfigPath);
}

