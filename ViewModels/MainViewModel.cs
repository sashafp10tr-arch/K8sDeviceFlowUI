using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Input;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.ViewModels;

public class MainViewModel : ObservableObject
{
    private static readonly Regex PodSuffixRegex = new(@"^(?<deployment>.+)-[a-z0-9]{9,10}-[a-z0-9]{5}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IKubernetesService _k8s;
    private readonly ILogViewerService _logViewer;
    private readonly INotificationService _notificationService;
    private readonly IClipboardService _clipboardService;
    private readonly IStatusMessageParser _statusMessageParser;
    private readonly IAppSettingsService _appSettingsService;
    private readonly ILogFollowService _logFollowService;
    private readonly IRuntimeLogWindowService _runtimeLogWindowService;
    private readonly ISkinService _skinService;
    private readonly IUserDialogService _userDialogService;
    private readonly GeneralSettings _generalSettings;
    private readonly DevelopmentSettings _developmentSettings;

    private ObservableCollection<PodInfo> _pods = new();
    public ObservableCollection<PodInfo> Pods
    {
        get => _pods;
        set => SetProperty(ref _pods, value);
    }

    private ObservableCollection<PodInfo> _filteredPods = new();
    public ObservableCollection<PodInfo> FilteredPods
    {
        get => _filteredPods;
        set => SetProperty(ref _filteredPods, value);
    }

    private string _podFilter = string.Empty;
    public string PodFilter
    {
        get => _podFilter;
        set
        {
            if (!SetProperty(ref _podFilter, value))
                return;
            ApplyFilter();
        }
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    private string _statusMessage = "Ready. Click 'Login & Load'.";
    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (!SetProperty(ref _statusMessage, value))
                return;

            UpdateStatusMessageParts(value);
        }
    }

    public ObservableCollection<StatusMessagePart> StatusMessageParts { get; } = new();
    public ObservableCollection<string> NamespaceHistory { get; } = new();
    public ObservableCollection<string> KubeConfigHistory { get; } = new();
    public ObservableCollection<string> PodFilterHistory { get; } = new();

    private string _selectedNamespace = string.Empty;
    public string SelectedNamespace
    {
        get => _selectedNamespace;
        set => SetProperty(ref _selectedNamespace, value);
    }

    private PodInfo? _selectedPod;
    public PodInfo? SelectedPod
    {
        get => _selectedPod;
        set => SetProperty(ref _selectedPod, value);
    }

    private string _kubeConfigPath = string.Empty;
    public string KubeConfigPath
    {
        get => _kubeConfigPath;
        set => SetProperty(ref _kubeConfigPath, value);
    }

    public ICommand LoginAndLoadCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ViewLogsCommand { get; }
    public ICommand ViewMcLikeViewerCommand { get; }
    public ICommand RestartPodCommand { get; }
    public ICommand DeletePodCommand { get; }
    public ICommand FollowLogsCommand { get; }
    public ICommand ShowRuntimeLogCommand { get; }
    public ICommand CopyStatusPartCommand { get; }
    public ICommand ApplySkinCommand { get; }
    public ICommand ClearPodFilterCommand { get; }
    public ICommand CommitPodFilterCommand { get; }

    private string _selectedSkin = SkinCatalog.DefaultSkin;
    public string SelectedSkin
    {
        get => _selectedSkin;
        set
        {
            if (!SetProperty(ref _selectedSkin, value))
                return;
            _skinService.ApplySkin(_selectedSkin);
        }
    }

