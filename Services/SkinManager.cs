using System;
using System.Linq;
using System.Windows;

namespace K8sDeviceFlowUI.Services;

public static class SkinManager
{
    // Keep one dictionary slot for the active skin.
    private const string SkinMarker = "K8sDeviceFlowUI.ActiveSkin";

    public static readonly string WinampClassic = "Skins/WinampClassic.xaml";
    public static readonly string WinampModern = "Skins/WinampModern.xaml";

    public static string CurrentSkinPath
    {
        get
        {
            var app = System.Windows.Application.Current;
            if (app?.Resources == null)
                return WinampClassic;

            return (string?)app.Resources[SkinMarker] ?? WinampClassic;
        }
    }

    public static void ApplySkin(string skinRelativePath)
    {
        if (string.IsNullOrWhiteSpace(skinRelativePath))
            throw new ArgumentException("Skin path is required.", nameof(skinRelativePath));

        var app = System.Windows.Application.Current ?? throw new InvalidOperationException("Application.Current is null.");
        var resources = app.Resources;

        // Remove any previously-applied skin dictionaries.
        var existing = resources.MergedDictionaries
            .Where(d => d.Source != null && d.Source.OriginalString.Contains("/Skins/", StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var d in existing)
            resources.MergedDictionaries.Remove(d);

        var uri = new Uri($"/K8sDeviceFlowUI;component/{skinRelativePath}", UriKind.Relative);
        resources.MergedDictionaries.Add(new ResourceDictionary { Source = uri });

        resources[SkinMarker] = skinRelativePath;
    }
}

