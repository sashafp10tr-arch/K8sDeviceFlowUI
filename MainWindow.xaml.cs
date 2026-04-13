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

    private void PodFilterComboBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.CommitPodFilterCommand.Execute(null);
    }

    private void PodFilterComboBox_DropDownClosed(object sender, System.EventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.CommitPodFilterCommand.Execute(null);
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
