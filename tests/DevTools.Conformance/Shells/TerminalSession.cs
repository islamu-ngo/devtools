using System.Diagnostics;
using System.Text;

namespace DevTools.Conformance.Shells;

internal sealed class TerminalSession : IAsyncDisposable
{
    private readonly Process _child;
    private readonly Task<string> _errors;
    private readonly char[] _buffer = new char[1024];
    private readonly StringBuilder _output = new();

    internal TerminalSession(ProcessStartInfo start)
    {
        _child = Process.Start(start) ?? throw new InvalidOperationException("No interactive terminal.");
        _errors = _child.StandardError.ReadToEndAsync();
    }

    internal async Task InitializeAsync(ShellEngine engine, string setup)
    {
        if (engine == ShellEngine.Fish)
        {
            // Fish probes terminal capabilities before enabling the line editor. Do not
            // inject the setup command into that protocol exchange.
            await ReceiveAsync("\u001b[0c", TimeSpan.FromSeconds(10), handshake: true);
            await SendAsync("\u001b[?1;2c");
        }
        if (setup.Length != 0)
        {
            await SendAsync(setup + "\n");
        }
        await ReceiveAsync("READY", TimeSpan.FromSeconds(10));
    }

    internal async Task<TimeSpan> InsertAsync(string input, string expected, int moveLeft = 0)
    {
        string motion = string.Concat(Enumerable.Repeat("\u001b[D", moveLeft));
        await SendAsync(input + motion + "\u000f");
        if (await ReceiveAsync("INPUT:", TimeSpan.FromSeconds(3)) != input)
        {
            throw new InvalidDataException("Terminal input differs from the intended literal buffer.");
        }
        long start = Stopwatch.GetTimestamp();
        await SendAsync("\t\a");
        string line = await ReceiveAsync("RESULT:", TimeSpan.FromSeconds(1));
        TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
        if (line.TrimEnd(' ') != expected)
        {
            string evidence = Directory.CreateTempSubdirectory("insertion-").FullName;
            await File.WriteAllLinesAsync(Path.Combine(evidence, "buffers"), [input, expected, line]);
            throw new InvalidDataException("Native shell inserted an unexpected value.");
        }
        if (elapsed > TimeSpan.FromSeconds(1))
        {
            throw new TimeoutException("Shell exceeded its insertion deadline.");
        }
        return elapsed;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_child.HasExited)
            {
                await SendAsync("\u0015exit\r");
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try
                {
                    await _child.WaitForExitAsync(deadline.Token);
                }
                catch (OperationCanceledException)
                {
                    _child.Kill(entireProcessTree: true);
                    await _child.WaitForExitAsync();
                    throw new InvalidDataException("Terminal did not confirm exit.");
                }
            }
            if (_child.ExitCode != 0 || (await _errors).Length != 0)
            {
                throw new InvalidDataException("Shell session failed to settle.");
            }
        }
        finally
        {
            _child.Dispose();
        }
    }

    private async Task SendAsync(string text)
    {
        await _child.StandardInput.WriteAsync(text);
        await _child.StandardInput.FlushAsync();
    }

    private async Task<string> ReceiveAsync(string marker, TimeSpan timeout, bool handshake = false)
    {
        using var limit = new CancellationTokenSource(timeout);
        _output.Clear();
        while (_output.Length < 65536)
        {
            int count;
            try
            {
                count = await _child.StandardOutput.ReadAsync(_buffer.AsMemory(), limit.Token);
            }
            catch (OperationCanceledException) when (limit.IsCancellationRequested)
            {
                string evidence = Directory.CreateTempSubdirectory("terminal-timeout-").FullName;
                await File.WriteAllTextAsync(Path.Combine(evidence, "output"), _output.ToString(), CancellationToken.None);
                throw new InvalidDataException($"Terminal timed out awaiting {marker}.");
            }
            if (count == 0)
            {
                throw new InvalidDataException("Shell terminated before the expected buffer witness.");
            }
            _output.Append(_buffer, 0, count);
            string text = _output.ToString();
            if (handshake && text.Contains(marker, StringComparison.Ordinal))
            {
                return string.Empty;
            }
            if (text.Contains("\u001b[0c", StringComparison.Ordinal))
            {
                _output.Replace("\u001b[0c", "");
                await SendAsync("\u001b[?1;2c");
            }
            if (text.Contains("\u001b[6n", StringComparison.Ordinal))
            {
                _output.Replace("\u001b[6n", "");
                await SendAsync("\u001b[1;1R");
            }
            int index = text.IndexOf("\n" + marker, StringComparison.Ordinal);
            if (index >= 0)
            {
                int begin = index + marker.Length + 1;
                int end = text.IndexOf('\n', begin);
                if (end >= 0)
                {
                    return text[begin..end].TrimEnd('\r');
                }
            }
        }
        throw new InvalidDataException("Unbounded shell response.");
    }
}
