using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// Janela de configurações: a página ui\index.html é a prévia aprovada.
// Este formulário só hospeda a página e converte as mensagens em configurações do programa.
internal sealed class SettingsWindow : Form
{
    private const string Host = "zlui.local";
    private static readonly string[] Corners = { "Superior direito", "Superior esquerdo", "Inferior direito", "Inferior esquerdo" };
    // Cada caixa da prévia ("Cartão.campo") e o campo do programa que ela controla
    private static readonly Dictionary<string, Metric> MetricKeys = new Dictionary<string, Metric>
    {
        { "Desempenho.fps", Metric.Fps }, { "Desempenho.ft", Metric.FrameTime }, { "Desempenho.graph", Metric.Graph },
        { "Desempenho.api", Metric.Api },
        { "Benchmark.avg", Metric.Average }, { "Benchmark.max", Metric.Max }, { "Benchmark.low", Metric.Low },
        { "Benchmark.low01", Metric.Low01 },
        { "CPU.model", Metric.CpuName }, { "CPU.use", Metric.CpuUse }, { "CPU.clk", Metric.CpuClock },
        { "CPU.clkmax", Metric.CpuLimit }, { "CPU.peak", Metric.CpuPeak }, { "CPU.temp", Metric.CpuTemperature },
        { "CPU.power", Metric.CpuPower }, { "CPU.cores", Metric.CpuCores },
        { "GPU.model", Metric.GpuName }, { "GPU.use", Metric.GpuUse }, { "GPU.clk", Metric.GpuClock },
        { "GPU.clkmax", Metric.GpuLimit }, { "GPU.peak", Metric.GpuPeak }, { "GPU.temp", Metric.GpuTemperature },
        { "GPU.power", Metric.GpuPower },
        { "Memória.ram", Metric.Ram }, { "Memória.ramrate", Metric.RamSpeed }, { "Memória.vram", Metric.Vram },
        { "Memória.vramclk", Metric.VramClock }
    };

    private readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
    // Cópia das configurações salvas: é atualizada ao aplicar ou ao trocar as opções de atualização
    private OverlaySettings settings;
    private readonly Func<OverlaySettings, bool, string> apply;
    private readonly Benchmark benchmark;
    private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    private readonly string uiFolder;
    private readonly string logoFolder;
    private readonly Timer tick = new Timer { Interval = 300 };
    private bool startupValue, ready;
    private string logoDraft;

    public SettingsWindow(OverlaySettings current, bool startupEnabled, Func<OverlaySettings, bool, string> save, Benchmark bench)
    {
        settings = current.Copy();
        settings.Windows = (string[])current.Windows.Clone();
        startupValue = startupEnabled;
        apply = save;
        benchmark = bench;
        uiFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui");
        logoFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZLOverlay", "logos");

        // Data e hora do build, para saber qual versão está aberta
        Text = "ZL Overlay · Configurações · build " + File.GetLastWriteTime(Application.ExecutablePath).ToString("dd/MM HH:mm");
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 680);
        BackColor = Color.FromArgb(5, 8, 13);
        Controls.Add(web);