    public MainViewModel(
        IKubernetesService k8s,
        ILogViewerService logViewer,
        INotificationService notificationService,
        IClipboardService clipboardService,
        IStatusMessageParser statusMessageParser,
        IAppSettingsService appSettingsService,
        ILogFollowService logFollowService,
        IRuntimeLogWindowService runtimeLogWindowService,
        ISkinService skinService,
        IUserDialogService userDialogService,
        AppSettingsState settingsState)
    {
        _k8s = k8s;
        _logViewer = logViewer;
        _notificationService = notificationService;
        _clipboardService = clipboardService;
        _statusMessageParser = statusMessageParser;
        _appSettingsService = appSettingsService;
        _logFollowService = logFollowService;
        _runtimeLogWindowService = runtimeLogWindowService;
        _skinService = skinService;
        _userDialogService = userDialogService;
        _generalSettings = settingsState.GeneralSettings;
        _developmentSettings = settingsState.DevelopmentSettings;
        _selectedNamespace = settingsState.SelectedNamespace;
        _kubeConfigPath = settingsState.KubeConfigPath;
        _selectedSkin = settingsState.SelectedSkin;
        _podFilter = settingsState.PodFilter;

        LoginAndLoadCommand = new AsyncRelayCommand(LoginAndLoad);
        RefreshCommand = new AsyncRelayCommand(LoadPods);
        ViewLogsCommand = new AsyncRelayCommand<PodInfo?>(ViewLogs);
        ViewMcLikeViewerCommand = new AsyncRelayCommand<PodInfo?>(ViewMcLikeViewer);
        RestartPodCommand = new AsyncRelayCommand<PodInfo?>(RestartPod);
        FollowLogsCommand = new RelayCommand<PodInfo?>(FollowLogs);
        DeletePodCommand = new AsyncRelayCommand<PodInfo?>(DeletePod);
        ShowRuntimeLogCommand = new RelayCommand(ShowRuntimeLog);
        CopyStatusPartCommand = new RelayCommand<StatusMessagePart?>(CopyStatusPart);
        ApplySkinCommand = new RelayCommand(() => _skinService.ApplySkin(SelectedSkin));
        ClearPodFilterCommand = new RelayCommand(ClearPodFilter);
        CommitPodFilterCommand = new RelayCommand(CommitPodFilter);

        ReplaceHistory(NamespaceHistory, settingsState.NamespaceHistory);
        ReplaceHistory(KubeConfigHistory, settingsState.KubeConfigHistory);
        ReplaceHistory(PodFilterHistory, settingsState.PodFilterHistory);
        UpdateStatusMessageParts(StatusMessage);

        Pods.CollectionChanged += PodsOnCollectionChanged;
    }

    public void SaveSettings()
    {
        _appSettingsService.Save(new AppSettingsState
        {
            GeneralSettings = _generalSettings,
            DevelopmentSettings = _developmentSettings,
            SelectedNamespace = SelectedNamespace,
            KubeConfigPath = KubeConfigPath,
            SelectedSkin = SelectedSkin,
            NamespaceHistory = NamespaceHistory.ToList(),
            KubeConfigHistory = KubeConfigHistory.ToList(),
            PodFilter = PodFilter,
            PodFilterHistory = PodFilterHistory.ToList()
        });
    }

