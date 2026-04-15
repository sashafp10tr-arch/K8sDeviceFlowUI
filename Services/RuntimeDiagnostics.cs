using System;
using System.IO;

namespace K8sDeviceFlowUI.Services;

public static class RuntimeDiagnostics
{
    private static readonly object SyncRoot = new();

    public static bool LogAllCommands { get; private set; }
    public static bool LogShortCommandsOnly { get; private set; } = true;

    public static string LogDirectoryPath { get; } = Path.Combine(Path.GetTempPath(), "K8sDeviceFlowUI");

    public static string LogFilePath { get; } = Path.Combine(LogDirectoryPath, "runtime.log");
    public static string ErrorLogFilePath { get; } = Path.Combine(LogDirectoryPath, "runtime.errors.log");

    public static void StartNewSession()
    {
        Directory.CreateDirectory(LogDirectoryPath);
        lock (SyncRoot)
        {
            File.WriteAllText(LogFilePath, string.Empty);
            File.WriteAllText(ErrorLogFilePath, string.Empty);
        }

        Log($"Session started. Log file: {LogFilePath}");
    }

    public static void ConfigureCommandLogging(bool logAllCommands, bool logShortCommandsOnly)
    {
        LogAllCommands = logAllCommands;
        LogShortCommandsOnly = logShortCommandsOnly;
        Log($"Command logging configured. logAllCommands={logAllCommands}, logShortCommandsOnly={logShortCommandsOnly}");
    }

    public static void LogCommand(string shortDescription, string? fullCommand = null)
    {
        if (LogAllCommands && !string.IsNullOrWhiteSpace(fullCommand))
        {
            Log(fullCommand);
            return;
        }

        if (LogShortCommandsOnly && !string.IsNullOrWhiteSpace(shortDescription))
            Log(shortDescription);
    }

    public static void Log(string message)
    {
        WriteLine(LogFilePath, message);
    }

    public static void LogError(string message)
    {
        WriteLine(LogFilePath, $"ERROR: {message}");
        WriteLine(ErrorLogFilePath, message);
    }

    private static void WriteLine(string path, string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";

        Directory.CreateDirectory(LogDirectoryPath);
        lock (SyncRoot)
        {
            File.AppendAllText(path, line + Environment.NewLine);
        }
    }
}