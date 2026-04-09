namespace K8sDeviceFlowUI.Models;

public sealed class SettingHistoryEntry
{
    public string Value { get; set; } = string.Empty;
    public DateTime LastUsedUtc { get; set; }
    public bool IsDevelopmentDefault { get; set; }
}