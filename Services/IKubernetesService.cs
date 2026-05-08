using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.Services;

public interface IKubernetesService
{
    Task<IEnumerable<PodInfo>> GetPodsAsync(
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default);

    Task<string> GetPodLogsAsync(
        string podName,
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default);

    Task<string> ExecutePodCommandAsync(
        string podName,
        string namespaceName,
        string kubeConfigPath,
        string command,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default);

    Task RolloutRestartDeploymentAsync(
        string deploymentName,
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default);

    Task DeletePodAsync(
        string podName,
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default);
}

