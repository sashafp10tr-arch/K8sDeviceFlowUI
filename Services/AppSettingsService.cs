using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.Services;

public sealed class AppSettingsService : IAppSettingsService
{
    private const string GeneralSettingsFileName = "general.settings.json";
    private const string DevelopmentSettingsFileName = "development.settings.json";
    private const string GeneralSettingsTemplateFileName = "general.settings.example.json";
    private const string DevelopmentSettingsTemplateFileName = "development.settings.example.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _settingsDirectory;

    public AppSettingsService(string? settingsDirectory = null)
    {
        _settingsDirectory = ResolveSettingsDirectory(settingsDirectory);
    }

    public AppSettingsState Load()
    {
        EnsureSettingsDirectory();

        EnsureSettingsFileExists(GeneralSettingsPath, GeneralSettingsTemplatePath, new GeneralSettings());
        EnsureSettingsFileExists(DevelopmentSettingsPath, DevelopmentSettingsTemplatePath, new DevelopmentSettings());

        var generalSettings = ReadSettings<GeneralSettings>(GeneralSettingsPath) ?? new GeneralSettings();
        var developmentSettings = ReadSettings<DevelopmentSettings>(DevelopmentSettingsPath) ?? new DevelopmentSettings();

        generalSettings.NamespaceHistory = NormalizeHistory(generalSettings.NamespaceHistory);
        generalSettings.KubeConfigHistory = NormalizeHistory(generalSettings.KubeConfigHistory);
        generalSettings.PodFilterHistory = NormalizeHistory(generalSettings.PodFilterHistory);

        var selectedNamespace = ResolveSelectedValue(generalSettings.NamespaceHistory, developmentSettings.DefaultNamespace);
        var selectedKubeConfig = ResolveSelectedValue(generalSettings.KubeConfigHistory, developmentSettings.DefaultKubeConfigPath);
        // Prefer configured default (DevelopmentSettings), then last selected, then current skin.
        // Note: skin values are stored as relative XAML paths like "Skins/WinampClassic.xaml".
        var selectedSkin = FirstNonEmpty(developmentSettings.DefaultSkin, generalSettings.SelectedSkin, SkinManager.CurrentSkinPath, SkinManager.WinampClassic);

        return new AppSettingsState
        {
            GeneralSettings = generalSettings,
            DevelopmentSettings = developmentSettings,
            SelectedNamespace = selectedNamespace,
            KubeConfigPath = selectedKubeConfig,
            SelectedSkin = selectedSkin,
            NamespaceHistory = generalSettings.NamespaceHistory.Select(entry => entry.Value).ToList(),
            KubeConfigHistory = generalSettings.KubeConfigHistory.Select(entry => entry.Value).ToList(),
            PodFilter = generalSettings.PodFilter,
            PodFilterHistory = generalSettings.PodFilterHistory.Select(entry => entry.Value).ToList()
        };
    }

    public void Save(AppSettingsState state)
    {
        EnsureSettingsDirectory();

        var defaultNamespace = NormalizeValue(state.SelectedNamespace) ?? NormalizeValue(state.DevelopmentSettings.DefaultNamespace);
        var defaultKubeConfig = NormalizeValue(state.KubeConfigPath) ?? NormalizeValue(state.DevelopmentSettings.DefaultKubeConfigPath);
        var defaultSkin = FirstNonEmpty(state.SelectedSkin, state.DevelopmentSettings.DefaultSkin, state.GeneralSettings.SelectedSkin, SkinManager.WinampClassic);

        state.GeneralSettings.SelectedSkin = defaultSkin;
        state.GeneralSettings.NamespaceHistory = MergeHistory(state.GeneralSettings.NamespaceHistory, state.NamespaceHistory, defaultNamespace);
        state.GeneralSettings.KubeConfigHistory = MergeHistory(state.GeneralSettings.KubeConfigHistory, state.KubeConfigHistory, defaultKubeConfig);
        state.GeneralSettings.PodFilter = NormalizeValue(state.PodFilter) ?? string.Empty;
        state.GeneralSettings.PodFilterHistory = MergeHistory(state.GeneralSettings.PodFilterHistory, state.PodFilterHistory, developmentDefault: null)
            .Take(5)
            .ToList();

        state.DevelopmentSettings.DefaultNamespace = defaultNamespace ?? string.Empty;
        state.DevelopmentSettings.DefaultKubeConfigPath = defaultKubeConfig ?? string.Empty;
        state.DevelopmentSettings.DefaultSkin = defaultSkin;

        WriteSettings(GeneralSettingsPath, state.GeneralSettings);
        WriteSettings(DevelopmentSettingsPath, state.DevelopmentSettings);
    }

