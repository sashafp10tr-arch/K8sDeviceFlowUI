using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.Services;

public class KubernetesService : IKubernetesService
{
    private const int DefaultLogTailLines = 10000;
    private const string KubectlExe = "kubectl";

    public KubernetesService()
    {
    }

    private static ProcessStartInfo CreateStartInfo(string arguments)
    {
        return new ProcessStartInfo
        {
            FileName = KubectlExe,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr)> RunKubectlAsync(
        string arguments,
        string shortDescription,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct)
    {
        RuntimeDiagnostics.LogCommand(shortDescription, $"kubectl {arguments}");

        using var process = new Process { StartInfo = CreateStartInfo(arguments) };

        if (!process.Start())
            throw new InvalidOperationException("Failed to start kubectl process.");

        // Kill the process if cancellation is requested.
        using var _ = ct.Register(() =>
        {
            try { process.Kill(entireProcessTree: true); } catch { /* ignored */ }
        });

        var stdOutLock = new object();
        var stdErrLock = new object();
        var stdOutBuilder = new StringBuilder();
        var stdErrBuilder = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            if (KubectlUserFacingMessageFilter.TryGetUserFacingMessage(e.Data, out var message))
                kubectlOutputProgress?.Report(message);
            lock (stdOutLock) stdOutBuilder.AppendLine(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            if (KubectlUserFacingMessageFilter.TryGetUserFacingMessage(e.Data, out var message))
                kubectlOutputProgress?.Report(message);
            lock (stdErrLock) stdErrBuilder.AppendLine(e.Data);
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(ct).ConfigureAwait(false);

        string stdOut;
        string stdErr;
        lock (stdOutLock) stdOut = stdOutBuilder.ToString();
        lock (stdErrLock) stdErr = stdErrBuilder.ToString();

        RuntimeDiagnostics.LogCommand($"{shortDescription} finished with exit code {process.ExitCode}", $"kubectl exit code: {process.ExitCode}");

        return (process.ExitCode, stdOut, stdErr);
    }

    private static string ExtractFirstJsonObject(string text)
    {
        // When auth kicks off, some kubectl versions/plugins may write prompts to stderr.
        // We parse stdout, but this helper makes parsing more resilient if extra whitespace/prefix exists.
        var firstBrace = text.IndexOf('{');
        if (firstBrace < 0) return text;

        var lastBrace = text.LastIndexOf('}');
        if (lastBrace <= firstBrace) return text.Substring(firstBrace);

        return text.Substring(firstBrace, lastBrace - firstBrace + 1);
    }

    public async Task<IEnumerable<PodInfo>> GetPodsAsync(
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(namespaceName))
            namespaceName = "default";

        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("kubeConfigPath is required.", nameof(kubeConfigPath));

        var args =
            $"-n \"{namespaceName}\" --kubeconfig \"{kubeConfigPath}\" get pods -o json";

        var (exitCode, stdOut, stdErr) = await RunKubectlAsync(args, $"kubectl get pods namespace='{namespaceName}'", kubectlOutputProgress, ct).ConfigureAwait(false);
        if (exitCode != 0)
            throw new InvalidOperationException($"kubectl get pods failed: {stdErr}".Trim());

        var json = ExtractFirstJsonObject(stdOut);
        var doc = JsonSerializer.Deserialize<PodListDto>(json);
        if (doc?.Items == null)
            return Enumerable.Empty<PodInfo>();

        return doc.Items.Select(MapPodInfo);
    }

    public async Task<string> GetPodLogsAsync(
        string podName,
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(podName))
            throw new ArgumentException("podName is required.", nameof(podName));
        if (string.IsNullOrWhiteSpace(namespaceName))
            namespaceName = "default";
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("kubeConfigPath is required.", nameof(kubeConfigPath));

        var args =
            $"-n \"{namespaceName}\" --kubeconfig \"{kubeConfigPath}\" logs \"{podName}\" --tail={DefaultLogTailLines}";

        var (exitCode, stdOut, stdErr) = await RunKubectlAsync(args, $"kubectl logs pod='{podName}' namespace='{namespaceName}'", kubectlOutputProgress, ct).ConfigureAwait(false);
        if (exitCode != 0)
            throw new InvalidOperationException($"kubectl logs failed: {stdErr}".Trim());

        return stdOut;
    }

    public async Task<string> ExecutePodCommandAsync(
        string podName,
        string namespaceName,
        string kubeConfigPath,
        string command,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(podName))
            throw new ArgumentException("podName is required.", nameof(podName));
        if (string.IsNullOrWhiteSpace(namespaceName))
            namespaceName = "default";
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("kubeConfigPath is required.", nameof(kubeConfigPath));
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("command is required.", nameof(command));

        var args =
            $"-n \"{namespaceName}\" --kubeconfig \"{kubeConfigPath}\" exec \"{podName}\" -- {command}";

        var (exitCode, stdOut, stdErr) = await RunKubectlAsync(args, $"kubectl exec pod='{podName}' namespace='{namespaceName}'", kubectlOutputProgress, ct).ConfigureAwait(false);
        if (exitCode != 0)
            throw new InvalidOperationException($"kubectl exec failed: {stdErr}".Trim());

