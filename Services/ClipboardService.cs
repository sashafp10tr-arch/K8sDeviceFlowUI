namespace K8sDeviceFlowUI.Services;

public sealed class ClipboardService : IClipboardService
{
    public void SetText(string text)
    {
        System.Windows.Clipboard.SetText(text);
    }
}