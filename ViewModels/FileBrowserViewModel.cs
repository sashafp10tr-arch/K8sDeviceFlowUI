using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.ViewModels;

public class FileBrowserViewModel : ObservableObject
{
    private const int CommandTimeoutSeconds = 20;
    private readonly IKubernetesService _k8sService;
    private readonly string _podName;
    private readonly string _namespace;
    private readonly string _kubeConfigPath;

    private string _currentPath = "/";
    public string CurrentPath
    {
        get => _currentPath;
        set => SetProperty(ref _currentPath, value);
    }

    private ObservableCollection<FileSystemEntry> _fileEntries = new();
    public ObservableCollection<FileSystemEntry> FileEntries
    {
        get => _fileEntries;
        set => SetProperty(ref _fileEntries, value);
    }

    private FileSystemEntry? _selectedEntry;
    public FileSystemEntry? SelectedEntry
    {
        get => _selectedEntry;
        set => SetProperty(ref _selectedEntry, value);
    }

    private string _fileContent = string.Empty;
    public string FileContent
    {
        get => _fileContent;
        set => SetProperty(ref _fileContent, value);
    }

    private bool _isViewingFile;
    public bool IsViewingFile
    {
        get => _isViewingFile;
        set => SetProperty(ref _isViewingFile, value);
    }

    private string _viewingFilePath = string.Empty;
    public string ViewingFilePath
    {
        get => _viewingFilePath;
        set => SetProperty(ref _viewingFilePath, value);
    }

    private string _statusText = "Ready.";
    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public ICommand NavigateUpCommand { get; }
    public ICommand NavigateToCommand { get; }
    public ICommand ViewFileCommand { get; }
    public ICommand ViewEnvironmentCommand { get; }
    public ICommand CloseViewerCommand { get; }

    public FileBrowserViewModel(string podName, string namespaceName, string kubeConfigPath, string? initialPath = null)
    {
        _podName = podName;
        _namespace = namespaceName ?? "default";
        _kubeConfigPath = kubeConfigPath;
        _k8sService = new KubernetesService();
        
        CurrentPath = initialPath ?? "/";
        AppendLog($"Runtime log file: {RuntimeDiagnostics.LogFilePath}");
        
        NavigateUpCommand = new AsyncRelayCommand(NavigateUpAsync);
        NavigateToCommand = new AsyncRelayCommand(NavigateToSelectedAsync);
        ViewFileCommand = new AsyncRelayCommand(ViewFileAsync);
        ViewEnvironmentCommand = new AsyncRelayCommand(ViewEnvironmentAsync);
        CloseViewerCommand = new RelayCommand(CloseViewer);

        _ = LoadDirectoryAsync(CurrentPath);
    }

    private async Task LoadDirectoryAsync(string path)
    {
        var normalizedPath = NormalizeRemotePath(path);
        var command = BuildListDirectoryCommand(normalizedPath);
        var authPromptShown = false;

        try
        {
            IsBusy = true;
            CurrentPath = normalizedPath;
            StatusText = $"Loading {normalizedPath}...";
            FileEntries.Clear();
            AppendLog($"> {command}");

            // Add parent directory entry
            if (normalizedPath != "/")
            {
                var parentPath = normalizedPath.TrimEnd('/');
                var lastSlash = parentPath.LastIndexOf('/');
                var parentDir = lastSlash > 0 ? normalizedPath.Substring(0, lastSlash) : "/";

                FileEntries.Add(new FileSystemEntry
                {
                    Name = "..",
                    FullPath = parentDir,
                    IsDirectory = true
                });
            }

            // Execute ls command in pod
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(CommandTimeoutSeconds));
            var progress = new Progress<string>(message =>
            {
                authPromptShown = true;
                ShowUserFacingPrompt(message);
            });
            var lsOutput = await _k8sService.ExecutePodCommandAsync(
                _podName,
                _namespace,
                _kubeConfigPath,
                command,
                progress,
                timeoutCts.Token
            );

            foreach (var entry in ParseDirectoryEntries(lsOutput, normalizedPath))
            {
                FileEntries.Add(entry);
            }

            if (authPromptShown)
                CloseViewer();

            StatusText = $"Loaded {normalizedPath} ({FileEntries.Count} entries).";
        }
        catch (OperationCanceledException)
        {
            var message = $"Timed out after {CommandTimeoutSeconds}s while loading {normalizedPath}.";
            AppendLog(message);
            RuntimeDiagnostics.LogError($"MC load directory timed out for pod '{_podName}' path '{normalizedPath}'.");
            FileContent = $"Error loading directory: {message}";
            StatusText = message;
        }
        catch (Exception ex)
        {
            AppendLog($"Error: {ex.Message}");
            RuntimeDiagnostics.LogError($"MC load directory failed for pod '{_podName}' path '{normalizedPath}': {ex.Message}");
            FileContent = $"Error loading directory: {ex.Message}";
            StatusText = $"Failed to load {normalizedPath}.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    internal static string BuildListDirectoryCommand(string path)
    {
        return $"ls -la -- {QuoteExecArgument(path)}";
    }

    internal static string BuildReadFileCommand(string path)
    {
        return $"cat -- {QuoteExecArgument(path)}";
    }

    internal static string BuildReadEnvironmentCommand()
    {
        return "env";
    }

    internal static IReadOnlyList<FileSystemEntry> ParseDirectoryEntries(string lsOutput, string basePath)
    {
        var entries = new List<FileSystemEntry>();
        var normalizedBasePath = NormalizeRemotePath(basePath);

        var lines = lsOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("total ", StringComparison.Ordinal))
                continue;

            try
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 9)
                    continue;

