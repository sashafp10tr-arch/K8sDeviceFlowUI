using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace K8sDeviceFlowUI.Services;

public sealed class RuntimeLogTerminalService : IRuntimeLogWindowService, IDisposable
{
    private Process? _terminalProcess;

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    public void ShowWindow()
    {
        if (_terminalProcess != null && !_terminalProcess.HasExited)
        {
            ActivateExistingWindow(_terminalProcess);
            return;
        }

        Directory.CreateDirectory(RuntimeDiagnostics.LogDirectoryPath);

        var escapedPath = RuntimeDiagnostics.ErrorLogFilePath.Replace("'", "''");
        var command = "$Host.UI.RawUI.WindowTitle = 'K8sDeviceFlowUI Errors'; "
            + $"if (-not (Test-Path '{escapedPath}')) {{ New-Item -ItemType File -Path '{escapedPath}' -Force | Out-Null }}; "
            + "Write-Host 'Showing application errors only. Full diagnostics stay in runtime.log'; "
            + $"Get-Content -Path '{escapedPath}' -Wait";

        _terminalProcess = Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoExit -Command \"{command}\"",
            UseShellExecute = true,
            CreateNoWindow = false,
            WorkingDirectory = RuntimeDiagnostics.LogDirectoryPath
        });
    }

    public void Dispose()
    {
        if (_terminalProcess == null)
            return;

        try
        {
            if (!_terminalProcess.HasExited)
                _terminalProcess.Kill(entireProcessTree: true);
        }
        catch
        {
            // Ignore failures during shutdown.
        }
        finally
        {
            _terminalProcess.Dispose();
            _terminalProcess = null;
        }
    }

    private static void ActivateExistingWindow(Process process)
    {
        try
        {
            process.Refresh();
            if (process.MainWindowHandle == IntPtr.Zero)
                return;

            const int SW_RESTORE = 9;
            ShowWindow(process.MainWindowHandle, SW_RESTORE);
            SetForegroundWindow(process.MainWindowHandle);
        }
        catch
        {
            // Best effort only.
        }
    }
}