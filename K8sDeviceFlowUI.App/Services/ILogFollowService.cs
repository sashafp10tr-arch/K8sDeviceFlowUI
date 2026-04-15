namespace K8sDeviceFlowUI.Services;

public interface ILogFollowService
{
    void Start(string namespaceName, string podName, string kubeConfigPath);
    void Stop(string namespaceName, string podName, string kubeConfigPath);
    void ShowWindow(string namespaceName, string podName, string kubeConfigPath);
}