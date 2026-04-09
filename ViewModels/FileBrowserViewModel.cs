using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.ViewModels;

public class FileBrowserViewModel : ObservableObject
{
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

    public FileBrowserViewModel(string podName, string? initialPath = null)
    {
        CurrentPath = initialPath ?? "/";
        
        NavigateUpCommand = new RelayCommand(NavigateUp);
        NavigateToCommand = new RelayCommand(NavigateToSelected);
        ViewFileCommand = new RelayCommand(ViewFile);
        CloseViewerCommand = new RelayCommand(CloseViewer);

        LoadDirectory(CurrentPath);
    }

    private void LoadDirectory(string path)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                path = "/";
            }

            CurrentPath = path;
            FileEntries.Clear();

            // Add parent directory entry
            if (path != "/")
            {
                var parentPath = Directory.GetParent(path)?.FullName ?? "/";
                FileEntries.Add(new FileSystemEntry
                {
                    Name = "..",
                    FullPath = parentPath,
                    IsDirectory = true
                });
            }

            // Add directories
            foreach (var dir in Directory.GetDirectories(path).OrderBy(d => new DirectoryInfo(d).Name))
            {
                var dirInfo = new DirectoryInfo(dir);
                FileEntries.Add(new FileSystemEntry
                {
                    Name = dirInfo.Name,
                    FullPath = dirInfo.FullName,
                    IsDirectory = true,
                    Modified = dirInfo.LastWriteTime
                });
            }

            // Add files
            foreach (var file in Directory.GetFiles(path).OrderBy(f => Path.GetFileName(f)))
            {
                var fileInfo = new FileInfo(file);
                FileEntries.Add(new FileSystemEntry
                {
                    Name = fileInfo.Name,
                    FullPath = fileInfo.FullName,
                    IsDirectory = false,
                    Size = fileInfo.Length,
                    Modified = fileInfo.LastWriteTime
                });
            }
        }
        catch (UnauthorizedAccessException)
        {
            FileContent = "Access denied to this directory.";
        }
        catch (Exception ex)
        {
            FileContent = $"Error loading directory: {ex.Message}";
        }
    }

    private void NavigateUp()
    {
        if (CurrentPath != "/")
        {
            var parentPath = Directory.GetParent(CurrentPath)?.FullName ?? "/";
            LoadDirectory(parentPath);
        }
    }

    private void NavigateToSelected()
    {
        if (SelectedEntry != null && SelectedEntry.IsDirectory)
        {
            LoadDirectory(SelectedEntry.FullPath);
        }
    }

    private void ViewFile()
    {
        if (SelectedEntry != null && !SelectedEntry.IsDirectory)
        {
            try
            {
                FileContent = File.ReadAllText(SelectedEntry.FullPath);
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
