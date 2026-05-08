using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;
using K8sDeviceFlowUI.ViewModels;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public class MainViewModelTests
{
    [Fact]
    public void Constructor_InitializesStatusParts_FromParser()
    {
        var parser = new FakeStatusMessageParser(new[]
        {
            new StatusMessagePart("Ready. "),
            new StatusMessagePart("CODE-1234", "CODE-1234")
        });

        var viewModel = CreateViewModel(parser: parser);

        Assert.Equal("Ready. Click 'Login & Load'.", parser.Messages.Single());
        Assert.Equal(2, viewModel.StatusMessageParts.Count);
        Assert.Equal("CODE-1234", viewModel.StatusMessageParts[1].CopyValue);
    }

    [Fact]
    public void Constructor_LoadsNamespaceAndKubeConfigHistory_FromSettingsState()
    {
        var viewModel = CreateViewModel(settingsState: new AppSettingsState
        {
            SelectedNamespace = "team-dev",
            KubeConfigPath = @"c:\k8s\team-dev.kcfg",
            NamespaceHistory = new[] { "team-dev", "team-prod" },
            KubeConfigHistory = new[] { @"c:\k8s\team-dev.kcfg", @"c:\k8s\team-prod.kcfg" }
        });

        Assert.Equal("team-dev", viewModel.SelectedNamespace);
        Assert.Equal(@"c:\k8s\team-dev.kcfg", viewModel.KubeConfigPath);
        Assert.Equal(new[] { "team-dev", "team-prod" }, viewModel.NamespaceHistory);
        Assert.Equal(new[] { @"c:\k8s\team-dev.kcfg", @"c:\k8s\team-prod.kcfg" }, viewModel.KubeConfigHistory);
    }

    [Fact]
    public void SettingStatusMessage_ReplacesStatusParts_FromParser()
    {
        var parser = new RecordingStatusMessageParser();
        var viewModel = CreateViewModel(parser: parser);

        viewModel.StatusMessage = "Open https://login and use code TEST-1234";

        Assert.Equal("Open https://login and use code TEST-1234", parser.Messages.Last());
        Assert.Collection(viewModel.StatusMessageParts,
            part => Assert.Equal("Open ", part.Text),
            part => Assert.Equal("https://login", part.CopyValue),
            part => Assert.Equal(" and use code ", part.Text),
            part => Assert.Equal("TEST-1234", part.CopyValue));
    }

    [Fact]
    public void CopyStatusPartCommand_CopiesText_AndShowsSuccessNotification()
    {
        var clipboard = new FakeClipboardService();
        var notifications = new FakeNotificationService();
        var viewModel = CreateViewModel(clipboard: clipboard, notificationService: notifications);
        var part = new StatusMessagePart("ABCD-EFGH", "ABCD-EFGH");

        viewModel.CopyStatusPartCommand.Execute(part);

        Assert.Equal("ABCD-EFGH", clipboard.LastText);
        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal("Copied", notification.Title);
        Assert.Equal("Copied to clipboard: ABCD-EFGH", notification.Message);
        Assert.False(notification.IsError);
    }

    [Fact]
    public void CopyStatusPartCommand_ShowsFailureNotification_WhenClipboardThrows()
    {
        var clipboard = new FakeClipboardService { ExceptionToThrow = new InvalidOperationException("Clipboard busy") };
        var notifications = new FakeNotificationService();
        var viewModel = CreateViewModel(clipboard: clipboard, notificationService: notifications);

        viewModel.CopyStatusPartCommand.Execute(new StatusMessagePart("ABCD-EFGH", "ABCD-EFGH"));

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal("Copy failed", notification.Title);
        Assert.Equal("Clipboard busy", notification.Message);
        Assert.True(notification.IsError);
    }

    [Fact]
    public void CopyStatusPartCommand_IgnoresNonCopyableParts()
    {
        var clipboard = new FakeClipboardService();
        var notifications = new FakeNotificationService();
        var viewModel = CreateViewModel(clipboard: clipboard, notificationService: notifications);

        viewModel.CopyStatusPartCommand.Execute(new StatusMessagePart("plain text"));

        Assert.Null(clipboard.LastText);
        Assert.Empty(notifications.Notifications);
    }

    [Fact]
    public void SaveSettings_PersistsCurrentSelections_ThroughSettingsService()
    {
        var settingsService = new FakeAppSettingsService();
        var viewModel = CreateViewModel(settingsService: settingsService, settingsState: new AppSettingsState
        {
            GeneralSettings = new GeneralSettings(),
            DevelopmentSettings = new DevelopmentSettings(),
            SelectedNamespace = "team-dev",
            KubeConfigPath = @"c:\k8s\team-dev.kcfg",
            SelectedSkin = "Skins/WinampClassic.xaml",
            NamespaceHistory = new[] { "team-dev" },
            KubeConfigHistory = new[] { @"c:\k8s\team-dev.kcfg" }
        });

        viewModel.SelectedNamespace = "team-prod";
        viewModel.KubeConfigPath = @"d:\configs\team-prod.kcfg";
        viewModel.SaveSettings();

        Assert.NotNull(settingsService.SavedState);
        Assert.Equal("team-prod", settingsService.SavedState!.SelectedNamespace);
        Assert.Equal(@"d:\configs\team-prod.kcfg", settingsService.SavedState.KubeConfigPath);
    }

    [Theory]
    [InlineData("isales-services-xxx-5d988b76bd-pjfqc", "isales-services-xxx")]
    [InlineData("echoapp-azure-864c5ffcb8-xqsvs", "echoapp-azure")]
    public void GetDeploymentNameForPod_ReturnsDeploymentPrefix(string podName, string expected)
    {
        var deploymentName = MainViewModel.GetDeploymentNameForPod(podName);

        Assert.Equal(expected, deploymentName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-pod-name")]
    public void GetDeploymentNameForPod_ReturnsEmpty_WhenPatternDoesNotMatch(string podName)
    {
        var deploymentName = MainViewModel.GetDeploymentNameForPod(podName);

        Assert.Equal(string.Empty, deploymentName);
    }

    private static MainViewModel CreateViewModel(
        IStatusMessageParser? parser = null,
        IClipboardService? clipboard = null,
        INotificationService? notificationService = null,
        IAppSettingsService? settingsService = null,
        AppSettingsState? settingsState = null)
    {
        return new MainViewModel(
            new FakeKubernetesService(),
            new FakeLogViewerService(),
            notificationService ?? new FakeNotificationService(),
            clipboard ?? new FakeClipboardService(),
            parser ?? new RecordingStatusMessageParser(),
            settingsService ?? new FakeAppSettingsService(),
            new FakeLogFollowService(),
            new FakeRuntimeLogWindowService(),
            new FakeSkinService(),
            new FakeUserDialogService(),
            settingsState ?? new AppSettingsState());
    }

    private sealed class FakeKubernetesService : IKubernetesService
    {
        public Task<IEnumerable<PodInfo>> GetPodsAsync(string namespaceName, string kubeConfigPath, IProgress<string>? kubectlOutputProgress, CancellationToken ct = default)
            => Task.FromResult<IEnumerable<PodInfo>>(Array.Empty<PodInfo>());

        public Task<string> GetPodLogsAsync(string podName, string namespaceName, string kubeConfigPath, IProgress<string>? kubectlOutputProgress, CancellationToken ct = default)
            => Task.FromResult(string.Empty);

        public Task<string> ExecutePodCommandAsync(string podName, string namespaceName, string kubeConfigPath, string command, IProgress<string>? kubectlOutputProgress, CancellationToken ct = default)
            => Task.FromResult(string.Empty);

        public Task RolloutRestartDeploymentAsync(string deploymentName, string namespaceName, string kubeConfigPath, IProgress<string>? kubectlOutputProgress, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task DeletePodAsync(string podName, string namespaceName, string kubeConfigPath, IProgress<string>? kubectlOutputProgress, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class FakeLogViewerService : ILogViewerService
    {
        public Task ShowLogsAsync(string podName, string logContent) => Task.CompletedTask;

        public void OpenInExternalViewer(string logContent)
        {
        }

        public Task ShowMcLikeViewerAsync(string podName, string logContent) => Task.CompletedTask;

        public Task ShowMcFileBrowserAsync(string podName, string namespaceName, string kubeConfigPath) => Task.CompletedTask;
    }

    private sealed class FakeClipboardService : IClipboardService
    {
        public string? LastText { get; private set; }

        public Exception? ExceptionToThrow { get; set; }

        public void SetText(string text)
        {
            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            LastText = text;
        }
    }

    private sealed class FakeNotificationService : INotificationService
    {
        public List<(string Title, string Message, bool IsError)> Notifications { get; } = new();

        public void ShowNotification(string title, string message, bool isError = false)
        {
            Notifications.Add((title, message, isError));
        }
    }

    private sealed class FakeRuntimeLogWindowService : IRuntimeLogWindowService
    {
        public void ShowWindow()
        {
        }
    }

    private sealed class FakeLogFollowService : ILogFollowService
    {
        public void Start(string namespaceName, string podName, string kubeConfigPath)
        {
        }

        public void Stop(string namespaceName, string podName, string kubeConfigPath)
        {
        }

        public void ShowWindow(string namespaceName, string podName, string kubeConfigPath)
        {
        }
    }

    private sealed class FakeSkinService : ISkinService
    {
        public string CurrentSkinPath => SkinCatalog.DefaultSkin;

        public void ApplySkin(string skinPath)
        {
        }
    }

    private sealed class FakeUserDialogService : IUserDialogService
    {
        public bool ConfirmResult { get; set; } = true;

        public void ShowError(string title, string message)
        {
        }

        public void ShowInfo(string title, string message)
        {
        }

        public Task<bool> ShowConfirmationAsync(string title, string message)
            => Task.FromResult(ConfirmResult);
    }

    private sealed class FakeStatusMessageParser : IStatusMessageParser
    {
        private readonly IReadOnlyList<StatusMessagePart> _parts;

        public FakeStatusMessageParser(IReadOnlyList<StatusMessagePart> parts)
        {
            _parts = parts;
        }

        public List<string> Messages { get; } = new();

        public IReadOnlyList<StatusMessagePart> Parse(string message)
        {
            Messages.Add(message);
            return _parts;
        }
    }

    private sealed class RecordingStatusMessageParser : IStatusMessageParser
    {
        private readonly StatusMessageParser _inner = new();

        public List<string> Messages { get; } = new();

        public IReadOnlyList<StatusMessagePart> Parse(string message)
        {
            Messages.Add(message);
            return _inner.Parse(message);
        }
    }

    private sealed class FakeAppSettingsService : IAppSettingsService
    {
        public AppSettingsState LoadedState { get; set; } = new();

        public AppSettingsState? SavedState { get; private set; }

        public AppSettingsState Load() => LoadedState;

        public void Save(AppSettingsState state)
        {
            SavedState = state;
        }
    }
}