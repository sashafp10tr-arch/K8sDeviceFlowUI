using Avalonia.Controls;
using Avalonia.Threading;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Services;

public sealed class AvaloniaClipboardService : IClipboardService
{
    private readonly Func<Window?> _windowProvider;

    public AvaloniaClipboardService(Func<Window?> windowProvider)
    {
        _windowProvider = windowProvider;
    }

    public void SetText(string text)
    {
        Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var clipboard = _windowProvider()?.Clipboard;
            if (clipboard != null)
                await clipboard.SetTextAsync(text);
        }).GetAwaiter().GetResult();
    }
}