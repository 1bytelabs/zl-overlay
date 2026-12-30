using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Windows.Forms;
using System.Xml.Serialization;
using Microsoft.Win32;

[Flags]
public enum Metric : long
{
    Fps = 1L << 0, FrameTime = 1L << 1, Graph = 1L << 2,
    Average = 1L << 3, Low = 1L << 4, CpuName = 1L << 5, CpuUse = 1L << 6,
    CpuClock = 1L << 7, CpuTemperature = 1L << 8, CpuPower = 1L << 9,
    CpuLimit = 1L << 10, GpuName = 1L << 11, GpuUse = 1L << 12,
    GpuClock = 1L << 13, GpuTemperature = 1L << 14, GpuPower = 1L << 15,
    GpuLimit = 1L << 16, Ram = 1L << 17, RamSpeed = 1L << 18,
    Vram = 1L << 19, VramClock = 1L << 20,
    CpuPeak = 1L << 21, GpuPeak = 1L << 22, Api = 1L << 23,
    Max = 1L << 24, Low01 = 1L << 25, CpuCores = 1L << 26
}

public sealed class OverlaySettings
{
    private const string RegistryPath = @"Software\FrameOverlay";
    public string Monitor = "";
    public int Corner = 1, X = 16, Y = 16, Width = 320, Opacity = 85, FontSize = 13, Duration = 20;
    public bool Bold;
    // Aparência: tamanhos e cores separados (títulos, informações, FPS e gráfico)
    public int TitleSize = 13, FpsSize = 28, GraphHeight = 36;
    public string TitleColor = "#3ee6a6", InfoColor = "#ffffff", FpsColor = "#ffffff", GraphColor = "#3ee6a6";
    public string TempUnit = "C";
    // Tema do programa inteiro (nome do tema escolhido)
    public string Theme = "ZL Verde";
    // Idioma da interface e dos textos do overlay: "pt", "en" ou "es"
    public string Language = "pt";
    // Logo: caminho de um PNG/JPG; vazio = logo ZL; "none" = sem logo
    public string LogoPath = "", LogoMode = "sq";
    public int LogoWidth = 56, LogoHeight = 56;
    // Janelas monitoradas: nomes de executável; ShowEverywhere ignora a lista
    public string[] Windows = new string[0];
    public bool ShowEverywhere;
    // Mostra o resultado do benchmark no overlay (botão "Ocultar resultado do overlay")
    public bool ShowBench = true;
    // Procurar atualizações ao abrir o programa (desligado por padrão; no máximo uma consulta por dia)
    public bool AutoUpdate = false;
    public DateTime LastUpdateCheck = DateTime.MinValue;
    public Keys VisibilityKey = Keys.Control | Keys.Alt | Keys.F10;
    public Keys BenchmarkKey = Keys.Control | Keys.Alt | Keys.F9;
    public Metric Metrics = Metric.Fps | Metric.FrameTime | Metric.Graph | Metric.Average | Metric.Low |
        Metric.CpuName | Metric.CpuUse | Metric.CpuClock | Metric.CpuTemperature |
        Metric.GpuName | Metric.GpuUse | Metric.GpuClock | Metric.GpuTemperature | Metric.Ram | Metric.Vram;

    public bool Has(Metric metric) { return (Metrics & metric) != 0; }
    internal OverlaySettings Copy() { return (OverlaySettings)MemberwiseClone(); }

    internal static OverlaySettings Load()
    {
        try
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath))
            {
                if (key == null) return new OverlaySettings();
                string saved = key.GetValue("Settings") as string;
                if (saved != null)
                {
                    using (var reader = new StringReader(saved))
                        return (OverlaySettings)new XmlSerializer(typeof(OverlaySettings)).Deserialize(reader);
                }
                return new OverlaySettings { Monitor = key.GetValue("Monitor", "") as string ?? "" };
            }
        }
        catch (InvalidOperationException) { return new OverlaySettings(); }
        catch (System.Security.SecurityException) { return new OverlaySettings(); }
        catch (UnauthorizedAccessException) { return new OverlaySettings(); }
    }

    internal void Save()
    {
        using (var writer = new StringWriter())
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
        {
            new XmlSerializer(typeof(OverlaySettings)).Serialize(writer, this);
            key.SetValue("Settings", writer.ToString());
        }
    }
}

internal static class StartupTask
{
    private static readonly string Name = "ZL Overlay - " + WindowsIdentity.GetCurrent().User.Value;

    private static dynamic Connect()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        service.Connect();
        return service;
    }

    public static bool Enabled()
    {
        dynamic folder = Connect().GetFolder("\\");
        try { return folder.GetTask(Name).Enabled; }
        catch (FileNotFoundException error)
        {
            if ((uint)error.HResult == 0x80070002) return false;
            throw;
        }
        catch (System.Runtime.InteropServices.COMException error)
        {
            if ((uint)error.ErrorCode == 0x80070002) return false;
            throw;
        }
    }

    public static void Set(bool enabled)
    {
        dynamic service = Connect();
        dynamic folder = service.GetFolder("\\");
        if (!enabled) { folder.DeleteTask(Name, 0); return; }

        string user = WindowsIdentity.GetCurrent().Name;
        dynamic task = service.NewTask(0);
        task.RegistrationInfo.Description = "Inicia o ZL Overlay ao entrar no Windows.";
        task.Principal.UserId = user;
        task.Principal.LogonType = 3;
        task.Principal.RunLevel = 1;
        task.Settings.DisallowStartIfOnBatteries = false;
        task.Settings.StopIfGoingOnBatteries = false;
        task.Settings.ExecutionTimeLimit = "PT0S";
        dynamic trigger = task.Triggers.Create(9);
        trigger.UserId = user;
        dynamic action = task.Actions.Create(0);
        action.Path = Application.ExecutablePath;
        action.Arguments = "--tray";
        action.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);
        folder.RegisterTaskDefinition(Name, task, 6, user, null, 3, null);
    }
}
