using System;
using System.Linq;
using K8sDeviceFlowUI.Helpers;

namespace K8sDeviceFlowUI.ViewModels;

public class McLikeViewerViewModel : ObservableObject
{
    public string Title { get; }

    public string FormattedContent { get; }

    public string StatusText { get; }

    public McLikeViewerViewModel(string podName, string logContent)
    {
        var normalizedContent = logContent.Replace("\r\n", "\n");
        var lines = normalizedContent.Split('\n');
        var lineNumberWidth = Math.Max(4, lines.Length.ToString().Length);

        Title = $"MC Viewer - {podName}";
        FormattedContent = string.Join(Environment.NewLine, lines.Select((line, index) => $"{(index + 1).ToString().PadLeft(lineNumberWidth)}  {line}"));
        StatusText = $"{lines.Length} lines";
    }
}