        web.CreationProperties = new CoreWebView2CreationProperties
        {
            UserDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZLOverlay", "WebView2")
        };
        // Fundo transparente do controle: o preto fora dos cantos arredondados vinha dele
        web.DefaultBackgroundColor = Color.FromArgb(5, 8, 13);
        web.CoreWebView2InitializationCompleted += (sender, args) =>
        {
            if (!args.IsSuccess)
            {
                LogError(args.InitializationException);
                Close();
                return;
            }
            web.CoreWebView2.SetVirtualHostNameToFolderMapping(Host, uiFolder, CoreWebView2HostResourceAccessKind.Allow);
            web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            web.CoreWebView2.Settings.AreDevToolsEnabled = false;
            web.CoreWebView2.Settings.IsStatusBarEnabled = false;
            web.Source = new Uri("https://" + Host + "/index.html");
        };
        web.WebMessageReceived += OnMessage;
        tick.Tick += (sender, args) => PushBench();
        Load += (sender, args) => { ApplyRounded(); web.EnsureCoreWebView2Async(null); tick.Start(); };
        // Fechar (X) só esconde a janela: o programa continua na bandeja. Minimizar fica na barra de tarefas.
        FormClosing += (sender, args) =>
        {
            if (args.CloseReason == CloseReason.UserClosing)
            {
                args.Cancel = true;
                Hide();
            }
        };
        Resize += (sender, args) => ApplyRounded();
    }

    // Erros do WebView2 ficam num arquivo, para diagnosticar sem janela de erro
    private void LogError(Exception error)
    {
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZLOverlay");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "erro.log"), DateTime.Now + " " + (error == null ? "erro desconhecido" : error.ToString()) + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // Windows 11 arredonda a janela inteira (inclusive o WebView2) pelo DWM; em versões antigas é ignorado
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int preference = 2; // DWMWCP_ROUND
        DwmSetWindowAttribute(Handle, 33, ref preference, sizeof(int));
        SetBorderColor(settings.TitleColor);
    }

    // Cor da borda do Windows 11 segue a cor de título do tema (COLORREF: 0x00BBGGRR)
    private void SetBorderColor(string hex)
    {
        if (!IsHandleCreated || string.IsNullOrEmpty(hex) || hex.Length != 7) return;
        int r = Convert.ToInt32(hex.Substring(1, 2), 16);
        int g = Convert.ToInt32(hex.Substring(3, 2), 16);
        int b = Convert.ToInt32(hex.Substring(5, 2), 16);
        int color = r | (g << 8) | (b << 16);
        DwmSetWindowAttribute(Handle, 34, ref color, sizeof(int)); // DWMWA_BORDER_COLOR
    }

    private void ApplyRounded()
    {
        Region = null;
        web.Region = null;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        var message = json.Deserialize<Dictionary<string, object>>(args.WebMessageAsJson);
        string type = message["type"] as string;
        var data = message.ContainsKey("data") ? message["data"] as Dictionary<string, object> : null;
        switch (type)
        {
            case "ready":
                ready = true;
                SendInit();
                // Procurar ao abrir: só se a pessoa marcou e a última consulta foi há mais de um dia
                if (settings.AutoUpdate && DateTime.Now - settings.LastUpdateCheck >= TimeSpan.FromHours(24))
                    CheckForUpdate();
                break;
            case "autoUpdate":
                {
                    var s = settings.Copy();
                    s.AutoUpdate = data != null && data["on"] is bool && (bool)data["on"];
                    s.Save();
                    settings = s;
                }
                break;
            case "apply":
                Apply(data);
                break;
            case "lang":
                {
                    // Troca só o idioma: usa o mesmo caminho de salvar do Aplicar e atualiza a bandeja
                    var s = settings.Copy();
                    s.Language = Loc.Normalize((string)data["lang"]);
                    string error = apply(s, startupValue);
                    if (error == null)
                    {
                        settings = s.Copy();
                        Loc.Lang = s.Language;
                        Post("zlLang", s.Language);
                    }
                    else Post("zlToast", error, false);
                }
                break;
            case "themeColor":
                SetBorderColor((string)data["color"]);
                break;
            case "listWindows":
                SendWindows();
                break;
            case "logoFile":
                SaveLogo(data);
                break;
            case "logoRemove":
                logoDraft = null;
                break;
            case "exportCsv":
                ExportCsv(data);
                break;
            case "clearHistory":
                benchmark.ClearHistory();
                SendHistory();
                break;
            case "drag":
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
                break;
            case "min":
                WindowState = FormWindowState.Minimized;
                break;
            case "max":
                WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                break;
            case "close":
                Close();
                break;
            case "checkUpdate":
                CheckForUpdate();
                break;
            case "installUpdate":
                // Por enquanto só abre a página da release; o download automático fica para depois.
                try { System.Diagnostics.Process.Start(ReleasesPage); } catch (Exception) { }
                break;
        }
    }

    // Versão instalada e endereço da última release (repositório público 1bytelabs/zl-overlay)
    public const string AppVersion = "1.7";
    private const string ReleasesApi = "https://api.github.com/repos/1bytelabs/zl-overlay/releases/latest";
    private const string ReleasesPage = "https://github.com/1bytelabs/zl-overlay/releases/latest";

    // Consulta a última release em segundo plano e mostra o resultado na aba Sobre
    private void CheckForUpdate()
    {
        PostUpdate("checking", null, null);
        Task.Run(() =>
        {
            string state = "error", version = null, url = null;
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var request = (HttpWebRequest)WebRequest.Create(ReleasesApi);
                request.UserAgent = "ZLOverlay/" + AppVersion;
                request.Accept = "application/vnd.github+json";
                request.Timeout = 8000;
                string body;
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                    body = reader.ReadToEnd();
                var release = json.Deserialize<Dictionary<string, object>>(body);
                string tag = ((release["tag_name"] as string) ?? "").TrimStart('v', 'V');
                Version latest;
                if (!Version.TryParse(tag, out latest)) throw new FormatException("versão inválida: " + tag);
                if (latest > new Version(AppVersion)) { state = "available"; version = tag; url = ReleasesPage; }
                else state = "latest";
            }
            catch (Exception)
            {
                state = "error";
            }
            // Volta para a thread da janela: marca a hora da consulta e atualiza a tela
            BeginInvoke((Action)(() =>
            {
                var s = settings.Copy();
                s.LastUpdateCheck = DateTime.Now;
                s.Save();
                settings = s;
                PostUpdate(state, version, url);
            }));
        });
    }

    private void PostUpdate(string state, string version, string url)
    {
        Post("zlUpdate", (object)new Dictionary<string, object> { { "state", state }, { "version", version ?? "" }, { "url", url ?? "" } });
    }

    private void Apply(Dictionary<string, object> data)
    {
        OverlaySettings candidate = BuildSettings(data);
        bool startup = Convert.ToBoolean(data["startup"]);
        string error = apply(candidate, startup);
        if (error == null)
        {
            startupValue = startup;
            // A cópia da janela acompanha o que foi aplicado, para gravações seguintes não desfazerem nada
            settings = candidate.Copy();
            SetBorderColor(candidate.TitleColor);
        }
        Post("zlToast", error ?? Loc.T("Configurações aplicadas."), error == null);
    }

    // Converte o que a página mandou em configurações do programa
    private OverlaySettings BuildSettings(Dictionary<string, object> data)
    {
        var s = settings.Copy();
        s.Windows = ToStrings(data["windows"]);
        s.ShowEverywhere = Convert.ToBoolean(data["everywhere"]);
        s.ShowBench = Convert.ToBoolean(data["benchOn"]);

        var checkedMap = (Dictionary<string, object>)data["checked"];
        Metric metrics = 0;
        foreach (KeyValuePair<string, Metric> pair in MetricKeys)
        {
            object on;
            if (checkedMap.TryGetValue(pair.Key, out on) && Convert.ToBoolean(on)) metrics |= pair.Value;
        }
        s.Metrics = metrics;

        string corner = data["corner"] as string;
        s.Corner = Math.Max(0, Array.IndexOf(Corners, corner));
        s.X = ToInt(data["mx"]);
        s.Y = ToInt(data["my"]);
        s.Width = ToInt(data["width"]);
        s.Opacity = ToInt(data["opacity"]);
        s.FontSize = ToInt(data["font"]);
        s.TitleSize = ToInt(data["ts"]);
        s.FpsSize = ToInt(data["fps"]);
        s.GraphHeight = ToInt(data["gh"]);
        s.Duration = ToInt(data["duration"]);
        s.Bold = Convert.ToBoolean(data["bold"]);
        s.InfoColor = (string)data["ci"];
        s.TitleColor = (string)data["ct"];
        s.FpsColor = (string)data["cf"];
        s.GraphColor = (string)data["cg"];
        s.TempUnit = (string)data["unit"] == "F" ? "F" : "C";
        s.Theme = (string)data["theme"];

        string logoMode = (string)data["logoMode"];
        s.LogoMode = logoMode == "none" ? "none" : logoMode == "wide" ? "wide" : "sq";
        s.LogoWidth = ToInt(data["logoW"]);
        s.LogoHeight = ToInt(data["logoH"]);
        s.LogoPath = logoDraft ?? settings.LogoPath;

        s.VisibilityKey = ParseKey((string)data["hotVis"], settings.VisibilityKey);
        s.BenchmarkKey = ParseKey((string)data["hotBench"], settings.BenchmarkKey);
        return s;
    }

    private void SaveLogo(Dictionary<string, object> data)
    {
        string dataUrl = (string)data["dataUrl"];
        int comma = dataUrl.IndexOf(',');
        if (comma < 0) return;
        Directory.CreateDirectory(logoFolder);
        string extension = dataUrl.Contains("image/jpeg") ? ".jpg" : ".png";
        string path = Path.Combine(logoFolder, "logo-" + DateTime.Now.Ticks + extension);
        File.WriteAllBytes(path, Convert.FromBase64String(dataUrl.Substring(comma + 1)));
        logoDraft = path;
    }

    private void SendInit()
    {
        var cfg = new Dictionary<string, object>
        {
            { "checked", CheckedMap() },
            { "corner", Corners[Math.Max(0, Math.Min(3, settings.Corner))] },
            { "mx", settings.X }, { "my", settings.Y }, { "width", settings.Width }, { "opacity", settings.Opacity },
            { "font", settings.FontSize }, { "ts", settings.TitleSize }, { "fps", settings.FpsSize }, { "gh", settings.GraphHeight },
            { "duration", settings.Duration }, { "bold", settings.Bold },
            { "ci", settings.InfoColor }, { "ct", settings.TitleColor }, { "cf", settings.FpsColor }, { "cg", settings.GraphColor },
            { "unit", settings.TempUnit }, { "theme", settings.Theme },
            { "logoMode", settings.LogoMode }, { "logoW", settings.LogoWidth }, { "logoH", settings.LogoHeight },
            { "logoData", LogoDataUrl() }, { "logoName", settings.LogoPath == "" ? "" : Path.GetFileName(settings.LogoPath) },
            { "hotVis", KeyText(settings.VisibilityKey) }, { "hotBench", KeyText(settings.BenchmarkKey) },
            { "benchOn", settings.ShowBench }, { "windows", settings.Windows }, { "everywhere", settings.ShowEverywhere }, { "autoUpdate", settings.AutoUpdate }, { "lang", Loc.Normalize(settings.Language) },
            { "startup", startupValue }, { "history", HistoryList() }
        };
        Post("zlInit", cfg);
    }

    private Dictionary<string, object> CheckedMap()
    {
        var map = new Dictionary<string, object>();
        foreach (KeyValuePair<string, Metric> pair in MetricKeys) map[pair.Key] = settings.Has(pair.Value);
        return map;
    }

    private string LogoDataUrl()
    {
        if (settings.LogoMode == "none" || string.IsNullOrEmpty(settings.LogoPath) || !File.Exists(settings.LogoPath)) return null;
        string mime = settings.LogoPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : "image/png";
        return "data:" + mime + ";base64," + Convert.ToBase64String(File.ReadAllBytes(settings.LogoPath));
    }

    private void SendWindows()
    {
        var found = WindowList.Open();
        var list = found.Select(entry => new Dictionary<string, object> { { "t", entry.Title }, { "p", entry.Process } }).ToArray();
        Post("zlWindows", (object)list); // (object): sem isso o array vira a lista de argumentos
    }

    private object[] HistoryList()
    {
        var rounds = benchmark.History();
        var list = new List<object>();
        for (int i = 0; i < rounds.Count; i++)
        {
            Benchmark.Result round = rounds[i];
            list.Add(new Dictionary<string, object>
            {
                { "n", i + 1 }, { "jogo", round.Name ?? "" },
                { "avg", round.Average.ToString("0") }, { "max", round.Max.ToString("0") },
                { "low", round.Low.ToString("0") }, { "low01", round.Low01.ToString("0") },
                { "cpu", round.CpuPeak.HasValue ? (round.CpuPeak.Value / 1000).ToString("0.00") : "—" },
                { "gpu", round.GpuPeak.HasValue ? (round.GpuPeak.Value / 1000).ToString("0.00") : "—" }
            });
        }
        return list.ToArray();
    }

    private void SendHistory()
    {
        Post("zlHistory", (object)HistoryList());
    }

    // Exporta as rodadas marcadas em CSV (separador ponto e vírgula, para abrir no Excel em português)
    private void ExportCsv(Dictionary<string, object> data)
    {
        var picked = new HashSet<int>(((object[])data["rounds"]).Select(value => Convert.ToInt32(value)));
        var rounds = benchmark.History();
        var rows = new List<string> { Loc.T("Rodada;Jogo;Média FPS;Máx. FPS;1% low;0,1% low;Pico CPU GHz;Pico GPU GHz") };
        for (int i = 0; i < rounds.Count; i++)
        {
            if (!picked.Contains(i + 1)) continue;
            Benchmark.Result round = rounds[i];
            rows.Add(string.Join(";", new[]
            {
                (i + 1).ToString(), round.Name ?? "", round.Average.ToString("0.0"), round.Max.ToString("0.0"),
                round.Low.ToString("0.0"), round.Low01.ToString("0.0"),
                round.CpuPeak.HasValue ? (round.CpuPeak.Value / 1000).ToString("0.00") : "",
                round.GpuPeak.HasValue ? (round.GpuPeak.Value / 1000).ToString("0.00") : ""
            }));
        }
        if (rows.Count == 1)
        {
            Post("zlToast", Loc.T("Marque ao menos uma rodada para exportar."), false);
            return;
        }
        using (var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "benchmark-zl-overlay.csv", Title = "Exportar histórico" })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            File.WriteAllLines(dialog.FileName, rows, System.Text.Encoding.UTF8);
            Post("zlToast", Loc.T("Exportado:") + " " + Path.GetFileName(dialog.FileName), true);
        }
    }

    // Benchmark ao vivo para a página (estatísticas e barra de progresso)
    private void PushBench()
    {
        if (!ready) return;
        Benchmark.Status status = benchmark.Snapshot();
        var state = new Dictionary<string, object>
        {
            { "running", status.Running }, { "paused", status.Paused }, { "name", status.Name ?? "" },
            { "progress", status.Progress }, { "remaining", Math.Ceiling(status.Remaining) }
        };
        if (status.Current != null)
        {
            Benchmark.Result c = status.Current;
            state["current"] = new Dictionary<string, object>
            {
                { "name", c.Name ?? "" }, { "seconds", c.Seconds },
                { "avg", c.Average.ToString("0") }, { "max", c.Max.ToString("0") },
                { "low", c.Low.ToString("0") }, { "low01", c.Low01.ToString("0") },
                { "cpuPeak", c.CpuPeak.HasValue ? (c.CpuPeak.Value / 1000).ToString("0.00") : "—" },
                { "gpuPeak", c.GpuPeak.HasValue ? (c.GpuPeak.Value / 1000).ToString("0.00") : "—" }
            };
        }
        Post("zlBench", state);
    }

    private void Post(string function, params object[] arguments)
    {
        if (!ready || web.CoreWebView2 == null) return;
        var parts = new List<string>();
        foreach (object argument in arguments) parts.Add(json.Serialize(argument));
        web.CoreWebView2.ExecuteScriptAsync(function + "(" + string.Join(",", parts) + ");");
    }

    private static string[] ToStrings(object value)
    {
        var list = value as object[];
        return list == null ? new string[0] : list.Select(item => (string)item).ToArray();
    }

    private static int ToInt(object value)
    {
        return Convert.ToInt32(value);
    }

    // "Ctrl+Alt+F10" -> teclas
    internal static Keys ParseKey(string text, Keys fallback)
    {
        if (string.IsNullOrEmpty(text)) return fallback;
        Keys result = Keys.None;
        foreach (string raw in text.Split('+'))
        {
            string part = raw.Trim();
            if (part == "Ctrl") result |= Keys.Control;
            else if (part == "Alt") result |= Keys.Alt;
            else if (part == "Shift") result |= Keys.Shift;
            else
            {
                Keys key;
                if (!Enum.TryParse(part, true, out key)) return fallback;
                result |= key;
            }
        }
        return result == Keys.None ? fallback : result;
    }

    internal static string KeyText(Keys key)
    {
        return ((key & Keys.Control) != 0 ? "Ctrl+" : "") + ((key & Keys.Alt) != 0 ? "Alt+" : "") +
            ((key & Keys.Shift) != 0 ? "Shift+" : "") + (key & Keys.KeyCode);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tick.Dispose();
            web.Dispose();
        }
        base.Dispose(disposing);
    }

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
}
