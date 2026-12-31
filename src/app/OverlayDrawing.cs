using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;

internal sealed class OverlayData
{
    public double? FrameTime, Cpu, Gpu, Ram, RamUsed, RamTotal;
    public string Status, Api;
    public HardwareSensors.Reading Hardware = new HardwareSensors.Reading();
    public IEnumerable<double?> Graph = new double?[0];
    public IEnumerable<double?> Peaks = new double?[0];
    public Benchmark.Status Benchmark = new Benchmark.Status();
}

internal static class OverlayDrawing
{
    public static readonly Color Muted = Color.FromArgb(180, 195, 210);
    public static readonly Color Accent = Color.FromArgb(55, 245, 168);
    public static readonly Color Ink = Color.FromArgb(245, 249, 255);
    private static readonly Color DefaultAccent = Accent;
    private const int Margin = 14;
    // A logo fica no canto superior direito, com o mesmo recuo do exemplo da prévia
    private const int LogoInset = 12, LogoTop = 10;
    private static Image cachedLogo;
    private static string cachedKey;

    public static int Height(Graphics g, OverlaySettings settings, OverlayData data, int width)
    {
        return Draw(g, settings, data, width, false);
    }

    public static int Draw(Graphics g, OverlaySettings settings, OverlayData data, int width, bool paint)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var colors = new Palette(
            Parse(settings.TitleColor, DefaultAccent),
            Parse(settings.InfoColor, Color.White),
            Parse(settings.FpsColor, Color.White),
            Parse(settings.GraphColor, DefaultAccent));
        Image logo = LoadLogo(settings);
        int logoW = logo == null ? 0 : settings.LogoWidth;
        int logoH = logo == null ? 0 : settings.LogoHeight;
        int logoLeft = logo == null ? 0 : width - LogoInset - logoW;
        int logoBottom = logo == null ? 0 : LogoTop + logoH;

