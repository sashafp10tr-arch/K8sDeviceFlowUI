using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Services;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.Brush;
using WpfBrushes = System.Windows.Media.Brushes;

namespace K8sDeviceFlowUI.ViewModels;

public class LogsViewModel : ObservableObject
{
    private readonly ILogViewerService _logViewerService;
    private readonly LogCopyService _logCopyService;

    private string _podName = string.Empty;
    public string PodName
    {
        get => _podName;
        set => SetProperty(ref _podName, value);
    }

    private string _logContent = string.Empty;
    public string LogContent
    {
        get => _logContent;
        set => SetProperty(ref _logContent, value);
    }

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    private FlowDocument _logDocument = new();
    public FlowDocument LogDocument
    {
        get => _logDocument;
        set => SetProperty(ref _logDocument, value);
    }

    public ICommand OpenExternalCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand CopyLogsCommand { get; }

    public LogsViewModel(string podName, string logContent, ILogViewerService logViewerService, LogCopyService logCopyService)
    {
        PodName = podName;
        LogContent = logContent;
        SearchText = string.Empty;

        _logViewerService = logViewerService;
        _logCopyService = logCopyService;

        OpenExternalCommand = new RelayCommand(() => _logViewerService.OpenInExternalViewer(LogContent));
        SearchCommand = new RelayCommand(UpdateDocumentFromSearch);
        CopyLogsCommand = new RelayCommand(() => _logCopyService.Copy(LogContent));

        UpdateDocumentFromSearch();
    }

    private void UpdateDocumentFromSearch()
    {
        var doc = new FlowDocument();
        var paragraph = new Paragraph();
        doc.PagePadding = new Thickness(10);
        doc.Background = (WpfBrush?)WpfApplication.Current.TryFindResource("PanelBrush") ?? WpfBrushes.Black;
        doc.Foreground = (WpfBrush?)WpfApplication.Current.TryFindResource("PrimaryTextBrush") ?? WpfBrushes.White;

        var primaryBrush = (WpfBrush?)WpfApplication.Current.TryFindResource("PrimaryTextBrush") ?? WpfBrushes.White;
        var debugBrush = (WpfBrush?)WpfApplication.Current.TryFindResource("LogDebugBrush") ?? primaryBrush;
        var infoBrush = (WpfBrush?)WpfApplication.Current.TryFindResource("LogInfoBrush") ?? primaryBrush;
        var warnBrush = (WpfBrush?)WpfApplication.Current.TryFindResource("LogWarnBrush") ?? primaryBrush;
        var errorBrush = (WpfBrush?)WpfApplication.Current.TryFindResource("LogErrorBrush") ?? primaryBrush;
        var highlightBg = (WpfBrush?)WpfApplication.Current.TryFindResource("AccentBrush") ?? WpfBrushes.Yellow;
        var highlightFg = (WpfBrush?)WpfApplication.Current.TryFindResource("AppBgBrush") ?? WpfBrushes.Black;

        static WpfBrush PickLineBrush(string line, WpfBrush primary, WpfBrush debug, WpfBrush info, WpfBrush warn, WpfBrush error)
        {
            // Very simple tag detection; can be extended to regex for your app's log format.
            var s = line.AsSpan();
            if (s.Contains("ERROR", StringComparison.OrdinalIgnoreCase) || s.Contains("[ERR", StringComparison.OrdinalIgnoreCase))
                return error;
            if (s.Contains("WARN", StringComparison.OrdinalIgnoreCase) || s.Contains("[WRN", StringComparison.OrdinalIgnoreCase))
                return warn;
            if (s.Contains("DEBUG", StringComparison.OrdinalIgnoreCase) || s.Contains("[DBG", StringComparison.OrdinalIgnoreCase))
                return debug;
            if (s.Contains("INFO", StringComparison.OrdinalIgnoreCase) || s.Contains("[INF", StringComparison.OrdinalIgnoreCase))
                return info;
            return primary;
        }

        var search = SearchText;
        if (string.IsNullOrWhiteSpace(search))
        {
            foreach (var line in LogContent.Replace("\r\n", "\n").Split('\n'))
            {
                var run = new Run(line) { Foreground = PickLineBrush(line, primaryBrush, debugBrush, infoBrush, warnBrush, errorBrush) };
                paragraph.Inlines.Add(run);
                paragraph.Inlines.Add(new LineBreak());
            }
            paragraph.Margin = new Thickness(0);
            doc.Blocks.Add(paragraph);
            LogDocument = doc;
            return;
        }

        var regex = new Regex(Regex.Escape(search), RegexOptions.IgnoreCase);
        foreach (var line in LogContent.Replace("\r\n", "\n").Split('\n'))
        {
            var baseBrush = PickLineBrush(line, primaryBrush, debugBrush, infoBrush, warnBrush, errorBrush);

            var matches = regex.Matches(line);
            if (matches.Count == 0)
            {
                paragraph.Inlines.Add(new Run(line) { Foreground = baseBrush });
                paragraph.Inlines.Add(new LineBreak());
                continue;
            }

            int lastIndex = 0;
            foreach (Match match in matches)
            {
                if (match.Index > lastIndex)
                    paragraph.Inlines.Add(new Run(line.Substring(lastIndex, match.Index - lastIndex)) { Foreground = baseBrush });

                paragraph.Inlines.Add(new Run(match.Value)
                {
                    Background = highlightBg,
                    Foreground = highlightFg
                });

                lastIndex = match.Index + match.Length;
            }

            if (lastIndex < line.Length)
                paragraph.Inlines.Add(new Run(line.Substring(lastIndex)) { Foreground = baseBrush });

            paragraph.Inlines.Add(new LineBreak());
        }

        paragraph.Margin = new Thickness(0);
        doc.Blocks.Add(paragraph);
        LogDocument = doc;
    }
}