        return stdOut;
    }

    public async Task RolloutRestartDeploymentAsync(
        string deploymentName,
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(deploymentName))
            throw new ArgumentException("deploymentName is required.", nameof(deploymentName));
        if (string.IsNullOrWhiteSpace(namespaceName))
            namespaceName = "default";
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("kubeConfigPath is required.", nameof(kubeConfigPath));

        var args =
            $"-n \"{namespaceName}\" --kubeconfig \"{kubeConfigPath}\" rollout restart deploy \"{deploymentName}\"";

        var (exitCode, _, stdErr) = await RunKubectlAsync(
            args,
            $"kubectl rollout restart deployment='{deploymentName}' namespace='{namespaceName}'",
            kubectlOutputProgress,
            ct).ConfigureAwait(false);

        if (exitCode != 0)
            throw new InvalidOperationException($"kubectl rollout restart failed: {stdErr}".Trim());
    }

    public async Task DeletePodAsync(
        string podName,
        string namespaceName,
        string kubeConfigPath,
        IProgress<string>? kubectlOutputProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(podName))
            throw new ArgumentException("podName is required.", nameof(podName));
        if (string.IsNullOrWhiteSpace(namespaceName))
            namespaceName = "default";
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("kubeConfigPath is required.", nameof(kubeConfigPath));

        var args = $"-n \"{namespaceName}\" --kubeconfig \"{kubeConfigPath}\" delete pod \"{podName}\"";

        var (exitCode, _, stdErr) = await RunKubectlAsync(
            args,
            $"kubectl delete pod='{podName}' namespace='{namespaceName}'",
            kubectlOutputProgress,
            ct).ConfigureAwait(false);

        if (exitCode != 0)
            throw new InvalidOperationException($"kubectl delete pod failed: {stdErr}".Trim());
    }

    internal static PodInfo MapPodInfo(PodDto pod)
    {
        var containerStatuses = pod.Status?.ContainerStatuses ?? new List<ContainerStatusDto>();
        var totalContainers = pod.Spec?.Containers?.Count ?? containerStatuses.Count;
        var readyContainers = containerStatuses.Count(status => status.Ready);
        var restartCount = containerStatuses.Sum(status => status.RestartCount);
        var lastRestartTime = containerStatuses
            .Select(status => status.LastState?.Terminated?.FinishedAt ?? status.State?.Terminated?.FinishedAt)
            .Where(time => time.HasValue)
            .Select(time => time!.Value)
            .OrderByDescending(time => time)
            .FirstOrDefault();

        var status = containerStatuses
            .Select(status => status.State?.Waiting?.Reason)
            .FirstOrDefault(reason => !string.IsNullOrWhiteSpace(reason))
            ?? containerStatuses
                .Select(status => status.State?.Terminated?.Reason)
                .FirstOrDefault(reason => !string.IsNullOrWhiteSpace(reason))
            ?? pod.Status?.Reason
            ?? pod.Status?.Phase
            ?? string.Empty;

        return new PodInfo
        {
            Name = pod.Metadata?.Name ?? string.Empty,
            Namespace = pod.Metadata?.Namespace ?? string.Empty,
            Status = status,
            Node = pod.Spec?.NodeName ?? string.Empty,
            StartTime = pod.Status?.StartTime,
            ReadyContainers = readyContainers,
            TotalContainers = totalContainers,
            RestartCount = restartCount,
            LastRestartTime = lastRestartTime == default ? null : lastRestartTime
        };
    }

    internal sealed class PodListDto
    {
        [JsonPropertyName("items")]
        public List<PodDto>? Items { get; set; }
    }

    internal sealed class PodDto
    {
        [JsonPropertyName("metadata")]
        public PodMetadataDto? Metadata { get; set; }

        [JsonPropertyName("spec")]
        public PodSpecDto? Spec { get; set; }

        [JsonPropertyName("status")]
        public PodStatusDto? Status { get; set; }
    }

    internal sealed class PodMetadataDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("namespace")]
        public string? Namespace { get; set; }
    }

    internal sealed class PodSpecDto
    {
        [JsonPropertyName("nodeName")]
        public string? NodeName { get; set; }

        [JsonPropertyName("containers")]
        public List<PodContainerDto>? Containers { get; set; }
    }

    internal sealed class PodStatusDto
    {
        [JsonPropertyName("phase")]
        public string? Phase { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [JsonPropertyName("startTime")]
        public DateTime? StartTime { get; set; }

        [JsonPropertyName("containerStatuses")]
        public List<ContainerStatusDto>? ContainerStatuses { get; set; }
    }

    internal sealed class PodContainerDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    internal sealed class ContainerStatusDto
    {
        [JsonPropertyName("ready")]
        public bool Ready { get; set; }

        [JsonPropertyName("restartCount")]
        public int RestartCount { get; set; }

        [JsonPropertyName("state")]
        public ContainerStateDto? State { get; set; }

        [JsonPropertyName("lastState")]
        public ContainerStateDto? LastState { get; set; }
    }

    internal sealed class ContainerStateDto
    {
        [JsonPropertyName("waiting")]
        public ContainerWaitingStateDto? Waiting { get; set; }

        [JsonPropertyName("terminated")]
        public ContainerTerminatedStateDto? Terminated { get; set; }
    }

    internal sealed class ContainerWaitingStateDto
    {
        [JsonPropertyName("reason")]
        public string? Reason { get; set; }
    }

    internal sealed class ContainerTerminatedStateDto
    {
        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [JsonPropertyName("finishedAt")]
        public DateTime? FinishedAt { get; set; }
    }
}

