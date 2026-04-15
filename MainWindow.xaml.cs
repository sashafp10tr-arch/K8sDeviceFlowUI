using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.ViewModels;

namespace K8sDeviceFlowUI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void PodFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not System.Windows.Controls.ComboBox cb)
            return;

        if (cb.SelectedItem is not string selected || string.IsNullOrWhiteSpace(selected))
            return;

        if (DataContext is not MainViewModel vm)
            return;

        // Let WPF update Text binding first, then commit history without clobbering Text.
        Dispatcher.InvokeAsync(() => vm.CommitPodFilterCommand.Execute(null), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void PodCard_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // Set the selected pod when clicking on a card
        if (sender is Border border && border.DataContext is PodInfo podInfo)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.SelectedPod = podInfo;
            }
        }
    }
}
