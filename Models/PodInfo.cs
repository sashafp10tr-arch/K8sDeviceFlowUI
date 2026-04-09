namespace K8sDeviceFlowUI.Models;

public class PodInfo
{
    public string Name { get; set; } = string.Empty;
    public string Namespace { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Node { get; set; } = string.Empty;
    public DateTime? StartTime { get; set; }
    public int ReadyContainers { get; set; }
    public int TotalContainers { get; set; }
    public int RestartCount { get; set; }
    public DateTime? LastRestartTime { get; set; }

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

