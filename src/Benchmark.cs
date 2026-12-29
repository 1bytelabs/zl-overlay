using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class Benchmark
{
    internal sealed class Result
    {
        public string Name;
        public double Average, Low, Max, Low01;
        public int Seconds;
        public double? CpuPeak, GpuPeak;
        public DateTime When;
    }

    internal sealed class Status
    {
        public string Name;
        public bool Running, Paused;
        public double Remaining, Progress;
        public Result Current, Previous;
    }

    private sealed class Stream
    {
        public readonly List<double> Samples = new List<double>();
        public bool SkipNext = true;
        public double Milliseconds;
    }

    private readonly object gate = new object();
    private readonly Dictionary<string, Stream> streams = new Dictionary<string, Stream>();
    private uint target;
    private bool focused;
    private string name;
    private double duration;
    private double? cpuPeak, gpuPeak;
    private Result current, previous;
    private readonly List<Result> history = new List<Result>();

    public List<Result> History()
    {
        lock (gate) return new List<Result>(history);
    }

    public void ClearHistory()
    {
        lock (gate)
        {
            history.Clear();
            current = null;
            previous = null;
        }
    }

    public void Start(uint pid, string processName, int seconds)
    {
        lock (gate)
        {
            target = pid;
            focused = true;
            name = processName;
            duration = seconds * 1000.0;
            streams.Clear();
            cpuPeak = gpuPeak = null;
        }
    }

    public void Focus(uint pid)
    {
        lock (gate)
        {
            bool next = pid != 0 && pid == target;
            if (focused && !next)
                foreach (Stream stream in streams.Values) stream.SkipNext = true;
            focused = next;
        }
    }

    public void ObserveClocks(double? cpu, double? gpu)
    {
        lock (gate)
        {
            if (!focused || target == 0 || streams.Count == 0) return;
            if (cpu.HasValue && (!cpuPeak.HasValue || cpu > cpuPeak)) cpuPeak = cpu;
            if (gpu.HasValue && (!gpuPeak.HasValue || gpu > gpuPeak)) gpuPeak = gpu;
        }
    }

    public void ObserveFrame(uint pid, string swap, double milliseconds)
    {
        lock (gate)
        {
            if (target == 0 || pid != target || !focused) return;
            Stream stream;
            if (!streams.TryGetValue(swap, out stream))
                streams.Add(swap, stream = new Stream());
            if (stream.SkipNext) { stream.SkipNext = false; return; }

            stream.Samples.Add(milliseconds);
            stream.Milliseconds += milliseconds;
            Stream busiest = Busiest();
            if (busiest.Milliseconds < duration) return;

            var slowest = busiest.Samples.OrderByDescending(value => value).ToList();
            int tail = Math.Max(1, (int)Math.Ceiling(slowest.Count * .01));
            int tail01 = Math.Max(1, (int)Math.Ceiling(slowest.Count * .001));
            double slowMean = slowest.Take(tail).Average();
            double slowMean01 = slowest.Take(tail01).Average();
            previous = current;
            current = new Result
            {
                Name = name,
                Seconds = (int)(duration / 1000),
                Average = 1000.0 * busiest.Samples.Count / busiest.Milliseconds,
                Max = 1000.0 / slowest[slowest.Count - 1],
                Low = 1000.0 / slowMean,
                Low01 = 1000.0 / slowMean01,
                CpuPeak = cpuPeak,
                GpuPeak = gpuPeak,
                When = DateTime.Now
            };
            history.Add(current);
            target = 0;
            streams.Clear();
        }
    }

    private Stream Busiest()
    {
        Stream best = null;
        foreach (Stream stream in streams.Values)
            if (best == null || stream.Samples.Count > best.Samples.Count) best = stream;
        return best;
    }

    public Status Snapshot()
    {
        lock (gate)
        {
            bool running = target != 0;
            Stream stream = Busiest();
            double elapsed = stream == null ? 0 : stream.Milliseconds;
            return new Status
            {
                Name = name,
                Running = running,
                Paused = running && !focused,
                Remaining = running ? Math.Max(0, (duration - elapsed) / 1000) : 0,
                Progress = running ? Math.Min(1, elapsed / duration) : current != null ? 1 : 0,
                Current = current,
                Previous = previous
            };
        }
    }
}
