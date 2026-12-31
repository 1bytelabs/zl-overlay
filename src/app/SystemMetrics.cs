using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal sealed class SystemMetrics : IDisposable
{
    private ulong previousIdle, previousTotal;
    private IntPtr query, gpuCounter;

    public SystemMetrics()
    {
        if (PdhOpenQuery(IntPtr.Zero, IntPtr.Zero, out query) == 0)
            PdhAddEnglishCounter(query, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out gpuCounter);
        ReadCpu();
    }

    public double? ReadCpu()
    {
        ulong idle, kernel, user;
        if (!GetSystemTimes(out idle, out kernel, out user)) return null;
        ulong total = kernel + user;
        ulong delta = total - previousTotal;
        ulong idleDelta = idle - previousIdle;
        bool ready = previousTotal != 0 && delta > 0 && idleDelta <= delta;
        previousTotal = total;
        previousIdle = idle;
        return ready ? (double?)(100.0 * (delta - idleDelta) / delta) : null;
    }

    public static double? ReadMemory(out double? used, out double? total)
    {
        var memory = new MemoryStatus { Size = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
        used = total = null;
        if (!GlobalMemoryStatusEx(ref memory)) return null;
        const double gibibyte = 1024.0 * 1024 * 1024;
        total = memory.TotalPhysical / gibibyte;
        used = (memory.TotalPhysical - memory.AvailablePhysical) / gibibyte;
        return memory.Load;
    }

    public double? ReadGpu()
    {
        if (gpuCounter == IntPtr.Zero || PdhCollectQueryData(query) != 0) return null;
        const uint formatDouble = 0x200;
        const uint moreData = 0x800007D2;
        uint size = 0, count = 0;
        if (PdhGetFormattedCounterArray(gpuCounter, formatDouble, ref size, ref count, IntPtr.Zero) != moreData ||
            size == 0) return null;

        IntPtr buffer = Marshal.AllocHGlobal(checked((int)size));
        try
        {
            if (PdhGetFormattedCounterArray(gpuCounter, formatDouble, ref size, ref count, buffer) != 0)
                return null;
            var engines = new Dictionary<string, double>();
            int stride = Marshal.SizeOf(typeof(CounterItem));
            for (int i = 0; i < count; i++)
            {
                var item = (CounterItem)Marshal.PtrToStructure(IntPtr.Add(buffer, i * stride), typeof(CounterItem));
                if (item.Status > 1 || Double.IsNaN(item.Value) || Double.IsInfinity(item.Value)) continue;
                string name = Marshal.PtrToStringUni(item.Name);
                int keyStart = name.IndexOf("_luid_", StringComparison.OrdinalIgnoreCase);
                if (keyStart < 0) continue;
                string key = name.Substring(keyStart);
                int suffix = key.IndexOf('#');
                if (suffix >= 0) key = key.Substring(0, suffix);
                double existing;
                engines.TryGetValue(key, out existing);
                engines[key] = existing + Math.Max(0, item.Value);
            }

            if (engines.Count == 0) return null;
            double busiest = 0;
            foreach (double utilization in engines.Values) busiest = Math.Max(busiest, utilization);
            return Math.Min(100, busiest);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    public void Dispose()
    {
        if (query != IntPtr.Zero) PdhCloseQuery(query);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Size, Load;
        public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile;
        public ulong TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterItem
    {
        public IntPtr Name;
        public uint Status;
        public double Value;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW")]
    private static extern uint PdhOpenQuery(IntPtr source, IntPtr user, out IntPtr query);
    [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")]
    private static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint size, ref uint count, IntPtr buffer);
    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(IntPtr query);
}