        using (var text = new Font("Segoe UI", settings.FontSize, settings.Bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var title = new Font("Segoe UI", settings.TitleSize, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var big = new Font("Segoe UI", settings.FpsSize, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            var layout = new Layout(g, text, title, big, colors, settings, width, paint, logoLeft, logoBottom);
            if (paint)
            {
                using (var shape = new GraphicsPath())
                {
                    // Height is based on the same layout pass as the text.
                    int height = Height(g, settings, data, width);
                    // Cantos arredondados, como o .mini da prévia (border-radius 14px)
                    var box = new Rectangle(0, 0, width - 1, height - 1);
                    int d = 28;
                    shape.AddArc(box.Left, box.Top, d, d, 180, 90);
                    shape.AddArc(box.Right - d, box.Top, d, d, 270, 90);
                    shape.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
                    shape.AddArc(box.Left, box.Bottom - d, d, d, 90, 90);
                    shape.CloseFigure();
                    using (var background = new SolidBrush(Color.FromArgb(settings.Opacity * 255 / 100, 9, 16, 26)))
                        g.FillPath(background, shape);
                    using (var edge = new Pen(Color.FromArgb(Math.Min(150, settings.Opacity * 2), colors.Title)))
                        g.DrawPath(edge, shape);
                }
            }

            if (settings.Has(Metric.Fps))
                layout.Headline(data.FrameTime.HasValue ? (1000 / data.FrameTime.Value).ToString("0") : "—");

            // Frametime fica ao lado do gráfico, como na prévia
            string frameTime = Enabled(settings, Metric.FrameTime, Format(data.FrameTime, "0.0", " ms"));
            if (settings.Has(Metric.Graph)) layout.Plot(data.Graph, data.Peaks, frameTime);
            else if (frameTime != null) layout.Row(null, frameTime);

            var b = data.Benchmark;
            if (b.Running || (b.Current != null && settings.ShowBench))
            {
                if (b.Running)
                {
                    layout.Row("BENCHMARK", b.Paused ? Loc.T("Pausado") : Format(Math.Ceiling(b.Remaining), "0", " s"));
                    layout.Progress(b.Progress);
                }
                else
                {
                    layout.Row("BENCHMARK", Enabled(settings, Metric.Average, Loc.T("Média") + " " + Format(b.Current.Average, "0", " FPS")),
                        Enabled(settings, Metric.Max, Loc.T("Máx.") + " " + Format(b.Current.Max, "0", "")),
                        Enabled(settings, Metric.Low, "1% low " + Format(b.Current.Low, "0", " FPS")),
                        Enabled(settings, Metric.Low01, "0,1% low " + Format(b.Current.Low01, "0", " FPS")),
                        Enabled(settings, Metric.CpuPeak, Loc.T("Pico CPU") + " " + Clock(b.Current.CpuPeak)),
                        Enabled(settings, Metric.GpuPeak, Loc.T("Pico GPU") + " " + Clock(b.Current.GpuPeak)));
                }
            }

            var h = data.Hardware;
            layout.Row("CPU", Enabled(settings, Metric.CpuName, h.CpuName ?? "—"),
                Enabled(settings, Metric.CpuUse, Format(data.Cpu, "0", "%")),
                Enabled(settings, Metric.CpuTemperature, Temp(h.CpuTemperature, settings)),
                Enabled(settings, Metric.CpuClock, Clock(h.CpuClock)),
                Enabled(settings, Metric.CpuLimit, Loc.T("Máx.") + " " + Clock(h.CpuLimit)),
                Enabled(settings, Metric.CpuPower, Format(h.CpuPower, "0.0", " W")));
            layout.Row("GPU", Enabled(settings, Metric.GpuName, h.GpuName ?? "—"),
                Enabled(settings, Metric.GpuUse, Format(data.Gpu, "0", "%")),
                Enabled(settings, Metric.GpuTemperature, Temp(h.GpuTemperature, settings)),
                Enabled(settings, Metric.GpuClock, Clock(h.GpuClock)),
                Enabled(settings, Metric.GpuLimit, Loc.T("Máx.") + " " + Clock(h.GpuLimit)),
                Enabled(settings, Metric.GpuPower, Format(h.GpuPower, "0.0", " W")));
            layout.Row("RAM", Enabled(settings, Metric.Ram, Memory(data.Ram, data.RamUsed, data.RamTotal)),
                Enabled(settings, Metric.RamSpeed, Format(h.RamSpeed, "0", " MT/s")));
            layout.Row("VRAM", Enabled(settings, Metric.Vram, Memory(h.VramUsed / h.VramTotal * 100, h.VramUsed / 1024, h.VramTotal / 1024)),
                Enabled(settings, Metric.VramClock, Format(h.VramClock, "0", " MHz")));
            // A API gráfica fica abaixo da VRAM, e não na linha do desempenho
            layout.Row("API", Enabled(settings, Metric.Api, data.Api ?? "—"));
            layout.Caption(data.Status);

            if (paint && logo != null) DrawLogo(g, logo, logoLeft, logoW, logoH);
            return (int)Math.Ceiling(layout.Y + Margin - 5);
        }
    }

    private static void DrawLogo(Graphics g, Image logo, int left, int width, int height)
    {
        // Mantém a proporção da imagem dentro da caixa da logo
        float scale = Math.Min((float)width / logo.Width, (float)height / logo.Height);
        float w = logo.Width * scale, h = logo.Height * scale;
        g.DrawImage(logo, left + (width - w) / 2, LogoTop + (height - h) / 2, w, h);
    }

    private static Image LoadLogo(OverlaySettings settings)
    {
        if (settings.LogoMode == "none") return null;
        string key = settings.LogoPath ?? "";
        if (cachedLogo != null && cachedKey == key) return cachedLogo;
        Image image = null;
        if (key.Length > 0 && File.Exists(key))
        {
            try { image = Image.FromStream(new MemoryStream(File.ReadAllBytes(key))); }
            catch (ArgumentException) { image = null; }
            catch (IOException) { image = null; }
        }
        if (image == null)
        {
            // Sem logotipo escolhido, usa o ícone do próprio programa
            using (Icon icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
                if (icon != null) image = icon.ToBitmap();
        }
        cachedLogo = image;
        cachedKey = key;
        return image;
    }

    private static Color Parse(string hex, Color fallback)
    {
        try { return ColorTranslator.FromHtml(hex); }
        catch (ArgumentException) { return fallback; }
        catch (FormatException) { return fallback; }
    }

    private static string Temp(double? celsius, OverlaySettings settings)
    {
        if (!celsius.HasValue) return "—";
        return settings.TempUnit == "F"
            ? Format(celsius.Value * 9 / 5 + 32, "0", " °F")
            : Format(celsius.Value, "0", " °C");
    }

    private static string Enabled(OverlaySettings settings, Metric metric, string value)
    {
        return settings.Has(metric) ? value : null;
    }

    internal static string Format(double? value, string format, string suffix)
    {
        return value.HasValue ? value.Value.ToString(format) + suffix : "—";
    }

    internal static string Clock(double? value) { return Format(value / 1000, "0.00", " GHz"); }

    private static string Memory(double? percent, double? used, double? total)
    {
        return Format(percent, "0", "%") + "  " + Format(used, "0.0", "") + " / " + Format(total, "0.0", " GB");
    }

    private sealed class Palette
    {
        public readonly Color Title, Info, Fps, Graph;
        public Palette(Color title, Color info, Color fps, Color graph)
        {
            Title = title; Info = info; Fps = fps; Graph = graph;
        }
    }

    private sealed class Layout
    {
        private readonly Graphics g;
        private readonly Font text, title, big;
        private readonly Palette colors;
        private readonly OverlaySettings settings;
        private readonly bool paint;
        private readonly int right;
        private readonly float lineHeight;
        private readonly int logoLeft, logoBottom;
        public float Y = Margin;

        public Layout(Graphics graphics, Font body, Font heading, Font number, Palette palette,
            OverlaySettings options, int width, bool draw, int logoX, int logoY)
        {
            g = graphics; text = body; title = heading; big = number; colors = palette; settings = options;
            paint = draw; right = width - Margin; logoLeft = logoX; logoBottom = logoY;
            lineHeight = body.Size + 6;
        }

        // Linhas abaixo do FPS que caem na altura da logo descem para passar por baixo dela
        private void Settle()
        {
            if (logoBottom > 0 && Y < logoBottom) Y = logoBottom + 4;
        }

        public void Row(string heading, params string[] values)
        {
            if (!values.Any(value => value != null)) return;
            Settle();
            float x = Margin;
            if (heading != null) Item(heading, title, colors.Title, ref x);
            foreach (string value in values)
                if (value != null) Item(value, text, colors.Info, ref x);
            Y += lineHeight + 5;
        }

        public void Headline(string fps)
        {
            // O FPS é o número grande; a palavra "FPS" fica menor, ao lado
            float textRight = logoLeft > 0 ? logoLeft - 8 : right;
            float numberWidth = g.MeasureString(fps, big).Width;
            if (paint)
            {
                Text(fps, big, colors.Fps, Margin, Y, textRight - Margin);
                Text("FPS", text, colors.Info, Margin + numberWidth + 6, Y + big.Size - text.Size - 2, textRight - Margin - numberWidth - 6);
            }
            Y += big.Size + 8;
        }

        private void Item(string value, Font font, Color color, ref float x)
        {
            float width = Math.Min(right - Margin, g.MeasureString(value, font).Width);
            if (x > Margin && x + width > right) { x = Margin; Y += lineHeight; }
            if (paint) Text(value, font, color, x, Y, right - x);
            x += width + 7;
        }

        public void Caption(string value)
        {
            if (String.IsNullOrEmpty(value)) return;
            Settle();
            if (paint) Text(value, text, Muted, Margin, Y, right - Margin);
            Y += lineHeight;
        }

        private void Text(string value, Font font, Color color, float x, float y, float width)
        {
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(value, font, brush, new RectangleF(x, y, width, Math.Max(lineHeight, font.Size + 6) + 2), format);
        }

        public void Progress(double progress)
        {
            Settle();
            if (paint)
            {
                using (var track = new SolidBrush(Color.FromArgb(65, Muted)))
                using (var fill = new SolidBrush(colors.Title))
                {
                    g.FillRectangle(track, Margin, Y, right - Margin, 3);
                    g.FillRectangle(fill, Margin, Y, (float)((right - Margin) * progress), 3);
                }
            }
            Y += 9;
        }

        public void Plot(IEnumerable<double?> history, IEnumerable<double?> peaks, string frameTime)
        {
            Settle();
            float plotHeight = settings.GraphHeight;
            float left = Margin;
            if (frameTime != null)
            {
                // O valor de frametime fica à esquerda da linha, na mesma altura
                float labelWidth = g.MeasureString(frameTime, text).Width;
                if (paint) Text(frameTime, text, colors.Info, Margin, Y + (plotHeight - lineHeight) / 2, labelWidth + 4);
                left = Margin + labelWidth + 10;
            }
            if (paint)
            {
                double?[] samples = history.ToArray();
                const double reference = 1000.0 / 60;
                // Escala fixa: a linha de base fica sempre na altura de 60 FPS, reta, e só os picos sobem
                double maximum = reference * 2.5;
                // Chão da linha: o frametime atual (último valor médio), reto em todo o gráfico
                // Mediana, não o último valor: a base quase não se mexe
                var recent = samples.Where(value => value.HasValue).Select(value => value.Value).OrderBy(value => value).ToList();
                double floorValue = recent.Count == 0 ? reference : recent[recent.Count / 2];
                // Linha reta alinhada à altura do texto do frametime (centro do gráfico)
                // Arredondado para pixel inteiro: a base fica nítida e com a mesma espessura dos triângulos
                float baseY = (float)Math.Round(Y + plotHeight / 2f) + 0.5f;
                double?[] peakSamples = peaks.ToArray();
                using (var trace = new Pen(colors.Graph, 1.5f) { LineJoin = LineJoin.Round })
                {
                    // Triângulos que realmente serão desenhados (com espaçamento), com tamanho e posição
                    var triangles = new List<float[]>(); // {x, meia base, altura}
                    float lastTriangleX = float.MinValue;
                    for (int i = 0; i < samples.Length && i < peakSamples.Length; i++)
                    {
                        if (!samples[i].HasValue || !peakSamples[i].HasValue) continue;
                        if (peakSamples[i].Value < floorValue * 1.03) continue;
                        float x = left + (right - left) * (48 - samples.Length + i) / 47f;
                        double excess = (peakSamples[i].Value - floorValue) / maximum;
                        // Altura e largura seguem o tamanho do pico: oscilação pequena vira triângulo pequeno
                        float lift = (float)Math.Min(plotHeight * 0.4, Math.Max(4, excess * plotHeight * 0.5));
                        float half = Math.Max(2.5f, Math.Min(4f, lift));
                        // Não desenha triângulo colado no anterior: eles se encavalariam
                        if (x - lastTriangleX < half * 2 + 2) continue;
                        lastTriangleX = x;
                        triangles.Add(new float[] { x, half, lift });
                    }

                    // A linha reta para só antes e depois de cada triângulo desenhado, como no preview
                    var segment = new List<PointF>();
                    for (int i = 0; i < samples.Length; i++)
                    {
                        if (!samples[i].HasValue) continue;
                        float x = left + (right - left) * (48 - samples.Length + i) / 47f;
                        bool insideTriangle = triangles.Exists(t => Math.Abs(x - t[0]) < t[1] + 0.5f);
                        if (insideTriangle)
                        {
                            if (segment.Count >= 2) g.DrawLines(trace, segment.ToArray());
                            segment.Clear();
                            continue;
                        }
                        segment.Add(new PointF(x, baseY));
                    }
                    if (segment.Count >= 2) g.DrawLines(trace, segment.ToArray());

                    // Triângulo vazado: só o contorno sobe da linha do chão e volta para ela
                    foreach (var t in triangles)
                        g.DrawLines(trace, new[] { new PointF(t[0] - t[1], baseY), new PointF(t[0], baseY - t[2]), new PointF(t[0] + t[1], baseY) });
                }
            }
            Y += plotHeight + 10;
        }
    }
}
