using System.Collections.Generic;

namespace K8sDeviceFlowUI.Models;

public sealed class AppSettingsState
{
    public GeneralSettings GeneralSettings { get; init; } = new();
    public DevelopmentSettings DevelopmentSettings { get; init; } = new();
    public string SelectedNamespace { get; init; } = string.Empty;
    public string KubeConfigPath { get; init; } = string.Empty;
    public string SelectedSkin { get; init; } = string.Empty;
    public IReadOnlyList<string> NamespaceHistory { get; init; } = [];
    public IReadOnlyList<string> KubeConfigHistory { get; init; } = [];
    public string PodFilter { get; init; } = string.Empty;
    public IReadOnlyList<string> PodFilterHistory { get; init; } = [];
}