using System;
using K8sDeviceFlowUI.Services;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public class LogCopyServiceTests
{
    [Fact]
    public void Copy_CopiesLogs_AndShowsSuccessNotification()
    {
        var clipboard = new FakeClipboardService();
        var notifications = new FakeNotificationService();
        var service = new LogCopyService(clipboard, notifications);

        service.Copy("line 1\nline 2");

        Assert.Equal("line 1\nline 2", clipboard.LastText);
        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal("Copied", notification.Title);
        Assert.Equal("Logs copied to clipboard.", notification.Message);
        Assert.False(notification.IsError);
    }

    [Fact]
    public void Copy_ShowsFailureNotification_WhenClipboardThrows()
    {
        var clipboard = new FakeClipboardService { ExceptionToThrow = new InvalidOperationException("Clipboard busy") };
        var notifications = new FakeNotificationService();
        var service = new LogCopyService(clipboard, notifications);

        service.Copy("line 1");

        var notification = Assert.Single(notifications.Notifications);
        Assert.Equal("Copy failed", notification.Title);
        Assert.Equal("Clipboard busy", notification.Message);
        Assert.True(notification.IsError);
    }

    private sealed class FakeClipboardService : IClipboardService
    {
        public string? LastText { get; private set; }

        public Exception? ExceptionToThrow { get; set; }

        public void SetText(string text)
        {
            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            LastText = text;
        }
    }

    private sealed class FakeNotificationService : INotificationService
    {
        public List<(string Title, string Message, bool IsError)> Notifications { get; } = new();

        public void ShowNotification(string title, string message, bool isError = false)
        {
            Notifications.Add((title, message, isError));
        }
    }
}