                var isDirectory = parts[0].StartsWith('d');
                var sizeStr = parts[4];
                var name = string.Join(" ", parts.Skip(8)); // Name might have spaces

                if (name is "." or "..")
                    continue;

                if (!long.TryParse(sizeStr, out var size))
                    size = 0;

                var fullPath = CombineRemotePath(normalizedBasePath, name);

                entries.Add(new FileSystemEntry
                {
                    Name = name,
                    FullPath = fullPath,
                    IsDirectory = isDirectory,
                    Size = size
                });
            }
            catch
            {
                // Skip lines that don't parse correctly
            }
        }

        return entries;
    }

    private async Task NavigateUpAsync()
    {
        if (CurrentPath != "/")
        {
            var parentPath = CurrentPath.TrimEnd('/');
            var lastSlash = parentPath.LastIndexOf('/');
            var parentDir = lastSlash > 0 ? CurrentPath.Substring(0, lastSlash) : "/";
            await LoadDirectoryAsync(parentDir);
        }
    }

    private async Task NavigateToSelectedAsync()
    {
        if (SelectedEntry != null && SelectedEntry.IsDirectory)
        {
            AppendLog($"Navigate to {SelectedEntry.FullPath}");
            await LoadDirectoryAsync(SelectedEntry.FullPath);
        }
    }

    private async Task ViewFileAsync()
    {
        if (SelectedEntry != null && !SelectedEntry.IsDirectory)
        {
            var command = BuildReadFileCommand(SelectedEntry.FullPath);

            try
            {
                IsBusy = true;
                StatusText = $"Reading {SelectedEntry.FullPath}...";
                AppendLog($"> {command}");
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(CommandTimeoutSeconds));
                var progress = new Progress<string>(ShowUserFacingPrompt);

                var content = await _k8sService.ExecutePodCommandAsync(
                    _podName,
                    _namespace,
                    _kubeConfigPath,
                    command,
                    progress,
                    timeoutCts.Token
                );
                
                FileContent = content;
                ViewingFilePath = SelectedEntry.FullPath;
                IsViewingFile = true;
                StatusText = $"Viewing {SelectedEntry.FullPath}.";
            }
            catch (OperationCanceledException)
            {
                var message = $"Timed out after {CommandTimeoutSeconds}s while reading {SelectedEntry.FullPath}.";
                AppendLog(message);
                RuntimeDiagnostics.LogError($"MC read file timed out for pod '{_podName}' path '{SelectedEntry.FullPath}'.");
                FileContent = $"Error reading file: {message}";
                StatusText = message;
                IsViewingFile = true;
            }
            catch (Exception ex)
            {
                AppendLog($"Error: {ex.Message}");
                RuntimeDiagnostics.LogError($"MC read file failed for pod '{_podName}' path '{SelectedEntry.FullPath}': {ex.Message}");
                FileContent = $"Error reading file: {ex.Message}";
                StatusText = $"Failed to read {SelectedEntry.FullPath}.";
                IsViewingFile = true;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    private async Task ViewEnvironmentAsync()
    {
        var command = BuildReadEnvironmentCommand();

        try
        {
            IsBusy = true;
            StatusText = $"Reading environment for {_podName}...";
            AppendLog($"> {command}");
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(CommandTimeoutSeconds));
            var progress = new Progress<string>(ShowUserFacingPrompt);

            var content = await _k8sService.ExecutePodCommandAsync(
                _podName,
                _namespace,
                _kubeConfigPath,
                command,
                progress,
                timeoutCts.Token
            );

            FileContent = content;
            ViewingFilePath = "[Environment Variables]";
            IsViewingFile = true;
            StatusText = $"Viewing environment for {_podName}.";
        }
        catch (OperationCanceledException)
        {
            var message = $"Timed out after {CommandTimeoutSeconds}s while reading environment variables.";
            AppendLog(message);
            RuntimeDiagnostics.LogError($"MC read environment timed out for pod '{_podName}'.");
            FileContent = $"Error reading environment variables: {message}";
            StatusText = message;
            IsViewingFile = true;
        }
        catch (Exception ex)
        {
            AppendLog($"Error: {ex.Message}");
            RuntimeDiagnostics.LogError($"MC read environment failed for pod '{_podName}': {ex.Message}");
            FileContent = $"Error reading environment variables: {ex.Message}";
            StatusText = $"Failed to read environment for {_podName}.";
            IsViewingFile = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void CloseViewer()
    {
        IsViewingFile = false;
        FileContent = string.Empty;
        ViewingFilePath = string.Empty;
    }

    private static string CombineRemotePath(string basePath, string name)
    {
        return basePath == "/"
            ? "/" + name
            : basePath.TrimEnd('/') + "/" + name;
    }

    private static string NormalizeRemotePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "/";

        return path == "/" ? path : path.TrimEnd('/');
    }

    private static string QuoteExecArgument(string value)
    {
        return string.Create(CultureInfo.InvariantCulture, $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"");
    }

    private void AppendLog(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;
        RuntimeDiagnostics.Log($"MC {_podName}: {message}");
    }

    private void ShowUserFacingPrompt(string message)
    {
        FileContent = message;
        ViewingFilePath = "[Authentication Required]";
        IsViewingFile = true;
        StatusText = message;
    }
}
