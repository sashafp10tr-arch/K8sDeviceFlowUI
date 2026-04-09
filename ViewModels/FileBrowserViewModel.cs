using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Input;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.ViewModels;

public class FileBrowserViewModel : ObservableObject
{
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

    public ICommand NavigateUpCommand { get; }
    public ICommand NavigateToCommand { get; }
    public ICommand ViewFileCommand { get; }
    public ICommand CloseViewerCommand { get; }

    public FileBrowserViewModel(string podName, string namespaceName, string kubeConfigPath, string? initialPath = null)
    {
        _podName = podName;
        _namespace = namespaceName ?? "default";
        _kubeConfigPath = kubeConfigPath;
        _k8sService = new KubernetesService();
        
        CurrentPath = initialPath ?? "/";
        
        NavigateUpCommand = new AsyncRelayCommand(NavigateUpAsync);
        NavigateToCommand = new AsyncRelayCommand(NavigateToSelectedAsync);
        ViewFileCommand = new AsyncRelayCommand(ViewFileAsync);
        CloseViewerCommand = new RelayCommand(CloseViewer);

        _ = LoadDirectoryAsync(CurrentPath);
    }

    private async Task LoadDirectoryAsync(string path)
    {
        try
        {
            CurrentPath = path;
            FileEntries.Clear();

            // Add parent directory entry
            if (path != "/")
            {
                var parentPath = path.TrimEnd('/');
                var lastSlash = parentPath.LastIndexOf('/');
                var parentDir = lastSlash > 0 ? path.Substring(0, lastSlash) : "/";

                FileEntries.Add(new FileSystemEntry
                {
                    Name = "..",
                    FullPath = parentDir,
                    IsDirectory = true
                });
            }

            // Execute ls command in pod
            var lsOutput = await _k8sService.ExecutePodCommandAsync(
                _podName,
                _namespace,
                _kubeConfigPath,
                $"ls -la {path}",
                null
            );

            ParseLsOutput(lsOutput, path);
        }
        catch (Exception ex)
        {
            FileContent = $"Error loading directory: {ex.Message}";
        }
    }

    private void ParseLsOutput(string lsOutput, string basePath)
    {
        // Parse ls -la output format:
        // drwxr-xr-x 2 root root 4096 Jan 1 12:00 dirname
        // -rw-r--r-- 1 root root 1234 Jan 1 12:00 filename

        var lines = lsOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var line in lines.Skip(1)) // Skip "total" line
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                var parts = Regex.Split(line, @"\s+");
                if (parts.Length < 9)
                    continue;

                var isDirectory = parts[0].StartsWith('d');
                var sizeStr = parts[4];
                var name = string.Join(" ", parts.Skip(8)); // Name might have spaces

                if (!long.TryParse(sizeStr, out var size))
                    size = 0;

                var fullPath = basePath.TrimEnd('/') + "/" + name;

                FileEntries.Add(new FileSystemEntry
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
            await LoadDirectoryAsync(SelectedEntry.FullPath);
        }
    }

    private async Task ViewFileAsync()
    {
        if (SelectedEntry != null && !SelectedEntry.IsDirectory)
        {
            try
            {
                var content = await _k8sService.ExecutePodCommandAsync(
                    _podName,
                    _namespace,
                    _kubeConfigPath,
                    $"cat {SelectedEntry.FullPath}",
                    null
                );
                
                FileContent = content;
                ViewingFilePath = SelectedEntry.FullPath;
                IsViewingFile = true;
            }
            catch (Exception ex)
            {
                FileContent = $"Error reading file: {ex.Message}";
                IsViewingFile = true;
            }
        }
    }

    private void CloseViewer()
    {
        IsViewingFile = false;
        FileContent = string.Empty;
        ViewingFilePath = string.Empty;
    }
}
