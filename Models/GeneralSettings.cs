using System.Collections.Generic;

namespace K8sDeviceFlowUI.Models;

public sealed class GeneralSettings
{
    public string SelectedSkin { get; set; } = string.Empty;
    public List<SettingHistoryEntry> NamespaceHistory { get; set; } = new();
    public List<SettingHistoryEntry> KubeConfigHistory { get; set; } = new();
    public string PodFilter { get; set; } = string.Empty;
    public List<SettingHistoryEntry> PodFilterHistory { get; set; } = new();
}