using System;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Threading;
using LibreHardwareMonitor.Hardware;

internal sealed class HardwareSensors : IDisposable
{
    internal sealed class Reading
    {
        public double? CpuTemperature, CpuClock, GpuTemperature, GpuClock, GpuLoad;
        public double? VramUsed, VramTotal;
        public double? CpuPower, GpuPower, CpuLimit, GpuLimit, RamSpeed, VramClock;
        public string CpuName, GpuName;
        public string GpuId;
    }

    private readonly ManualResetEvent stop = new ManualResetEvent(false);
    private readonly Thread worker;
    private volatile Reading latest = new Reading();

    public Reading Latest { get { return latest; } }

    public HardwareSensors()
    {
        worker = new Thread(Poll) { IsBackground = true, Name = "FrameOverlay sensors" };
        worker.Start();
    }

    private void Poll()
    {
        try
        {
            var computer = new Computer { IsCpuEnabled = true, IsGpuEnabled = true };
            try
            {
                computer.Open();
                double? ramSpeed = FirmwareValue("Win32_PhysicalMemory", "ConfiguredClockSpeed", true);
                double? cpuLimit = FirmwareValue("Win32_Processor", "MaxClockSpeed", false);
                do { latest = Read(computer, ramSpeed, cpuLimit); }
                while (!stop.WaitOne(1000));
            }
            finally { computer.Close(); }
        }
        catch (Exception error)
        {
            latest = new Reading();
            Trace.TraceWarning("FrameOverlay sensors: {0}", error);
        }
        finally { stop.Close(); }
    }

    private static double? FirmwareValue(string device, string property, bool minimum)
    {
        try
        {
            using (var query = new ManagementObjectSearcher("SELECT " + property + " FROM " + device))
            using (var devices = query.Get())
            {
                double? value = null;
                foreach (ManagementBaseObject item in devices)
                {
                    using (item)
                    {
                        double speed = Convert.ToDouble(item[property]);
                        if (speed <= 0 || speed == 65535) continue;
                        value = !value.HasValue ? speed : minimum ? Math.Min(value.Value, speed) : Math.Max(value.Value, speed);
                    }
                }
                return value;
            }
        }
        catch (ManagementException) { return null; }
        catch (System.Runtime.InteropServices.COMException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static Reading Read(Computer computer, double? ramSpeed, double? cpuLimit)
    {
        var reading = new Reading { RamSpeed = ramSpeed, CpuLimit = cpuLimit };
        foreach (IHardware hardware in computer.Hardware)
        {
            hardware.Update();
            ISensor[] sensors = hardware.Sensors;
            if (hardware.HardwareType == HardwareType.Cpu)
            {
                if (reading.CpuName == null) reading.CpuName = hardware.Name;
                double? temperature = Value(sensors, SensorType.Temperature, "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)") ??
                    Maximum(sensors, SensorType.Temperature, "Core");
                double? clock = Maximum(sensors, SensorType.Clock, "Core", "Effective") ??
                    Maximum(sensors, SensorType.Clock, "Core");
                reading.CpuTemperature = Higher(reading.CpuTemperature, temperature);
                reading.CpuClock = Higher(reading.CpuClock, clock);
                reading.CpuPower = Higher(reading.CpuPower,
                    Value(sensors, SensorType.Power, "CPU Package", "Package", "CPU PPT"));
            }
            else if (hardware.HardwareType == HardwareType.GpuNvidia ||
                     hardware.HardwareType == HardwareType.GpuAmd ||
                     hardware.HardwareType == HardwareType.GpuIntel)
            {
                // The driver core reading can jump between 0 and 100 on some Radeon cards.
                double? load = Value(sensors, SensorType.Load, "D3D 3D", "GPU Render/Compute", "GPU Core") ??
                    Maximum(sensors, SensorType.Load, "D3D");
                double? used = Value(sensors, SensorType.SmallData, "GPU Memory Used");
                double? total = Value(sensors, SensorType.SmallData, "GPU Memory Total");
                if (!used.HasValue || !(total > 0))
                {
                    used = Value(sensors, SensorType.SmallData, "D3D Dedicated Memory Used");
                    total = Value(sensors, SensorType.SmallData, "D3D Dedicated Memory Total");
                }
                double currentLoad = reading.GpuLoad.GetValueOrDefault(-1);
                double newLoad = load.GetValueOrDefault(-1);
                bool prefer = reading.GpuName == null || newLoad > currentLoad ||
                    (newLoad == currentLoad && total.GetValueOrDefault() > reading.VramTotal.GetValueOrDefault());
                if (!prefer) continue;
                reading.GpuName = hardware.Name;
                reading.GpuId = hardware.Identifier.ToString();
                reading.GpuLoad = load;
                reading.GpuTemperature = Value(sensors, SensorType.Temperature, "GPU Core", "GPU Package") ??
                    Maximum(sensors, SensorType.Temperature, "Core");
                reading.GpuClock = Value(sensors, SensorType.Clock, "GPU Core");
                reading.GpuLimit = Value(sensors, SensorType.Clock, "GPU Boost Clock", "GPU Max Clock");
                reading.GpuPower = Value(sensors, SensorType.Power, "GPU Total", "GPU Board", "GPU Package", "GPU PPT");
                reading.VramClock = Value(sensors, SensorType.Clock, "GPU Memory");
                reading.VramUsed = used;
                reading.VramTotal = total > 0 ? total : null;
            }
        }
        return reading;
    }

    private static double? Value(ISensor[] sensors, SensorType type, params string[] names)
    {
        foreach (string name in names)
        {
            ISensor sensor = Array.Find(sensors, item => item.SensorType == type &&
                String.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase) && Valid(type, item.Value));
            if (sensor != null) return sensor.Value;
        }
        return null;
    }

    private static double? Maximum(ISensor[] sensors, SensorType type, params string[] parts)
    {
        return sensors.Where(sensor => sensor.SensorType == type && Valid(type, sensor.Value) &&
            parts.All(part => sensor.Name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(sensor => (double?)sensor.Value).Max();
    }

    private static bool Valid(SensorType type, float? value)
    {
        return value.HasValue && !Single.IsNaN(value.Value) && !Single.IsInfinity(value.Value) &&
            ((type != SensorType.Clock && type != SensorType.Temperature) || value > 0);
    }

    private static double? Higher(double? a, double? b)
    {
        return a.HasValue && b.HasValue ? Math.Max(a.Value, b.Value) : a ?? b;
    }

    public void Dispose()
    {
        try { stop.Set(); }
        catch (ObjectDisposedException) { }
        worker.Join(1000);
    }
}
