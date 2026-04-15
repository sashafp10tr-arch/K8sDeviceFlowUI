using System;
using System.ComponentModel;
using System.Windows;
using K8sDeviceFlowUI.Services;
using K8sDeviceFlowUI.ViewModels;

namespace K8sDeviceFlowUI.Views;

public partial class FollowLogsWindow : Window
{
    private bool _allowClose;
    private LogFollowManager.FollowKey? _key;

    public event EventHandler? RequestHide;

    public FollowLogsWindow()
    {
        InitializeComponent();
    }

    public void SetSessionKey(LogFollowManager.FollowKey key)
    {
        _key = key;
        if (DataContext is FollowLogsViewModel vm)
            vm.SetHeader(key.Namespace, key.PodName);
    }

    public void RequestAllowClose() => _allowClose = true;

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            RequestHide?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.OnClosing(e);
    }
}

