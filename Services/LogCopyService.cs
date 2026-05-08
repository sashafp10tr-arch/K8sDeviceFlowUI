using System;

namespace K8sDeviceFlowUI.Services;

public sealed class LogCopyService
{
    private readonly IClipboardService _clipboardService;
    private readonly INotificationService _notificationService;

    public LogCopyService(IClipboardService clipboardService, INotificationService notificationService)
    {
        _clipboardService = clipboardService;
        _notificationService = notificationService;
    }

    public void Copy(string logContent)
    {
        try
        {
            _clipboardService.SetText(logContent ?? string.Empty);
            _notificationService.ShowNotification("Copied", "Logs copied to clipboard.");
        }
        catch (Exception ex)
        {
            _notificationService.ShowNotification("Copy failed", ex.Message, isError: true);
        }
    }
}