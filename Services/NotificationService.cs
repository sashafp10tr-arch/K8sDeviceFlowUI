using System;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace K8sDeviceFlowUI.Services;

public sealed class NotificationService : INotificationService, IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;

    public NotificationService()
    {
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "K8s Device Flow UI"
        };
    }

    public void ShowNotification(string title, string message, bool isError = false)
    {
        if (isError)
            RuntimeDiagnostics.LogError($"Notification: {title}: {message}");

        try
        {
            _notifyIcon.BalloonTipIcon = isError ? Forms.ToolTipIcon.Error : Forms.ToolTipIcon.Info;
            _notifyIcon.BalloonTipTitle = title;
            _notifyIcon.BalloonTipText = message;
            _notifyIcon.ShowBalloonTip(3000);
        }
        catch
        {
            System.Windows.MessageBox.Show(message, title, System.Windows.MessageBoxButton.OK, isError ? System.Windows.MessageBoxImage.Error : System.Windows.MessageBoxImage.Information);
        }
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}