using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using K8sDeviceFlowUI.ViewModels;
using K8sDeviceFlowUI.Views;

namespace K8sDeviceFlowUI.Services;

public sealed class LogFollowManager : ILogFollowService, IDisposable
{
    private const string KubectlExe = "kubectl";

    private readonly ConcurrentDictionary<FollowKey, FollowSession> _sessions = new();
    private readonly ConcurrentDictionary<FollowKey, FollowLogsWindow> _windows = new();
    private readonly CancellationTokenSource _shutdownCts = new();

    public FollowSession GetOrCreateSession(FollowKey key)
        => _sessions.GetOrAdd(key, k => new FollowSession(k, _shutdownCts.Token));

    public void Start(FollowKey key)
        => GetOrCreateSession(key).Start();

    public void Stop(FollowKey key)
    {
        if (_sessions.TryGetValue(key, out var session))
            session.Stop();
    }

    public void ShowWindow(FollowKey key)
    {
        var session = GetOrCreateSession(key);

        // Ensure it is following in background.
        session.Start();

        var window = _windows.GetOrAdd(key, _ =>
        {
            var vm = new FollowLogsViewModel(session);
            var w = new FollowLogsWindow { DataContext = vm };
            w.SetSessionKey(key);
            w.RequestHide += (_, __) =>
            {
                // Hide instead of close so reopening is instant.
                w.Hide();
            };
            w.Closed += (_, __) =>
            {
                vm.Dispose();
                _windows.TryRemove(key, out var removedWindow);
            };
            return w;
        });

        if (!window.IsVisible)
            window.Show();

        window.Activate();
        window.Focus();
    }

    public void Start(string namespaceName, string podName, string kubeConfigPath)
        => Start(new FollowKey(namespaceName, podName, kubeConfigPath));

    public void Stop(string namespaceName, string podName, string kubeConfigPath)
        => Stop(new FollowKey(namespaceName, podName, kubeConfigPath));

    public void ShowWindow(string namespaceName, string podName, string kubeConfigPath)
        => ShowWindow(new FollowKey(namespaceName, podName, kubeConfigPath));

    public void Dispose()
    {
        _shutdownCts.Cancel();

        foreach (var w in _windows.Values.ToList())
        {
            try { w.RequestAllowClose(); w.Close(); } catch { /* ignored */ }
        }

        foreach (var session in _sessions.Values.ToList())
        {
            try { session.Dispose(); } catch { /* ignored */ }
        }

        _shutdownCts.Dispose();
    }

    public readonly record struct FollowKey(string Namespace, string PodName, string KubeConfigPath);

    public sealed class FollowSession : IDisposable
    {
        private readonly FollowKey _key;
        private readonly CancellationToken _shutdownToken;
        private readonly object _gate = new();

        private CancellationTokenSource? _runCts;
        private Task? _runTask;
        private volatile bool _desired;

        private readonly ConcurrentQueue<string> _ring = new();
        private int _ringCount;

        // Keep bounded memory: last N lines.
        public int MaxBufferedLines { get; init; } = 20000;

        public string StatusText => _statusText;
        private volatile string _statusText = "Idle";

        public event Action<IReadOnlyList<string>>? LinesAppended;
        public event Action<string>? StatusChanged;

        internal FollowSession(FollowKey key, CancellationToken shutdownToken)
        {
            _key = key;
            _shutdownToken = shutdownToken;
        }

        public void Start()
        {
            lock (_gate)
            {
                _desired = true;
                if (_runTask != null && !_runTask.IsCompleted)
                    return;

                _runCts?.Dispose();
                _runCts = CancellationTokenSource.CreateLinkedTokenSource(_shutdownToken);
                _runTask = Task.Run(() => RunAsync(_runCts.Token));
            }
        }

        public void Stop()
        {
            lock (_gate)
            {
                _desired = false;
                _runCts?.Cancel();
            }
            SetStatus("Stopped");
        }

        public IReadOnlyList<string> GetSnapshot(int maxLines)
        {
            // ConcurrentQueue enumeration is snapshot-ish; ok for UI snapshot.
            var lines = _ring.ToArray();
            if (lines.Length <= maxLines) return lines;
            return lines.Skip(lines.Length - maxLines).ToArray();
        }

        private async Task RunAsync(CancellationToken ct)
        {
            var backoff = TimeSpan.FromSeconds(1);

            while (!ct.IsCancellationRequested)
            {
                if (!_desired)
                {
                    await Task.Delay(250, ct).ConfigureAwait(false);
                    continue;
                }

                try
                {
                    SetStatus("Connecting...");
                    await FollowOnceAsync(ct).ConfigureAwait(false);
                    backoff = TimeSpan.FromSeconds(1);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    RuntimeDiagnostics.LogError($"Follow logs failed for pod '{_key.PodName}' in namespace '{_key.Namespace}': {ex.Message}");
                    SetStatus($"Error: {ex.Message}");
                    // Exponential-ish backoff up to 30s.
                    await Task.Delay(backoff, ct).ConfigureAwait(false);
                    backoff = TimeSpan.FromSeconds(Math.Min(backoff.TotalSeconds * 2, 30));
                }
            }

            SetStatus("Idle");
        }

        private async Task FollowOnceAsync(CancellationToken ct)
        {
            var args = $"-n \"{_key.Namespace}\" --kubeconfig \"{_key.KubeConfigPath}\" logs -f \"{_key.PodName}\" --timestamps=true";

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = KubectlExe,
                    Arguments = args,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                },
                EnableRaisingEvents = true
            };

            if (!process.Start())
                throw new InvalidOperationException("Failed to start kubectl logs -f.");

            using var _ = ct.Register(() =>
            {
                try { process.Kill(entireProcessTree: true); } catch { /* ignored */ }
            });

            SetStatus("Following");

            // Read stdout lines continuously; stderr is treated as status noise.
            var stdoutTask = Task.Run(async () =>
            {
                var batch = new List<string>(256);
                while (!ct.IsCancellationRequested)
                {
                    var line = await process.StandardOutput.ReadLineAsync().ConfigureAwait(false);
                    if (line == null) break;
                    batch.Add(line);
                    if (batch.Count >= 200)
                    {
                        Append(batch);
                        batch = new List<string>(256);
                    }
                }
                if (batch.Count > 0) Append(batch);
            }, ct);

            var stderrTask = Task.Run(async () =>
            {
                while (!ct.IsCancellationRequested)
                {
                    var line = await process.StandardError.ReadLineAsync().ConfigureAwait(false);
                    if (line == null) break;
                    if (!string.IsNullOrWhiteSpace(line))
                        SetStatus(line.Trim());
                }
            }, ct);

            await process.WaitForExitAsync(ct).ConfigureAwait(false);
            await Task.WhenAll(stdoutTask, stderrTask).ConfigureAwait(false);

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"kubectl exited with code {process.ExitCode}.");
        }

        private void Append(IReadOnlyList<string> lines)
        {
            foreach (var line in lines)
            {
                _ring.Enqueue(line);
                var newCount = Interlocked.Increment(ref _ringCount);
                while (newCount > MaxBufferedLines && _ring.TryDequeue(out _))
                    newCount = Interlocked.Decrement(ref _ringCount);
            }

            LinesAppended?.Invoke(lines);
        }

        private void SetStatus(string status)
        {
            _statusText = status;
            StatusChanged?.Invoke(status);
        }

        public void Dispose()
        {
            Stop();
            _runCts?.Dispose();
        }
    }
}

