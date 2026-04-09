namespace K8sDeviceFlowUI.Models;

public sealed class DevelopmentSettings
{
    public string DefaultNamespace { get; set; } = string.Empty;
    public string DefaultKubeConfigPath { get; set; } = string.Empty;
    public string DefaultSkin { get; set; } = string.Empty;
}