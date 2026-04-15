using System;
using System.IO;
using System.Linq;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public sealed class AppSettingsServiceTests : IDisposable
{
    private readonly string _settingsDirectory;

    public AppSettingsServiceTests()
    {
        _settingsDirectory = Path.Combine(Path.GetTempPath(), "K8sDeviceFlowUI.Tests", Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void Load_CreatesGeneralAndDevelopmentSettingsFiles_WhenMissing()
    {
        var service = new AppSettingsService(_settingsDirectory);

        var state = service.Load();

        Assert.True(File.Exists(Path.Combine(_settingsDirectory, "general.settings.json")));
        Assert.True(File.Exists(Path.Combine(_settingsDirectory, "development.settings.json")));
        Assert.Equal("pep-eiap-europe-isalespt-dev", state.SelectedNamespace);
        Assert.Equal(@"c:\k8s\isalespl-dev1.kcfg", state.KubeConfigPath);
        Assert.Equal("Skins/WinampClassic.xaml", state.SelectedSkin);
        Assert.False(state.DevelopmentSettings.LogAllCommands);
        Assert.True(state.DevelopmentSettings.LogShortCommandsOnly);
    }

    [Fact]
    public void Load_CopiesLocalSettingsFromExampleTemplates_WhenTemplatesExist()
    {
        Directory.CreateDirectory(_settingsDirectory);
        File.WriteAllText(Path.Combine(_settingsDirectory, "general.settings.example.json"),
            """
            {
              "selectedSkin": "Skins/WinampModern.xaml",
              "namespaceHistory": [],
              "kubeConfigHistory": []
            }
            """);
        File.WriteAllText(Path.Combine(_settingsDirectory, "development.settings.example.json"),
            """
            {
              "defaultNamespace": "repo-template-ns",
              "defaultKubeConfigPath": "",
              "defaultSkin": "Skins/WinampModern.xaml",
              "logAllCommands": true,
              "logShortCommandsOnly": false
            }
            """);

        var service = new AppSettingsService(_settingsDirectory);

        var state = service.Load();

        Assert.True(File.Exists(Path.Combine(_settingsDirectory, "general.settings.json")));
        Assert.True(File.Exists(Path.Combine(_settingsDirectory, "development.settings.json")));
        Assert.Equal("repo-template-ns", state.SelectedNamespace);
        Assert.Equal("Skins/WinampModern.xaml", state.SelectedSkin);
        Assert.True(state.DevelopmentSettings.LogAllCommands);
        Assert.False(state.DevelopmentSettings.LogShortCommandsOnly);
    }

    [Fact]
    public void Save_UpdatesDevelopmentDefaults_AndMarksMatchingHistoryEntries()
    {
        var service = new AppSettingsService(_settingsDirectory);
        var initial = service.Load();

        service.Save(new AppSettingsState
        {
            GeneralSettings = initial.GeneralSettings,
            DevelopmentSettings = initial.DevelopmentSettings,
            SelectedNamespace = "team-dev",
            KubeConfigPath = @"c:\k8s\team-dev.kcfg",
            SelectedSkin = "Skins/WinampModern.xaml",
            NamespaceHistory = new[] { "team-dev", "team-prod" },
            KubeConfigHistory = new[] { @"c:\k8s\team-dev.kcfg", @"c:\k8s\team-prod.kcfg" }
        });

        var reloaded = service.Load();

        Assert.Equal("team-dev", reloaded.SelectedNamespace);
        Assert.Equal(@"c:\k8s\team-dev.kcfg", reloaded.KubeConfigPath);
        Assert.Equal("Skins/WinampModern.xaml", reloaded.SelectedSkin);
        Assert.Equal("team-dev", Assert.Single(reloaded.GeneralSettings.NamespaceHistory, entry => entry.IsDevelopmentDefault).Value);
        Assert.Equal(@"c:\k8s\team-dev.kcfg", Assert.Single(reloaded.GeneralSettings.KubeConfigHistory, entry => entry.IsDevelopmentDefault).Value);

        Assert.False(reloaded.DevelopmentSettings.LogAllCommands);
        Assert.True(reloaded.DevelopmentSettings.LogShortCommandsOnly);
    }

      [Fact]
      public void Save_PersistsCommandLoggingOptions()
      {
        var service = new AppSettingsService(_settingsDirectory);
        var initial = service.Load();

        initial.DevelopmentSettings.LogAllCommands = true;
        initial.DevelopmentSettings.LogShortCommandsOnly = false;

        service.Save(new AppSettingsState
        {
          GeneralSettings = initial.GeneralSettings,
          DevelopmentSettings = initial.DevelopmentSettings,
          SelectedNamespace = initial.SelectedNamespace,
          KubeConfigPath = initial.KubeConfigPath,
          SelectedSkin = initial.SelectedSkin,
          NamespaceHistory = initial.NamespaceHistory,
          KubeConfigHistory = initial.KubeConfigHistory,
          PodFilter = initial.PodFilter,
          PodFilterHistory = initial.PodFilterHistory
        });

        var reloaded = service.Load();

        Assert.True(reloaded.DevelopmentSettings.LogAllCommands);
        Assert.False(reloaded.DevelopmentSettings.LogShortCommandsOnly);
      }

    [Fact]
    public void Load_UsesDevelopmentDefaults_BeforeHistoryFallback()
    {
        Directory.CreateDirectory(_settingsDirectory);
        File.WriteAllText(Path.Combine(_settingsDirectory, "general.settings.json"),
            """
            {
              "selectedSkin": "Skins/WinampClassic.xaml",
              "namespaceHistory": [
                { "value": "older", "lastUsedUtc": "2026-04-01T00:00:00Z", "isDevelopmentDefault": false }
              ],
              "kubeConfigHistory": [
                { "value": "c:/k8s/older.kcfg", "lastUsedUtc": "2026-04-01T00:00:00Z", "isDevelopmentDefault": false }
              ]
            }
            """);
        File.WriteAllText(Path.Combine(_settingsDirectory, "development.settings.json"),
            """
            {
              "defaultNamespace": "develop-ns",
              "defaultKubeConfigPath": "d:/configs/develop.kcfg",
              "defaultSkin": "Skins/WinampModern.xaml",
              "logAllCommands": false,
              "logShortCommandsOnly": true
            }
            """);

        var service = new AppSettingsService(_settingsDirectory);

        var state = service.Load();

        Assert.Equal("develop-ns", state.SelectedNamespace);
        Assert.Equal("d:/configs/develop.kcfg", state.KubeConfigPath);
        Assert.Equal("Skins/WinampModern.xaml", state.SelectedSkin);
        Assert.False(state.DevelopmentSettings.LogAllCommands);
        Assert.True(state.DevelopmentSettings.LogShortCommandsOnly);
    }

    public void Dispose()
    {
        if (Directory.Exists(_settingsDirectory))
            Directory.Delete(_settingsDirectory, recursive: true);
    }
}