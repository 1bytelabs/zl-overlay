using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

internal sealed class Overlay : Form
{
    private readonly FrameCapture capture = new FrameCapture();
    private readonly SystemMetrics metrics = new SystemMetrics();
    private readonly HardwareSensors sensors = new HardwareSensors();
    private readonly Timer timer = new Timer { Interval = 250 };
    private readonly Queue<double?> history = new Queue<double?>();
    private double? lastPeak;
    private readonly Queue<double?> peakHistory = new Queue<double?>();
    private readonly Queue<double> gpuHistory = new Queue<double>();
    private readonly OverlayData data = new OverlayData();
    private readonly NotifyIcon tray;
    private readonly Icon appIcon;
    private readonly ContextMenuStrip menu = new ContextMenuStrip();
    private ToolStripItem miSettings, miToggle, miExit;
    private readonly uint ownPid = (uint)Process.GetCurrentProcess().Id;
    private OverlaySettings settings = OverlaySettings.Load();
    private SettingsWindow window;
    private uint activePid;
    private string activeName;
    private int ticks;
    private bool startup;
    private bool allowVisible;
    private readonly float scale;
    private readonly ForegroundCallback foregroundChanged;
    private readonly IntPtr foregroundHook;
    private readonly int openMessage = RegisterWindowMessage("ZLOverlay.OpenSettings");

    [STAThread]
    private static void Main(string[] args)
    {
        bool created;
        using (var single = new Mutex(true, @"Local\FrameOverlay", out created))
        {
            bool trayOnly = args.Contains("--tray");
            if (!created)
            {
                if (!trayOnly) PostMessage(new IntPtr(0xffff), RegisterWindowMessage("ZLOverlay.OpenSettings"), IntPtr.Zero, IntPtr.Zero);
                return;
            }
            SetProcessDPIAware();
            // Permite que outra instância (com privilégio diferente, por causa do UAC) peça para abrir as configurações
            ChangeWindowMessageFilter((uint)RegisterWindowMessage("ZLOverlay.OpenSettings"), 1);
            Application.EnableVisualStyles();
            using (var overlay = new Overlay())
            {
                // O formulário principal fica oculto, então o evento Shown não dispara: abre as configurações depois que o loop começa
                if (!trayOnly) overlay.BeginInvoke((Action)overlay.OpenSettings);
                // Parâmetro de teste: abre as configurações logo ao iniciar
                if (args.Contains("--settings")) overlay.BeginInvoke((Action)overlay.OpenSettings);
                Application.Run(overlay);
            }
        }
    }