    private async Task LoginAndLoad()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Loading pods (kubectl will prompt if needed)...";
            await LoadPods();
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Login/load failed: {ex.Message}");
            StatusMessage = $"Error: {ex.Message}";
            _userDialogService.ShowError("Error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadPods()
    {
        var ns = string.IsNullOrWhiteSpace(SelectedNamespace) ? "default" : SelectedNamespace;
        var kubeConfigPath = string.IsNullOrWhiteSpace(KubeConfigPath) ? string.Empty : KubeConfigPath;
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("Please provide a kubeconfig path (e.g. c:\\k8s\\isalespl-dev1.kcfg).");

        IsLoading = true;
        StatusMessage = "Loading pods...";

        try
        {
            var progress = new Progress<string>(line =>
            {
                StatusMessage = line;
            });

            var pods = await _k8s.GetPodsAsync(ns, kubeConfigPath, progress);

            Pods.Clear();
            foreach (var pod in pods.OrderBy(p => p.Name))
                Pods.Add(pod);

            ApplyFilter();
            StatusMessage = $"Loaded {Pods.Count} pods from namespace '{ns}'.";
            SelectedNamespace = ns;
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Load pods failed for namespace '{ns}': {ex.Message}");
            StatusMessage = $"Failed to load pods: {ex.Message}";
            _userDialogService.ShowError("Error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ViewLogs(PodInfo? pod)
    {
        if (pod == null) return;
        var kubeConfigPath = string.IsNullOrWhiteSpace(KubeConfigPath) ? string.Empty : KubeConfigPath;
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("Please provide a kubeconfig path.");

        IsLoading = true;
        StatusMessage = $"Fetching logs for {pod.Name}...";

        try
        {
            var logs = await _k8s.GetPodLogsAsync(pod.Name, SelectedNamespace, kubeConfigPath, null);
            await _logViewer.ShowLogsAsync(pod.Name, logs);
            StatusMessage = "Logs displayed.";
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Get logs failed for pod '{pod.Name}': {ex.Message}");
            StatusMessage = $"Failed to get logs: {ex.Message}";
            _userDialogService.ShowError("Log Error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ViewMcLikeViewer(PodInfo? pod)
    {
        if (pod == null)
        {
            _userDialogService.ShowInfo("MC Viewer", "Select a pod first.");
            return;
        }

        var kubeConfigPath = string.IsNullOrWhiteSpace(KubeConfigPath) ? string.Empty : KubeConfigPath;
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("Please provide a kubeconfig path.");

        IsLoading = true;
        StatusMessage = $"Opening file browser for {pod.Name}...";

        try
        {
            await _logViewer.ShowMcFileBrowserAsync(pod.Name, SelectedNamespace, kubeConfigPath);
            StatusMessage = "File browser closed.";
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Open file browser failed for pod '{pod.Name}': {ex.Message}");
            StatusMessage = $"Failed to open file browser: {ex.Message}";
            _userDialogService.ShowError("File Browser Error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RestartPod(PodInfo? pod)
    {
        if (pod == null)
            return;

        var kubeConfigPath = string.IsNullOrWhiteSpace(KubeConfigPath) ? string.Empty : KubeConfigPath;
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("Please provide a kubeconfig path.");

        var deploymentName = GetDeploymentNameForPod(pod.Name);
        if (string.IsNullOrWhiteSpace(deploymentName))
            throw new InvalidOperationException($"Could not infer deployment name from pod '{pod.Name}'.");

        IsLoading = true;
        StatusMessage = $"Restarting deployment {deploymentName}...";

        try
        {
            await _k8s.RolloutRestartDeploymentAsync(deploymentName, SelectedNamespace, kubeConfigPath, null);
            StatusMessage = $"Restart requested for deployment '{deploymentName}'.";
            _notificationService.ShowNotification("Restart requested", $"Deployment restarted: {deploymentName}");
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Restart deployment failed for pod '{pod.Name}': {ex.Message}");
            StatusMessage = $"Failed to restart deployment: {ex.Message}";
            _userDialogService.ShowError("Restart Error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task DeletePod(PodInfo? pod)
    {
        if (pod == null)
            return;

        var kubeConfigPath = string.IsNullOrWhiteSpace(KubeConfigPath) ? string.Empty : KubeConfigPath;
        if (string.IsNullOrWhiteSpace(kubeConfigPath))
            throw new ArgumentException("Please provide a kubeconfig path.");

        var confirmed = await _userDialogService.ShowConfirmationAsync(
            "Delete Pod",
            $"Are you sure you want to delete pod '{pod.Name}'?\n\nThis will stop the pod immediately. If it belongs to a deployment, Kubernetes will restart it automatically.");

        if (!confirmed)
            return;

        IsLoading = true;
        StatusMessage = $"Deleting pod {pod.Name}...";

        try
        {
            await _k8s.DeletePodAsync(pod.Name, SelectedNamespace, kubeConfigPath, null);
            StatusMessage = $"Pod '{pod.Name}' deleted.";
            _notificationService.ShowNotification("Pod deleted", $"Pod deleted: {pod.Name}");
            await LoadPods();
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Delete pod failed for pod '{pod.Name}': {ex.Message}");
            StatusMessage = $"Failed to delete pod: {ex.Message}";
            _userDialogService.ShowError("Delete Error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void CopyStatusPart(StatusMessagePart? part)
    {
        if (part == null || !part.IsCopyable)
            return;

        try
        {
            _clipboardService.SetText(part.CopyValue);
            _notificationService.ShowNotification("Copied", $"Copied to clipboard: {part.CopyValue}");
        }
        catch (Exception ex)
        {
            RuntimeDiagnostics.LogError($"Clipboard copy failed: {ex.Message}");
            _notificationService.ShowNotification("Copy failed", ex.Message, isError: true);
        }
    }

    private void UpdateStatusMessageParts(string message)
    {
        StatusMessageParts.Clear();

        foreach (var part in _statusMessageParser.Parse(message))
            StatusMessageParts.Add(part);
    }

    private void ApplyFilter()
    {
        FilteredPods.Clear();

        var query = Pods.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(PodFilter))
        {
            query = query.Where(p => p.Name.Contains(PodFilter, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var pod in query)
            FilteredPods.Add(pod);
    }

    private void PodsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
        {
            foreach (var item in e.NewItems)
            {
                if (item is PodInfo pod)
                    pod.PropertyChanged += PodOnPropertyChanged;
            }
        }

        if (e.OldItems != null)
        {
            foreach (var item in e.OldItems)
            {
                if (item is PodInfo pod)
                    pod.PropertyChanged -= PodOnPropertyChanged;
            }
        }
    }

    private void PodOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not PodInfo pod)
            return;

        if (e.PropertyName == nameof(PodInfo.IsTailFollowEnabled))
        {
            if (pod.IsTailFollowEnabled)
                _logFollowService.Start(SelectedNamespace, pod.Name, KubeConfigPath);
            else
                _logFollowService.Stop(SelectedNamespace, pod.Name, KubeConfigPath);
        }
    }

    private void FollowLogs(PodInfo? pod)
    {
        if (pod == null)
            return;

        _logFollowService.ShowWindow(SelectedNamespace, pod.Name, KubeConfigPath);
    }

    private void ShowRuntimeLog()
    {
        _runtimeLogWindowService.ShowWindow();
    }

    private void ClearPodFilter()
    {
        PodFilter = string.Empty;
    }

    private void CommitPodFilter()
    {
        var value = (PodFilter ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
            return;

        // Keep the filter text stable even if ItemsSource is reordered.
        PodFilter = value;

        // Remove duplicates (case-insensitive), keep most recent at top.
        if (PodFilterHistory.Count > 0 && string.Equals(PodFilterHistory[0], value, StringComparison.OrdinalIgnoreCase))
            return;

        var existing = PodFilterHistory.FirstOrDefault(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
            PodFilterHistory.Remove(existing);

        PodFilterHistory.Insert(0, value);

        while (PodFilterHistory.Count > 5)
            PodFilterHistory.RemoveAt(PodFilterHistory.Count - 1);
    }

    private static void ReplaceHistory(ObservableCollection<string> target, IEnumerable<string> values)
    {
        target.Clear();
        foreach (var value in values.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase))
            target.Add(value);
    }

    internal static string GetDeploymentNameForPod(string podName)
    {
        if (string.IsNullOrWhiteSpace(podName))
            return string.Empty;

        var match = PodSuffixRegex.Match(podName.Trim());
        if (match.Success)
            return match.Groups["deployment"].Value;

        return string.Empty;
    }

    internal static bool TryGetUserFacingProgressMessage(string? line, out string message)
    {
        return KubectlUserFacingMessageFilter.TryGetUserFacingMessage(line, out message);
    }
}

