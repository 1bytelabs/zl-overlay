using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;

internal sealed class FrameCapture : IDisposable
{
    public readonly Benchmark Benchmark = new Benchmark();
    private readonly string session = "FrameOverlay-" + Process.GetCurrentProcess().SessionId;
    private readonly object gate = new object();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Dictionary<string, Queue<Sample>> streams = new Dictionary<string, Queue<Sample>>();
    private readonly string executable = Path.Combine(
        Path.GetDirectoryName(typeof(FrameCapture).Assembly.Location), "PresentMon.exe");
    private Process process;
    private volatile string error;
    private uint target;
    private int pidColumn = -1;
    private int swapColumn = -1;
    private int timeColumn = -1;
    private int modeColumn = -1;
    private int runtimeColumn = -1;

    private struct Sample
    {
        public long Received;
        public double Milliseconds;
        public bool Exclusive;
    }

    public string Status
    {
        get
        {
            if (error != null) return error;
            if (process != null && process.HasExited) return "Captura encerrada";
            return "Aguardando quadros";
        }
    }

    public FrameCapture()
    {
        if (!File.Exists(executable))
        {
            error = "Instale o PresentMon para medir FPS";
            return;
        }

        // OpenGL presents can require display tracking because they have no DXGI or D3D9 runtime event.
        var capture = new Process { StartInfo = Options(
            "--output_stdout --no_console_stats --v1_metrics --no_track_gpu --no_track_input " +
            "--stop_existing_session --session_name " + session) };
        capture.OutputDataReceived += (sender, args) => ReadFrame(args.Data);
        capture.ErrorDataReceived += (sender, args) =>
        {
            string line = args.Data;
            if (line == null) return;
            if (line.IndexOf("access denied", StringComparison.OrdinalIgnoreCase) >= 0)
                error = "FPS requer acesso ETW. Use -Admin.";
            else if (error == null && line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
                error = "Captura ETW indisponível";
        };
        try
        {
            capture.Start();
            process = capture;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        catch (Win32Exception)
        {
            capture.Dispose();
            error = "Falha ao iniciar o PresentMon";
        }
    }

    private ProcessStartInfo Options(string arguments)
    {
        return new ProcessStartInfo(executable, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
    }

    private void ReadFrame(string line)
    {
        if (String.IsNullOrEmpty(line)) return;
        string[] cells = line.Split(',');
        if (String.Equals(cells[0].TrimStart('\uFEFF'), "Application", StringComparison.OrdinalIgnoreCase))
        {
            pidColumn = FindColumn(cells, "ProcessID");
            swapColumn = FindColumn(cells, "SwapChainAddress");
            timeColumn = FindColumn(cells, "msBetweenPresents");
            modeColumn = FindColumn(cells, "PresentMode");
            runtimeColumn = FindColumn(cells, "Runtime");
            if (pidColumn < 0 || swapColumn < 0 || timeColumn < 0)
                error = "Formato de captura incompatível";
            return;
        }

        uint pid;
        double elapsed;
        if (pidColumn < 0 || swapColumn < 0 || timeColumn < 0 ||
            cells.Length <= Math.Max(pidColumn, Math.Max(swapColumn, timeColumn)) ||
            !UInt32.TryParse(cells[pidColumn], out pid) ||
            !Double.TryParse(cells[timeColumn], NumberStyles.Float, CultureInfo.InvariantCulture, out elapsed) ||
            !(elapsed > 0 && elapsed <= 5000)) return;

        Benchmark.ObserveFrame(pid, cells[swapColumn], elapsed);
        // Qualquer processo que apresente frames por DirectX, Vulkan ou OpenGL conta como jogo
        if (runtimeColumn >= 0 && runtimeColumn < cells.Length && ApiName(cells[runtimeColumn]) != null)
        {
            lock (graphicsGate) graphicsSeen[pid] = clock.ElapsedMilliseconds;
        }
        lock (gate)
        {
            if (pid != target) return;
            long now = clock.ElapsedMilliseconds;
            string swap = cells[swapColumn];
            Queue<Sample> samples;
            if (!streams.TryGetValue(swap, out samples))
                streams.Add(swap, samples = new Queue<Sample>());
            Prune(samples, now);
            string mode = modeColumn >= 0 && modeColumn < cells.Length ? cells[modeColumn] : null;
            if (runtimeColumn >= 0 && runtimeColumn < cells.Length) Runtime = ApiName(cells[runtimeColumn]);
            bool exclusive = mode == "Hardware: Legacy Flip" || mode == "Hardware: Legacy Copy to front buffer";
            samples.Enqueue(new Sample { Received = now, Milliseconds = elapsed, Exclusive = exclusive });
        }
    }

    // Nome da API como aparece na prévia (DXGI/D3D9 viram DirectX; OpenGL e Vulkan ficam como estão)
    private static string ApiName(string runtime)
    {
        if (String.Equals(runtime, "DXGI", StringComparison.OrdinalIgnoreCase) ||
            String.Equals(runtime, "D3D9", StringComparison.OrdinalIgnoreCase)) return "DirectX 12";
        if (String.Equals(runtime, "OpenGL", StringComparison.OrdinalIgnoreCase)) return "OpenGL";
        if (String.Equals(runtime, "Vulkan", StringComparison.OrdinalIgnoreCase)) return "Vulkan";
        return String.IsNullOrEmpty(runtime) ? null : runtime;
    }

    public string Runtime;

    // Processos que apresentaram frames recentemente por uma API gráfica (DirectX, Vulkan, OpenGL)
    private readonly object graphicsGate = new object();
    private readonly Dictionary<uint, long> graphicsSeen = new Dictionary<uint, long>();

    public bool IsGraphicsApp(uint pid)
    {
        lock (graphicsGate)
        {
            long seen;
            return graphicsSeen.TryGetValue(pid, out seen) && clock.ElapsedMilliseconds - seen < 3000;
        }
    }

    private static int FindColumn(string[] cells, string name)
    {
        return Array.FindIndex(cells, cell => String.Equals(cell, name, StringComparison.OrdinalIgnoreCase));
    }

    public double? GetFrameTime(uint pid, out double? peak, out bool exclusive)
    {
        lock (gate)
        {
            peak = null;
            exclusive = false;
            if (pid != target)
            {
                target = pid;
                streams.Clear();
            }

            long now = clock.ElapsedMilliseconds;
            Queue<Sample> busiest = null;
            var expired = new List<string>();
            foreach (var stream in streams)
            {
                Prune(stream.Value, now);
                if (stream.Value.Count == 0) expired.Add(stream.Key);
                else if (busiest == null || stream.Value.Count > busiest.Count) busiest = stream.Value;
            }
            foreach (string swap in expired) streams.Remove(swap);
            if (busiest == null || busiest.Count < 2) return null;
            double total = 0;
            foreach (Sample sample in busiest)
            {
                total += sample.Milliseconds;
                exclusive = sample.Exclusive;
                if (now - sample.Received <= 300 && (!peak.HasValue || sample.Milliseconds > peak.Value))
                    peak = sample.Milliseconds;
            }
            return total / busiest.Count;
        }
    }

    private static void Prune(Queue<Sample> samples, long now)
    {
        while (samples.Count > 0 && now - samples.Peek().Received > 1500) samples.Dequeue();
    }

    public void Dispose()
    {
        if (process == null) return;
        try
        {
            if (!process.HasExited)
            {
                using (var stop = Process.Start(Options("--terminate_existing_session --session_name " + session)))
                {
                    if (!stop.WaitForExit(1000)) stop.Kill();
                }
                if (!process.WaitForExit(1000)) process.Kill();
            }
        }
        catch (Win32Exception) { }
        catch (InvalidOperationException) { }
        finally { process.Dispose(); }
    }
}
