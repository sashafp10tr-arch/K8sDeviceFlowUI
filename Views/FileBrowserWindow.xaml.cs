using System.Windows;
using System.Windows.Input;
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
                }
            };
            // Set initial visibility
            FileBrowser.Visibility = vm.IsViewingFile ? Visibility.Collapsed : Visibility.Visible;
            FileViewer.Visibility = vm.IsViewingFile ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.F3 && DataContext is FileBrowserViewModel vm)
        {
            vm.ViewFileCommand.Execute(null);
            e.Handled = true;
        }
    }
}