    private Overlay()
    {
        Loc.Lang = Loc.Normalize(settings.Language);
        using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero)) scale = graphics.DpiX / 96f;
        AutoScaleMode = AutoScaleMode.None;
        Text = "ZL Overlay";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size((int)(settings.Width * scale), 80);

        miSettings = menu.Items.Add(Loc.T("Configurações"), null, (sender, args) => OpenSettings());
        miToggle = menu.Items.Add(Loc.T("Mostrar / ocultar"), null, (sender, args) => Toggle());
        miExit = menu.Items.Add(Loc.T("Sair"), null, (sender, args) => Close());
        appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray = new NotifyIcon { Icon = appIcon ?? SystemIcons.Application, Text = "ZL Overlay", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (sender, args) => OpenSettings();
        TryRegister(1, settings.VisibilityKey);
        TryRegister(2, settings.BenchmarkKey);
        foregroundChanged = (hook, kind, hwnd, objectId, childId, thread, time) =>
        {
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            capture.Benchmark.Focus(pid);
        };
        foregroundHook = SetWinEventHook(3, 3, IntPtr.Zero, foregroundChanged, 0, 0, 0);
        timer.Tick += (sender, args) => UpdateMetrics();
        timer.Start();
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams style = base.CreateParams;
            style.ExStyle |= 0x08000000 | 0x00080000 | 0x00000020 | 0x00000080;
            return style;
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0312)
        {
            if (message.WParam == (IntPtr)1) Toggle();
            if (message.WParam == (IntPtr)2) StartBenchmark();
        }
        if (openMessage != 0 && message.Msg == openMessage) OpenSettings();
        base.WndProc(ref message);
    }

    private void StartBenchmark()
    {
        uint pid = ForegroundProcess();
        if (pid == 0 || pid == ownPid) return;
        capture.Benchmark.Start(pid, ProcessName(pid) ?? Loc.T("Janela ativa"), settings.Duration);
        UpdateMetrics();
    }

    private bool TryRegister(int id, Keys key)
    {
        uint modifiers = 0x4000;
        if ((key & Keys.Control) != 0) modifiers |= 2;
        if ((key & Keys.Alt) != 0) modifiers |= 1;
        if ((key & Keys.Shift) != 0) modifiers |= 4;
        return RegisterHotKey(Handle, id, modifiers, (uint)(key & Keys.KeyCode));
    }

    internal void OpenSettings()
    {
        if (window != null)
        {
            // Janela escondida na bandeja: volta a aparecer
            if (!window.Visible) window.Show();
            if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
            window.Activate();
            return;
        }
        try { startup = StartupTask.Enabled(); }
        catch (COMException) { }
        catch (UnauthorizedAccessException) { }
        window = new SettingsWindow(settings, startup, ApplySettings, capture.Benchmark);
        window.FormClosed += (sender, args) => window = null;
        window.Show();
    }

    // Atualiza os textos da bandeja quando o idioma muda
    private void RefreshTrayText()
    {
        miSettings.Text = Loc.T("Configurações");
        miToggle.Text = Loc.T("Mostrar / ocultar");
        miExit.Text = Loc.T("Sair");
    }

    private string ApplySettings(OverlaySettings candidate, bool startWithWindows)
    {
        if (candidate.VisibilityKey == candidate.BenchmarkKey) return Loc.T("Escolha atalhos diferentes para as duas ações.");
        UnregisterHotKey(Handle, 1);
        UnregisterHotKey(Handle, 2);
        if (!TryRegister(1, candidate.VisibilityKey) || !TryRegister(2, candidate.BenchmarkKey))
        {
            RestoreHotkeys();
            return Loc.T("Um dos atalhos já está em uso ou é reservado pelo Windows.");
        }

        bool startupChanged = false;
        try
        {
            if (startup != startWithWindows)
            {
                StartupTask.Set(startWithWindows);
                startupChanged = true;
            }
            candidate.Save();
            settings = candidate;
            startup = startWithWindows;
        }
        catch (Exception error)
        {
            if (startupChanged)
            {
                try { StartupTask.Set(startup); }
                catch (COMException) { }
                catch (UnauthorizedAccessException) { }
            }
            RestoreHotkeys();
            return Loc.T("Não foi possível salvar as configurações.") + " " + error.Message;
        }
        Loc.Lang = Loc.Normalize(candidate.Language);
        RefreshTrayText();
        ApplyWindowRule(ForegroundProcess());
        if (Visible) RenderOverlay();
        return null;
    }

    private void RestoreHotkeys()
    {
        UnregisterHotKey(Handle, 1);
        UnregisterHotKey(Handle, 2);
        TryRegister(1, settings.VisibilityKey);
        TryRegister(2, settings.BenchmarkKey);
    }

    // Ao trocar de janela, mostra o overlay se ela estiver na lista (ou se "todas as janelas" estiver ligado).
    // O atalho continua valendo depois disso, e uma ocultação manual dura até a próxima troca de janela.
    private bool hiddenByUser;

    private void ApplyWindowRule(uint pid)
    {
        if (pid == 0 || pid == ownPid) return;
        string name = ProcessName(pid);
        bool show = settings.ShowEverywhere ||
            (name != null && settings.Windows.Any(window => String.Equals(window, name, StringComparison.OrdinalIgnoreCase)));
        if (show == Visible) return;
        if (show) { allowVisible = true; Show(); RenderOverlay(); }
        else { allowVisible = false; Hide(); }
    }

    private void Toggle()
    {
        if (Visible) { Hide(); hiddenByUser = true; }
        else { allowVisible = true; hiddenByUser = false; Show(); RenderOverlay(); }
    }

    // O overlay só aparece quando o usuário pede (atalho ou menu da bandeja).
    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(value && allowVisible);
    }

    private static uint ForegroundProcess()
    {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        return pid;
    }

    private void UpdateMetrics()
    {
        uint pid = ForegroundProcess();
        capture.Benchmark.Focus(pid);
        if (activePid != pid)
        {
            activePid = pid;
            hiddenByUser = false;
            history.Clear();
            peakHistory.Clear();
            lastPeak = null;
            activeName = pid == ownPid ? null : ProcessName(pid);
            ApplyWindowRule(pid);
        }
        // Jogo detectado pela API gráfica (DirectX, Vulkan, OpenGL): mostra o overlay mesmo fora da lista,
        // a não ser que o usuário tenha ocultado manualmente nesta janela
        if (!Visible && !hiddenByUser && pid != 0 && pid != ownPid && capture.IsGraphicsApp(pid))
        {
            allowVisible = true;
            Show();
            RenderOverlay();
        }
        double? peak;
        bool exclusive;
        data.FrameTime = capture.GetFrameTime(pid == ownPid ? 0 : pid, out peak, out exclusive);
        // Tick sem frame (o PresentMon entrega em rajadas) repete o último valor, para a linha não ser cortada em traços
        // A linha usa o frametime médio, que fica estável; só os picos reais se movem
        if (data.FrameTime.HasValue) lastPeak = data.FrameTime;
        history.Enqueue(data.FrameTime ?? lastPeak);
        if (history.Count > 48) history.Dequeue();
        // Picos reais: só aparecem como pontinha quando sobem bem acima da média
        peakHistory.Enqueue(peak);
        if (peakHistory.Count > 48) peakHistory.Dequeue();
        data.Peaks = peakHistory;
        data.Graph = history;
        data.Api = pid == ownPid ? null : capture.Runtime;
        data.Status = data.FrameTime.HasValue ? (activeName ?? Loc.T("Janela ativa")) :
            capture.Status == "Aguardando quadros" && activeName != null ? Loc.T("Aguardando") + " · " + activeName : Loc.T(capture.Status);
        if (exclusive) data.Status += " · " + Loc.T("Tela cheia exclusiva");

        if (ticks++ % 4 == 0)
        {
            data.Cpu = metrics.ReadCpu();
            HardwareSensors.Reading hardware = sensors.Latest;
            if (hardware.GpuId != data.Hardware.GpuId) gpuHistory.Clear();
            data.Hardware = hardware;
            double? sample = hardware.GpuLoad ?? metrics.ReadGpu();
            if (sample.HasValue)
            {
                gpuHistory.Enqueue(sample.Value);
                if (gpuHistory.Count > 4) gpuHistory.Dequeue();
                data.Gpu = gpuHistory.Average();
            }
            else
            {
                gpuHistory.Clear();
                data.Gpu = null;
            }
            data.Ram = SystemMetrics.ReadMemory(out data.RamUsed, out data.RamTotal);
            capture.Benchmark.ObserveClocks(hardware.CpuClock, hardware.GpuClock);
        }
        data.Benchmark = capture.Benchmark.Snapshot();
        if (Visible) RenderOverlay();
    }

    private static string ProcessName(uint pid)
    {
        if (pid == 0) return null;
        try { using (Process process = Process.GetProcessById((int)pid)) return process.ProcessName; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (Win32Exception) { return null; }
    }

    private bool RenderOverlay()
    {
        IntPtr foreground = GetForegroundWindow();
        Screen screen = settings.Monitor == "*" && foreground != IntPtr.Zero ? Screen.FromHandle(foreground) :
            Screen.AllScreens.FirstOrDefault(value => value.DeviceName == settings.Monitor) ?? Screen.PrimaryScreen;
        Rectangle area = screen.WorkingArea;
        int width = Math.Max(1, Math.Min(area.Width, (int)Math.Ceiling(settings.Width * scale)));
        int logicalWidth = (int)(width / scale);
        int height;
        using (Graphics measuring = Graphics.FromHwnd(IntPtr.Zero))
            height = Math.Max(1, Math.Min(area.Height, (int)Math.Ceiling(OverlayDrawing.Height(measuring, settings, data, logicalWidth) * scale)));

        int marginX = Math.Min((int)(settings.X * scale), area.Width - width);
        int marginY = Math.Min((int)(settings.Y * scale), area.Height - height);
        var origin = new Point((settings.Corner & 1) == 0 ? area.Right - width - marginX : area.Left + marginX,
            settings.Corner < 2 ? area.Top + marginY : area.Bottom - height - marginY);

        var info = new DibHeader { Size = 40, Width = width, Height = -height, Planes = 1, BitCount = 32 };
        IntPtr bits;
        IntPtr bitmap = CreateDIBSection(IntPtr.Zero, ref info, 0, out bits, IntPtr.Zero, 0);
        if (bitmap == IntPtr.Zero) return false;
        IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
        if (dc == IntPtr.Zero) { DeleteObject(bitmap); return false; }
        IntPtr original = SelectObject(dc, bitmap);
        try
        {
            using (var surface = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, bits))
            using (Graphics g = Graphics.FromImage(surface))
            {
                g.Clear(Color.Transparent);
                g.ScaleTransform(scale, scale);
                OverlayDrawing.Draw(g, settings, data, logicalWidth, true);
                g.Flush();
            }
            var size = new Size(width, height);
            var zero = Point.Empty;
            var blend = new Blend { Alpha = 255, Format = 1 };
            bool rendered = UpdateLayeredWindow(Handle, IntPtr.Zero, ref origin, ref size, dc, ref zero, 0, ref blend, 2);
            if (!rendered)
                Debug.WriteLine("UpdateLayeredWindow: " + Marshal.GetLastWin32Error());
            return rendered;
        }
        finally
        {
            SelectObject(dc, original);
            DeleteDC(dc);
            DeleteObject(bitmap);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (window != null) window.Close();
        timer.Dispose();
        if (foregroundHook != IntPtr.Zero) UnhookWinEvent(foregroundHook);
        UnregisterHotKey(Handle, 1);
        UnregisterHotKey(Handle, 2);
        tray.Visible = false;
        tray.Dispose();
        menu.Dispose();
        if (appIcon != null) appIcon.Dispose();
        sensors.Dispose();
        metrics.Dispose();
        capture.Dispose();
        base.OnFormClosed(e);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DibHeader
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, SizeImage;
        public int X, Y;
        public uint Colors, Important;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Blend { public byte Operation, Flags, Alpha, Format; }

    private delegate void ForegroundCallback(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint thread, uint time);

    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool ChangeWindowMessageFilter(uint message, uint action);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module,
        ForegroundCallback callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref DibHeader info, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dest, ref Point point, ref Size size,
        IntPtr source, ref Point origin, uint key, ref Blend blend, uint flags);
}