    private string GeneralSettingsPath => Path.Combine(_settingsDirectory, GeneralSettingsFileName);
    private string DevelopmentSettingsPath => Path.Combine(_settingsDirectory, DevelopmentSettingsFileName);
    private string GeneralSettingsTemplatePath => Path.Combine(_settingsDirectory, GeneralSettingsTemplateFileName);
    private string DevelopmentSettingsTemplatePath => Path.Combine(_settingsDirectory, DevelopmentSettingsTemplateFileName);

    private static List<SettingHistoryEntry> MergeHistory(
        IEnumerable<SettingHistoryEntry> existingEntries,
        IEnumerable<string> currentValues,
        string? developmentDefault)
    {
        var now = DateTime.UtcNow;
        var map = new Dictionary<string, SettingHistoryEntry>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in existingEntries)
        {
            var value = NormalizeValue(entry.Value);
            if (value == null)
                continue;

            map[value] = new SettingHistoryEntry
            {
                Value = value,
                LastUsedUtc = entry.LastUsedUtc,
                IsDevelopmentDefault = false
            };
        }

        foreach (var value in currentValues.Select(NormalizeValue).Where(value => value != null).Cast<string>())
        {
            if (!map.TryGetValue(value, out var entry))
            {
                entry = new SettingHistoryEntry { Value = value };
                map[value] = entry;
            }

            if (string.Equals(value, developmentDefault, StringComparison.OrdinalIgnoreCase))
                entry.LastUsedUtc = now;
        }

        if (!string.IsNullOrWhiteSpace(developmentDefault))
        {
            if (!map.TryGetValue(developmentDefault, out var defaultEntry))
            {
                defaultEntry = new SettingHistoryEntry { Value = developmentDefault };
                map[developmentDefault] = defaultEntry;
            }

            defaultEntry.IsDevelopmentDefault = true;
            defaultEntry.LastUsedUtc = now;
        }

        return map.Values
            .OrderByDescending(entry => entry.IsDevelopmentDefault)
            .ThenByDescending(entry => entry.LastUsedUtc)
            .ThenBy(entry => entry.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<SettingHistoryEntry> NormalizeHistory(IEnumerable<SettingHistoryEntry>? entries)
    {
        return MergeHistory(entries ?? [], [], entries?.FirstOrDefault(entry => entry.IsDevelopmentDefault)?.Value);
    }

    private static string ResolveSelectedValue(IEnumerable<SettingHistoryEntry> history, string? configuredDefault)
    {
        var normalizedDefault = NormalizeValue(configuredDefault);
        if (!string.IsNullOrWhiteSpace(normalizedDefault))
            return normalizedDefault;

        return history.FirstOrDefault(entry => entry.IsDevelopmentDefault)?.Value
            ?? history.OrderByDescending(entry => entry.LastUsedUtc).Select(entry => entry.Value).FirstOrDefault()
            ?? string.Empty;
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        return values.Select(NormalizeValue).FirstOrDefault(value => value != null) ?? string.Empty;
    }

    private static string? NormalizeValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static T? ReadSettings<T>(string path)
    {
        if (!File.Exists(path))
            return default;

        var content = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(content))
            return default;

        return JsonSerializer.Deserialize<T>(content, JsonOptions);
    }

    private static void WriteSettings<T>(string path, T settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(path, json);
    }

    private static string ResolveSettingsDirectory(string? settingsDirectory)
    {
        if (!string.IsNullOrWhiteSpace(settingsDirectory))
            return settingsDirectory;

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "K8sDeviceFlowUI.sln")) || File.Exists(Path.Combine(directory.FullName, "K8sDeviceFlowUI.csproj")))
                return Path.Combine(directory.FullName, "Settings");

            directory = directory.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "Settings");
    }

    private void EnsureSettingsDirectory()
    {
        Directory.CreateDirectory(_settingsDirectory);
    }

    private static void EnsureSettingsFileExists<T>(string path, string templatePath, T fallbackContent)
    {
        if (File.Exists(path))
            return;

        if (File.Exists(templatePath))
        {
            File.Copy(templatePath, path);
            return;
        }

        WriteSettings(path, fallbackContent);
    }
}