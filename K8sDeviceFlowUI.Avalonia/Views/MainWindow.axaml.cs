using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace K8sDeviceFlowUI.Avalonia.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }
}