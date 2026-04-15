using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using K8sDeviceFlowUI.ViewModels;

namespace K8sDeviceFlowUI.Avalonia.Views;

public partial class FileBrowserWindow : Window
{
    public FileBrowserWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnEntriesDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not FileBrowserViewModel viewModel || viewModel.SelectedEntry == null)
            return;

        if (viewModel.SelectedEntry.IsDirectory)
            viewModel.NavigateToCommand.Execute(null);
        else
            viewModel.ViewFileCommand.Execute(null);
    }
}