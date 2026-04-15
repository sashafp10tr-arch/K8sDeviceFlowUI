using K8sDeviceFlowUI.Helpers;

namespace K8sDeviceFlowUI.Models;

public class PodInfo : ObservableObject
{
    private string _name = string.Empty;
    public string Name { get => _name; set => SetProperty(ref _name, value); }

    private string _namespace = string.Empty;
    public string Namespace { get => _namespace; set => SetProperty(ref _namespace, value); }

    private string _status = string.Empty;
    public string Status { get => _status; set => SetProperty(ref _status, value); }

    private string _node = string.Empty;
    public string Node { get => _node; set => SetProperty(ref _node, value); }

    private DateTime? _startTime;
    public DateTime? StartTime { get => _startTime; set => SetProperty(ref _startTime, value); }

    private int _readyContainers;
    public int ReadyContainers { get => _readyContainers; set => SetProperty(ref _readyContainers, value); }

    private int _totalContainers;
    public int TotalContainers { get => _totalContainers; set => SetProperty(ref _totalContainers, value); }

    private int _restartCount;
    public int RestartCount { get => _restartCount; set => SetProperty(ref _restartCount, value); }

    private DateTime? _lastRestartTime;
    public DateTime? LastRestartTime { get => _lastRestartTime; set => SetProperty(ref _lastRestartTime, value); }

    private bool _isTailFollowEnabled;
    public bool IsTailFollowEnabled { get => _isTailFollowEnabled; set => SetProperty(ref _isTailFollowEnabled, value); }

    public string ReadySummary => TotalContainers > 0 ? $"{ReadyContainers}/{TotalContainers}" : "-";

    public string RestartSummary
    {
        get
        {
            if (RestartCount <= 0)
                return "0";

            if (LastRestartTime == null)
                return RestartCount.ToString();

            return $"{RestartCount} ({FormatRelativeTime(LastRestartTime.Value)} ago)";
        }
    }

    public bool IsCrashLoopBackOff => string.Equals(Status, "CrashLoopBackOff", StringComparison.OrdinalIgnoreCase);
    public bool HasWarningState => IsCrashLoopBackOff || string.Equals(Status, "Failed", StringComparison.OrdinalIgnoreCase) || ReadyContainers < TotalContainers;

    public string RunningTime
    {
        get
        {
            if (StartTime == null)
                return string.Empty;

            return FormatRelativeTime(StartTime.Value);
        }
    }

    internal static string FormatRelativeTime(DateTime timestamp)
    {
        var utc = timestamp.Kind switch
        {
            DateTimeKind.Utc => timestamp,
            DateTimeKind.Local => timestamp.ToUniversalTime(),
            _ => DateTime.SpecifyKind(timestamp, DateTimeKind.Utc)
        };

        var age = DateTime.UtcNow - utc;
        if (age < TimeSpan.Zero) age = TimeSpan.Zero;

        if (age.TotalDays >= 1) return $"{(int)age.TotalDays}d {age.Hours:00}h";
        if (age.TotalHours >= 1) return $"{(int)age.TotalHours}h {age.Minutes:00}m";
        if (age.TotalMinutes >= 1) return $"{(int)age.TotalMinutes}m {age.Seconds:00}s";
        return $"{age.Seconds}s";
    }
}

