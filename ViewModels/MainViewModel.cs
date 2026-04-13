using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly IKubernetesService _k8s;
    private readonly ILogViewerService _logViewer;
    private readonly INotificationService _notificationService;
    private readonly IClipboardService _clipboardService;
    private readonly IStatusMessageParser _statusMessageParser;
    private readonly IAppSettingsService _appSettingsService;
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
    public ICommand CopyStatusPartCommand { get; }
    public ICommand ApplySkinCommand { get; }
    public ICommand ClearPodFilterCommand { get; }
    public ICommand CommitPodFilterCommand { get; }

    private string _selectedSkin = SkinManager.CurrentSkinPath;
    public string SelectedSkin
    {
        get => _selectedSkin;
        set
        {
            if (!SetProperty(ref _selectedSkin, value))
                return;
            SkinManager.ApplySkin(_selectedSkin);
        }
    }

    public MainViewModel(
        IKubernetesService k8s,
        ILogViewerService logViewer,
        INotificationService notificationService,
        IClipboardService clipboardService,
        IStatusMessageParser statusMessageParser,
        IAppSettingsService appSettingsService,
        AppSettingsState settingsState)
    {
        _k8s = k8s;
        _logViewer = logViewer;
        _notificationService = notificationService;
        _clipboardService = clipboardService;
        _statusMessageParser = statusMessageParser;
        _appSettingsService = appSettingsService;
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
        CopyStatusPartCommand = new RelayCommand<StatusMessagePart?>(CopyStatusPart);
        ApplySkinCommand = new RelayCommand(() => SkinManager.ApplySkin(SelectedSkin));
        ClearPodFilterCommand = new RelayCommand(ClearPodFilter);
        CommitPodFilterCommand = new RelayCommand(CommitPodFilter);

        ReplaceHistory(NamespaceHistory, settingsState.NamespaceHistory);
        ReplaceHistory(KubeConfigHistory, settingsState.KubeConfigHistory);
        ReplaceHistory(PodFilterHistory, settingsState.PodFilterHistory);
        UpdateStatusMessageParts(StatusMessage);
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
            StatusMessage = $"Error: {ex.Message}";
            System.Windows.MessageBox.Show(ex.Message, "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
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
                // Keep the last emitted line visible during kubectl auth/log operations.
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
            StatusMessage = $"Failed to load pods: {ex.Message}";
            System.Windows.MessageBox.Show(ex.Message, "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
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
            var progress = new Progress<string>(line => StatusMessage = line);
            var logs = await _k8s.GetPodLogsAsync(pod.Name, SelectedNamespace, kubeConfigPath, progress);
            await _logViewer.ShowLogsAsync(pod.Name, logs);
            StatusMessage = "Logs displayed.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to get logs: {ex.Message}";
            System.Windows.MessageBox.Show(ex.Message, "Log Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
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
            System.Windows.MessageBox.Show("Select a pod first.", "MC Viewer", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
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
            StatusMessage = $"Failed to open file browser: {ex.Message}";
            System.Windows.MessageBox.Show(ex.Message, "File Browser Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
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

    private void ClearPodFilter()
    {
        PodFilter = string.Empty;
    }

    private void CommitPodFilter()
    {
        var value = (PodFilter ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
            return;

        // Remove duplicates (case-insensitive), keep most recent at top.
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
}

