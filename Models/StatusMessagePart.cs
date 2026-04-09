namespace K8sDeviceFlowUI.Models;

public sealed class StatusMessagePart
{
    public string Text { get; }

    public string CopyValue { get; }

    public bool IsCopyable => !string.IsNullOrWhiteSpace(CopyValue);

    public StatusMessagePart(string text, string copyValue = "")
    {
        Text = text;
        CopyValue = copyValue;
    }
}