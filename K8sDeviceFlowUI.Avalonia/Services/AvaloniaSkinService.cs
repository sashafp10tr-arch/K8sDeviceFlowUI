using Avalonia;
using Avalonia.Styling;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaSkinService : ISkinService
{
    public string CurrentSkinPath { get; private set; } = SkinCatalog.DefaultSkin;

    public void ApplySkin(string skinPath)
    {
        if (string.IsNullOrWhiteSpace(skinPath))
            return;

        CurrentSkinPath = skinPath;

        if (Application.Current == null)
            return;

        Application.Current.RequestedThemeVariant = skinPath.Contains("Matrix", StringComparison.OrdinalIgnoreCase)
            ? ThemeVariant.Dark
            : ThemeVariant.Light;
    }
}