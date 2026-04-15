namespace K8sDeviceFlowUI.Models;

public sealed class DevelopmentSettings
{
    // Defaults shown when no settings are configured yet.
    public string DefaultNamespace { get; set; } = "pep-eiap-europe-isalespt-dev";
    public string DefaultKubeConfigPath { get; set; } = @"c:\k8s\isalespl-dev1.kcfg";
    public string DefaultSkin { get; set; } = "Skins/WinampClassic.xaml";
    public bool LogAllCommands { get; set; }
    public bool LogShortCommandsOnly { get; set; } = true;
}