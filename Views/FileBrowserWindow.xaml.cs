using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using K8sDeviceFlowUI.ViewModels;

namespace K8sDeviceFlowUI.Views;

public partial class FileBrowserWindow : Window
{
    public FileBrowserWindow()
    {
        InitializeComponent();
        DataContextChanged += FileBrowserWindow_DataContextChanged;
    }

    private void FileBrowserWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is FileBrowserViewModel vm)
        {
            // Subscribe to property changes to update visibility
            vm.PropertyChanged += (s, args) =>
            {
                if (args.PropertyName == nameof(FileBrowserViewModel.IsViewingFile))
                {
                    FileBrowser.Visibility = vm.IsViewingFile ? Visibility.Collapsed : Visibility.Visible;
                    FileViewer.Visibility = vm.IsViewingFile ? Visibility.Visible : Visibility.Collapsed;
                    Dispatcher.InvokeAsync(() =>
                    {
                        if (vm.IsViewingFile)
                        {
                            FileContentViewer.Focus();
                            FileContentViewer.Select(0, 0);
                        }
                        else
                        {
                            FileBrowser.Focus();
                        }
                    }, DispatcherPriority.Background);
                }
            };
            // Set initial visibility
            FileBrowser.Visibility = vm.IsViewingFile ? Visibility.Collapsed : Visibility.Visible;
            FileViewer.Visibility = vm.IsViewingFile ? Visibility.Visible : Visibility.Collapsed;
            
            // Set focus to the list
            FileBrowser.Focus();
        }
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (DataContext is not FileBrowserViewModel vm)
            return;

        switch (e.Key)
        {
            case Key.F2:
                vm.ViewEnvironmentCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.F3:
                vm.ViewFileCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.Enter:
                vm.NavigateToCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.Escape:
                if (vm.IsViewingFile)
                {
                    vm.CloseViewerCommand.Execute(null);
                    e.Handled = true;
                }
                break;

            case Key.Back:
                vm.NavigateUpCommand.Execute(null);
                e.Handled = true;
                break;

            case Key.Up:
                if (FileBrowser.Visibility == Visibility.Visible && FileBrowser.SelectedIndex > 0)
                {
                    FileBrowser.SelectedIndex--;
                    FileBrowser.ScrollIntoView(FileBrowser.SelectedItem);
                    e.Handled = true;
                }
                break;

            case Key.Down:
                if (FileBrowser.Visibility == Visibility.Visible && FileBrowser.SelectedIndex < FileBrowser.Items.Count - 1)
                {
                    FileBrowser.SelectedIndex++;
                    FileBrowser.ScrollIntoView(FileBrowser.SelectedItem);
                    e.Handled = true;
                }
                break;

            case Key.Home:
                if (FileBrowser.Visibility == Visibility.Visible)
                {
                    FileBrowser.SelectedIndex = 0;
                    FileBrowser.ScrollIntoView(FileBrowser.SelectedItem);
                    e.Handled = true;
                }
                break;

            case Key.End:
                if (FileBrowser.Visibility == Visibility.Visible && FileBrowser.Items.Count > 0)
                {
                    FileBrowser.SelectedIndex = FileBrowser.Items.Count - 1;
                    FileBrowser.ScrollIntoView(FileBrowser.SelectedItem);
                    e.Handled = true;
                }
                break;
        }
    }
}
