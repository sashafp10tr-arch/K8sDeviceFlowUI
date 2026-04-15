using System;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using K8sDeviceFlowUI.Helpers;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.ViewModels;

public sealed class FollowLogsViewModel : ObservableObject, IDisposable
{
    private readonly LogFollowManager.FollowSession _session;
    private readonly ConcurrentQueue<string> _pending = new();
    private readonly DispatcherTimer _flushTimer;

    public ObservableCollection<string> Lines { get; } = new();

    // Keep UI lightweight: cap displayed lines (separate from session buffer).
    public int MaxVisibleLines { get; set; } = 5000;

    private string _title;
    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    private string _status;
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public FollowLogsViewModel(LogFollowManager.FollowSession session)
    {
        _session = session;
        _title = "Follow logs";
        _status = session.StatusText;

        // Initial snapshot: show immediately if session already running.
        foreach (var line in session.GetSnapshot(MaxVisibleLines))
            Lines.Add(line);

        _session.LinesAppended += OnLinesAppended;
        _session.StatusChanged += OnStatusChanged;

        _flushTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(120)
        };
        _flushTimer.Tick += (_, __) => Flush();
        _flushTimer.Start();
    }

    public void SetHeader(string ns, string pod)
    {
        Title = $"{ns} / {pod} (Follow)";
    }

    private void OnStatusChanged(string status)
    {
        // StatusChanged can fire from background thread.
        App.Current.Dispatcher.InvokeAsync(() => Status = status, DispatcherPriority.Background);
    }

    private void OnLinesAppended(IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
            _pending.Enqueue(line);
    }

    private void Flush()
    {
        if (_pending.IsEmpty)
            return;

        // Drain up to a reasonable amount per tick.
        var drained = 0;
        while (drained < 800 && _pending.TryDequeue(out var line))
        {
            Lines.Add(line);
            drained++;
        }

        while (Lines.Count > MaxVisibleLines)
            Lines.RemoveAt(0);
    }

    public void Dispose()
    {
        _flushTimer.Stop();
        _session.LinesAppended -= OnLinesAppended;
        _session.StatusChanged -= OnStatusChanged;
    }
}

