using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace RepairToolkit
{
    // Result of the read-only "Dashboard data" command: lines of  key <TAB> value  (vol, disk and warn can repeat).
    public class DashData
    {
        public Dictionary<string, string> Values = new Dictionary<string, string>();
        public List<string[]> Volumes = new List<string[]>();     // letter | label | total GB | free GB
        public List<string[]> Disks = new List<string[]>();       // name | size GB | kind | health | temperature C | wear %
        public List<string[]> Warnings = new List<string[]>();    // severity | text | command title

        public static DashData Parse(string text)
        {
            var d = new DashData();
            if (text == null) return d;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string key = line.Substring(0, tab).Trim();
                string value = line.Substring(tab + 1).Trim();
                if (key == "vol") d.Volumes.Add(value.Split('|'));
                else if (key == "disk") d.Disks.Add(value.Split('|'));
                else if (key == "warn") d.Warnings.Add(value.Split('|'));
                else d.Values[key] = value;
            }
            return d;
        }

        public string Get(string key)
        {
            string v;
            return Values.TryGetValue(key, out v) ? v : "";
        }

        public static double ToNum(string s)
        {
            double v;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !double.IsInfinity(v) ? v : double.NaN;
        }

        public double Num(string key) { return ToNum(Get(key)); }
    }

    public class DashboardView : Panel
    {
        public event Action RefreshRequested;
        public event Action<string> CommandRequested;

        const int KBig = 0, KText = 1, KMuted = 2, KBar = 3, KWarn = 4, KLink = 5, KGap = 6, KSection = 7;
        const int CardFoot = 10;
        static int CardHead { get { return Math.Max(44, TextRenderer.MeasureText("Hg", fCard).Height + 20); } }
        const TextFormatFlags Wrap = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        class Line
        {
            public int Kind;
            public string Text = "", Right = "", Cmd;
            public double Value;
            public Color Color, RightColor;
            public Rectangle Rect;
            public bool Stacked;
            public int RightWidth, LabelHeight, Height;
        }

        class Card
        {
            public string Title = "", Icon = "";
            public List<Line> Lines = new List<Line>();
            public Rectangle Rect;
        }

        // Use the same font and flags for measuring and painting. Long device names,
        // addresses and Polish translations need more than one line at narrow widths.
        static int TextHeight(string value, Font font, int width)
        {
            return TextRenderer.MeasureText(value.Length == 0 ? " " : value, font,
                new Size(Math.Max(1, width), int.MaxValue), Wrap).Height;
        }

        static int MeasureLine(Line line, int width)
        {
            line.Stacked = false;
            line.RightWidth = 0;
            line.LabelHeight = 0;
            if (line.Kind == KGap) return 7;
            if (line.Kind == KText || line.Kind == KBar)
            {
                Font rightFont = line.Kind == KBar ? fMuted : fText;
                int left = TextRenderer.MeasureText(line.Text, fText, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                int right = TextRenderer.MeasureText(line.Right, rightFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                line.Stacked = line.Right.Length > 0 && left + right + 12 > width;
                if (line.Stacked)
                {
                    line.LabelHeight = TextHeight(line.Text, fMuted, width);
                    return line.LabelHeight + TextHeight(line.Right, rightFont, width) + (line.Kind == KBar ? 23 : 10);
                }
                line.RightWidth = line.Right.Length == 0 ? 0 : right + 8;
                line.LabelHeight = Math.Max(TextHeight(line.Text, fText, Math.Max(1, width - line.RightWidth)),
                    line.RightWidth > 0 ? TextHeight(line.Right, rightFont, line.RightWidth) : 0);
                return Math.Max(21, line.LabelHeight + (line.Kind == KBar ? 17 : 6));
            }
            Font font = line.Kind == KBig ? fBig : (line.Kind == KSection ? fSection : (line.Kind == KMuted ? fMuted : fText));
            int reserved = line.Kind == KWarn ? (line.Cmd == null ? 16 : 36) : (line.Kind == KLink ? 20 : 0);
            return Math.Max(line.Kind == KBig ? 27 : 21, TextHeight(line.Text, font, width - reserved) + 8);
        }

        static readonly Font fTitle = new Font("Segoe UI", 20, FontStyle.Bold);
        static readonly Font fCard = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        static readonly Font fSection = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        static readonly Font fBig = new Font("Segoe UI", 13, FontStyle.Bold);
        static readonly Font fText = new Font("Segoe UI", 9.5f);
        static readonly Font fMuted = new Font("Segoe UI", 9);

        Panel head, scroller, quickPanel, overviewPanel, accessPanel;
        FlowLayoutPanel quickChoices;
        ThinScroll thin;
        Label title, subtitle, stamp;
        Button refresh, diagnostic;
        Canvas canvas;
        bool loading, failed;

        public DashboardView()
        {
            BackColor = Skin.Bg;
            head = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Skin.Bg };
            title = new Label { Text = Loc.T("Dashboard"), Font = fTitle, ForeColor = Skin.Text, AutoSize = true, Location = new Point(18, 10) };
            subtitle = new Label { Text = Loc.T("Overview of this PC - read-only, nothing is changed"), Font = fMuted, ForeColor = Skin.Muted, AutoSize = true, Location = new Point(21, 52) };
            stamp = new Label { Font = fMuted, ForeColor = Skin.Muted, AutoSize = true, Text = "" };
            refresh = Skin.Button(Loc.T("Refresh"), false, true);
            refresh.Margin = new Padding(0);
            refresh.Click += (s, e) => { var h = RefreshRequested; if (h != null) h(); };
            head.Controls.Add(title);
            head.Controls.Add(subtitle);
            head.Controls.Add(stamp);
            head.Controls.Add(refresh);
            diagnostic = Skin.Button(Loc.T("Run diagnostics"), true);
            diagnostic.Click += (s,e) => Raise("@diagnostics");
            head.Controls.Add(diagnostic);
            head.Resize += (s, e) => PlaceHeader();
            scroller = new Panel { Dock = DockStyle.Fill, BackColor = Skin.Bg };
            canvas = new Canvas(this) { Dock = DockStyle.Fill };
            thin = new ThinScroll { Dock = DockStyle.Right };
            thin.Scrolled += (s, e) => canvas.SetOffset(thin.Value);
            canvas.Resize += (s, e) => canvas.Relayout();
            canvas.MouseWheel += (s, e) => thin.Value = thin.Value - e.Delta / 2;
            scroller.Controls.Add(canvas);
            scroller.Controls.Add(thin);
            // The symptom picker is independent of the collector and works even when
            // hardware readings are absent. It does not run any test by itself.
            quickPanel = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Skin.Bg, Padding = new Padding(18, 0, 12, 4) };
            var quickTitle = new Label { Text = GuideCatalog.L("TROUBLESHOOT BY SYMPTOM", "DIAGNOSTYKA WEDŁUG OBJAWU"), Dock = DockStyle.Top,
                Height = 25, Font = fCard, ForeColor = Skin.Muted, TextAlign = ContentAlignment.MiddleLeft };
            quickChoices = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Skin.Bg, WrapContents = true, Margin = Padding.Empty };
            foreach (GuidePlan p in GuideCatalog.Plans)
            {
                GuidePlan plan = p;
                var button = Skin.Button(plan.Name, false, true);
                string iconKey = plan.Id == "network" ? "network" : plan.Id == "printer" ? "printers" :
                    plan.Id == "slow" ? "speed" : plan.Id == "updates" ? "update" :
                    plan.Id == "crashes" ? "crash" : "disk";
                Bitmap icon = Icons.ButtonBitmap(iconKey, Skin.Accent);
                button.Image = icon;
                button.ImageAlign = ContentAlignment.MiddleCenter;
                button.TextImageRelation = TextImageRelation.ImageBeforeText;
                button.TextAlign = ContentAlignment.MiddleCenter;
                button.Disposed += (s,e) => icon.Dispose();
                button.Margin = new Padding(0, 0, 6, 6);
                button.Tag = plan.Id;
                button.Click += (s,e) => Raise("@guide:" + plan.Id);
                quickChoices.Controls.Add(button);
            }
            quickPanel.Controls.Add(quickChoices);
            quickPanel.Controls.Add(quickTitle);
            quickPanel.SizeChanged += (s,e) => PlaceQuickChoices();
            overviewPanel = new Panel { Dock = DockStyle.Top, BackColor = Skin.Bg, Padding = new Padding(18, 0, 12, 4), Height = 42 };
            var overviewChoices = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Skin.Bg, WrapContents = true, Margin = Padding.Empty };
            foreach (string command in new[] { "PC overview (one screen)", "Hardware inventory (what this PC has)" })
            {
                string target = command;
                var button = Skin.Button(Loc.T(target), false, true);
                button.Tag = target;
                button.Margin = new Padding(0, 0, 6, 6);
                button.Click += (s,e) => Raise(target);
                overviewChoices.Controls.Add(button);
            }
            overviewPanel.Controls.Add(overviewChoices);
            overviewPanel.SizeChanged += (s,e) =>
            {
                int width = Math.Max(1, overviewPanel.ClientSize.Width - overviewPanel.Padding.Horizontal);
                int needed = 0, row = 0, height = 0, rowHeight = 0;
                foreach (Control c in overviewChoices.Controls)
                {
                    Size size = c.GetPreferredSize(Size.Empty);
                    int span = size.Width + c.Margin.Horizontal;
                    if (row > 0 && row + span > width) { needed += rowHeight; row = 0; rowHeight = 0; }
                    row += span; rowHeight = Math.Max(rowHeight, size.Height + c.Margin.Vertical);
                }
                height = needed + rowHeight + overviewPanel.Padding.Vertical;
                if (height > 0 && overviewPanel.Height != height) overviewPanel.Height = height;
            };
            accessPanel = new Panel { Dock = DockStyle.Top, BackColor = Skin.Bg, Padding = new Padding(18, 0, 12, 4), Height = 42 };
            var accessChoices = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Skin.Bg, WrapContents = true, Margin = Padding.Empty };
            foreach (string command in new[] { "Device Manager", "Open Windows Update", "Flush DNS cache", "Restart graphics driver" })
            {
                string target = command;
                var button = Skin.Button(Loc.T(target), false, true);
                button.Tag = target;
                button.Margin = new Padding(0, 0, 6, 6);
                button.Click += (s,e) => Raise(target);
                accessChoices.Controls.Add(button);
            }
            accessPanel.Controls.Add(accessChoices);
            accessPanel.SizeChanged += (s,e) =>
            {
                int width = Math.Max(1, accessPanel.ClientSize.Width - accessPanel.Padding.Horizontal);
                int needed = 0, row = 0, height = 0, rowHeight = 0;
                foreach (Control c in accessChoices.Controls)
                {
                    Size size = c.GetPreferredSize(Size.Empty);
                    int span = size.Width + c.Margin.Horizontal;
                    if (row > 0 && row + span > width) { needed += rowHeight; row = 0; rowHeight = 0; }
                    row += span; rowHeight = Math.Max(rowHeight, size.Height + c.Margin.Vertical);
                }
                height = needed + rowHeight + accessPanel.Padding.Vertical;
                if (height > 0 && accessPanel.Height != height) accessPanel.Height = height;
            };
            Controls.Add(scroller);
            Controls.Add(accessPanel);
            Controls.Add(quickPanel);
            Controls.Add(overviewPanel);
            Controls.Add(head);
            PlaceQuickChoices();
            PlaceHeader();
            loading = true;
        }

        void PlaceQuickChoices()
        {
            if (quickPanel == null || quickChoices == null) return;
            int width = Math.Max(1, quickPanel.ClientSize.Width - quickPanel.Padding.Horizontal);
            int rows = 1, used = 0, rowHeight = 38;
            foreach (Control c in quickChoices.Controls)
            {
                Size preferred = c.GetPreferredSize(Size.Empty);
                int w = preferred.Width + c.Margin.Horizontal;
                if (used > 0 && used + w > width) { rows++; used = 0; }
                used += w;
                rowHeight = Math.Max(rowHeight, preferred.Height + c.Margin.Vertical);
            }
            int height = 25 + rows * rowHeight + quickPanel.Padding.Vertical;
            if (quickPanel.Height != height) quickPanel.Height = height;
        }

        void PlaceHeader()
        {
            if (diagnostic == null) return;
            int right = Math.Max(20, head.ClientSize.Width - refresh.Width - 18);
            bool narrow = right - diagnostic.Width - 8 < title.Right + 12;
            refresh.Location = new Point(right, narrow ? 78 : 16);
            diagnostic.Location = new Point(Math.Max(18, right - diagnostic.Width - 8), refresh.Top);
            int sx = diagnostic.Left - stamp.Width - 14;
            bool stampBelow = narrow || sx < title.Right + 12;
            stamp.Location = new Point(stampBelow ? 21 : sx, narrow ? 120 : (stampBelow ? 78 : 24));
            head.Height = narrow ? 148 : (stampBelow ? 108 : 84);
        }

        public void SetLoading()
        {
            loading = true;
            refresh.Enabled = false;
            diagnostic.Enabled = false;
            stamp.Text = Loc.T("Collecting system information...");
            PlaceHeader();
            canvas.Invalidate();
        }

        public void SetPartialData(DashData d)
        {
            if (!loading || d == null || !HasReadings(d)) return;
            d.Values["dashboard.incomplete"] = "1";
            d.Values["warn.coverage"] = "partial";
            d.Values["warn.scan"] = "0";
            canvas.SetCards(BuildCards(d));
        }

        static bool HasReadings(DashData d)
        {
            return d != null && (d.Volumes.Count > 0 || d.Disks.Count > 0 || d.Warnings.Count > 0 ||
                d.Values.Keys.Any(k => k != "admin" && k != "dashboard.incomplete" && !k.StartsWith("warn.")));
        }

        public void SetData(DashData d, DateTime when)
        {
            loading = false;
            failed = !HasReadings(d);
            refresh.Enabled = true;
            diagnostic.Enabled = true;
            stamp.Text = failed ? "" : d.Get("dashboard.incomplete") == "1" ? Loc.T("Partial snapshot - refresh to retry") : Loc.F("Updated {0}", when.ToString("HH:mm:ss"));
            PlaceHeader();
            canvas.SetCards(failed ? new List<Card>() : BuildCards(d));
        }

        void Raise(string cmd) { var h = CommandRequested; if (h != null && !string.IsNullOrEmpty(cmd)) h(cmd); }

        // ------------------------------------------------------------------ what the cards show
        static string Na(string s) { return string.IsNullOrWhiteSpace(s) || s.Equals("Unknown", StringComparison.OrdinalIgnoreCase) || s.Equals("n/a", StringComparison.OrdinalIgnoreCase) ? Loc.T("n/a") : s; }

        static bool PercentValid(double pct) { return !double.IsNaN(pct) && pct >= 0 && pct <= 100; }

        // Activity is a snapshot, not a component health diagnosis.
        static Line Percent(string label, double pct)
        {
            return PercentValid(pct) ? L(KBar, label, Math.Round(pct) + "%", pct / 100.0, Skin.Accent)
                : L(KText, label, Loc.T("n/a"));
        }

        static Line Health(string label, string status)
        {
            var value = Na(status);
            var line = L(KText, label, Loc.T(value));
            switch (status.ToUpperInvariant())
            {
                case "OK": case "HEALTHY": line.RightColor = Skin.Ok; break;
                case "WARNING": case "DEGRADED": line.RightColor = Skin.Amber; break;
                case "UNHEALTHY": case "ERROR": line.RightColor = Skin.Red; break;
                default: line.RightColor = Skin.Muted; break;
            }
            return line;
        }

        static string Uptime(double hours)
        {
            if (double.IsNaN(hours) || hours < 0 || hours > int.MaxValue / 60.0) return Loc.T("n/a");
            int total = (int)Math.Round(hours * 60);
            int days = total / 1440, h = (total % 1440) / 60, m = total % 60;
            if (days > 0) return Loc.F("{0} d {1} h", days, h);
            return Loc.F("{0} h {1} min", h, m);
        }

        static Line L(int kind, string text, string right = "", double value = 0, Color? color = null, string cmd = null)
        {
            return new Line { Kind = kind, Text = text, Right = right, Value = value, Color = color ?? Skin.Text, RightColor = Skin.Muted, Cmd = cmd };
        }

        static string Temp(string s)
        {
            double t = DashData.ToNum(s);
            return (double.IsNaN(t) || t <= 0 || t > 120) ? Loc.T("n/a") : t.ToString("0.#", CultureInfo.CurrentCulture) + " \u00B0C";
        }

        static string Pct(string s)
        {
            double p = DashData.ToNum(s);
            return PercentValid(p) ? p.ToString("0.#", CultureInfo.CurrentCulture) + "%" : Loc.T("n/a");
        }

        List<Card> BuildCards(DashData d)
        {
            var cards = new List<Card>();

            var win = new Card { Title = Loc.T("WINDOWS"), Icon = "windows" };
            win.Lines.Add(L(KBig, Na(d.Get("win.caption"))));
            win.Lines.Add(L(KMuted, Na(d.Get("win.version")) + "  \u2022  " + Na(d.Get("win.arch"))));
            win.Lines.Add(L(KGap, ""));
            win.Lines.Add(L(KText, Loc.T("Installed"), Na(d.Get("win.installed"))));
            double up = d.Num("win.uptimehours");
            var upLine = L(KText, Loc.T("Uptime"), Uptime(up));
            if (!double.IsNaN(up) && up > 24 * 30) upLine.RightColor = Skin.Amber;
            win.Lines.Add(upLine);
            win.Lines.Add(L(KText, Loc.T("Computer"), Na(d.Get("pc.name"))));
            cards.Add(win);

            var cpu = new Card { Title = Loc.T("PROCESSOR"), Icon = "cpu" };
            cpu.Lines.Add(L(KBig, Na(d.Get("cpu.name"))));
            cpu.Lines.Add(L(KMuted, Loc.F("{0} cores / {1} threads", Na(d.Get("cpu.cores")), Na(d.Get("cpu.threads"))) + "  \u2022  " + Na(d.Get("cpu.mhz")) + " MHz"));
            cpu.Lines.Add(L(KGap, ""));
            double load = d.Num("cpu.load");
            cpu.Lines.Add(Percent(Loc.T("Load"), load));
            cards.Add(cpu);

            var ram = new Card { Title = Loc.T("MEMORY"), Icon = "memory" };
            double total = d.Num("ram.total"), used = d.Num("ram.used");
            if (double.IsNaN(total) || double.IsNaN(used) || total <= 0 || used < 0 || used > total) ram.Lines.Add(L(KBig, Loc.T("n/a")));
            else
            {
                double pct = total > 0 ? used / total * 100.0 : 0;
                ram.Lines.Add(L(KBig, used.ToString("0.0", CultureInfo.CurrentCulture) + " / " + total.ToString("0.0", CultureInfo.CurrentCulture) + " GB"));
                ram.Lines.Add(Percent(Loc.T("In use"), pct));
            }
            string mods = d.Get("ram.modules");
            if (mods.Length > 0) ram.Lines.Add(L(KMuted, Loc.F("{0} of {1} slots", mods, Na(d.Get("ram.slots"))) + (d.Get("ram.type").Length > 0 ? "  \u2022  " + d.Get("ram.type") : "")));
            cards.Add(ram);

            // Windows-reported status and activity are evidence only. ACPI zones are not CPU core sensors.
            var hw = new Card { Title = Loc.T("HARDWARE HEALTH"), Icon = "cpu" };
            hw.Lines.Add(L(KMuted, Loc.T("Status is Windows-reported; activity is a snapshot.")));
            hw.Lines.Add(L(KSection, "CPU"));
            hw.Lines.Add(Percent(Loc.T("CPU load"), load));
            hw.Lines.Add(Health(Loc.T("CPU status"), d.Get("cpu.health")));
            hw.Lines.Add(L(KText, Loc.T("CPU core temperature"), Temp(d.Get("cpu.temp"))));
            if (string.IsNullOrEmpty(d.Get("cpu.temp"))) hw.Lines.Add(L(KMuted, Loc.T("Windows does not expose a reliable CPU core sensor here.")));
            hw.Lines.Add(L(KText, Loc.T("ACPI thermal zone (not CPU core)"), Temp(d.Get("acpi.temp"))));
            hw.Lines.Add(L(KGap, ""));
            hw.Lines.Add(L(KSection, "GPU"));
            hw.Lines.Add(L(KMuted, Na(d.Get("gpu.name"))));
            hw.Lines.Add(Percent(Loc.T("GPU load (busiest engine)"), d.Num("gpu.util")));
            hw.Lines.Add(Health(Loc.T("GPU status"), d.Get("gpu.health")));
            hw.Lines.Add(L(KText, Loc.T("NVIDIA temperature"), Temp(d.Get("gpu.temp"))));
            hw.Lines.Add(L(KGap, ""));
            hw.Lines.Add(L(KSection, Loc.T("STORAGE")));
            hw.Lines.Add(Percent(Loc.T("Disk activity (busiest disk)"), d.Num("disk.util")));
            bool missing = double.IsNaN(d.Num("cpu.temp")) || double.IsNaN(d.Num("gpu.temp"));
            int physical = 0;
            foreach (var k in d.Disks)
            {
                if (k.Length < 4) continue;
                physical++;
                string dt = k.Length > 4 ? k[4] : "", dw = k.Length > 5 ? k[5] : "";
                if (double.IsNaN(DashData.ToNum(dt)) || !PercentValid(DashData.ToNum(dw))) missing = true;
                hw.Lines.Add(L(KSection, Na(k[0])));
                hw.Lines.Add(L(KMuted, Na(k[2]) + "  \u00B7  " + Na(k[1]) + " GB"));
                hw.Lines.Add(Health(Loc.T("Status"), k[3]));
                hw.Lines.Add(L(KText, Loc.T("Temperature"), Temp(dt)));
                hw.Lines.Add(L(KText, Loc.T("Wear"), Pct(dw)));
            }
            if (physical == 0) { missing = true; hw.Lines.Add(L(KMuted, Loc.T("No physical disk details available"))); }
            if (missing)
            {
                hw.Lines.Add(L(KGap, ""));
                hw.Lines.Add(L(KMuted, Loc.T("Some readings need administrator rights or are not provided by this PC.")));
                if (d.Get("admin") == "0") hw.Lines.Add(L(KLink, Loc.T("Restart as administrator for additional readings"), "", 0, Skin.Accent, "@admin"));
            }
            cards.Add(hw);

            var disk = new Card { Title = Loc.T("STORAGE"), Icon = "disk" };
            foreach (var v in d.Volumes)
            {
                if (v.Length < 4) continue;
                double size = DashData.ToNum(v[2]), free = DashData.ToNum(v[3]);
                if (double.IsNaN(size) || size <= 0 || double.IsNaN(free) || free < 0 || free > size) continue;
                double freePct = free / size * 100.0;
                Color c = freePct < 10 ? Skin.Red : (freePct < 20 ? Skin.Amber : Skin.Ok);
                string name = v[0] + (v[1].Length > 0 ? "  " + v[1] : "");
                disk.Lines.Add(L(KBar, name, Loc.F("{0} GB free of {1} GB", Math.Round(free), Math.Round(size)), (size - free) / size, c));
            }
            if (disk.Lines.Count == 0) disk.Lines.Add(L(KBig, Loc.T("n/a")));
            cards.Add(disk);

            var net = new Card { Title = Loc.T("NETWORK"), Icon = "network" };
            string adapter = d.Get("net.adapter"), netStatus = d.Get("net.status");
            string[] ap = adapter.Split('|');
            net.Lines.Add(L(KBig, netStatus == "Disconnected" ? Loc.T("No active connection") : Na(ap[0]), "", 0,
                netStatus == "Disconnected" ? Skin.Amber : Skin.Text));
            if (ap.Length > 1 && ap[1].Length > 0) net.Lines.Add(L(KMuted, ap[1]));
            var stateLine = L(KText, Loc.T("Connection"), netStatus == "Up" ? Loc.T("Connected")
                : (netStatus == "Disconnected" ? Loc.T("Disconnected") : Loc.T("n/a")));
            stateLine.RightColor = netStatus == "Up" ? Skin.Ok : (netStatus == "Disconnected" ? Skin.Amber : Skin.Muted);
            net.Lines.Add(stateLine);
            net.Lines.Add(L(KText, Loc.T("Link speed"), Na(d.Get("net.speed"))));
            net.Lines.Add(L(KText, Loc.T("Network"), Na(d.Get("net.profile"))));
            net.Lines.Add(L(KText, "IPv4", Na(d.Get("net.ipv4"))));
            net.Lines.Add(L(KText, "IPv6", Na(d.Get("net.ipv6"))));
            net.Lines.Add(L(KText, Loc.T("Gateway"), Na(d.Get("net.gateway"))));
            net.Lines.Add(L(KText, "DNS", Na(d.Get("net.dns"))));
            string inet = d.Get("net.internet");
            var il = L(KText, Loc.T("Internet (Windows)"), inet == "Internet" ? Loc.T("Yes")
                : (inet == "LocalNetwork" ? Loc.T("No (local network only)")
                : (inet == "NoTraffic" ? Loc.T("No traffic")
                : (inet == "Disconnected" ? Loc.T("Disconnected") : Loc.T("n/a")))));
            il.RightColor = inet == "Internet" ? Skin.Ok : (inet == "LocalNetwork" || inet == "NoTraffic" || inet == "Disconnected" ? Skin.Amber : Skin.Muted);
            net.Lines.Add(il);
            net.Lines.Add(L(KGap, ""));
            net.Lines.Add(L(KLink, Loc.T("Latency and packet loss test"), "", 0, Skin.Accent, "Latency and packet loss test (gateway and internet)"));
            net.Lines.Add(L(KLink, Loc.T("IP, gateway and DNS details"), "", 0, Skin.Accent, "IP / gateway / DNS details"));
            cards.Add(net);

            var rb = new Card { Title = Loc.T("RESTART"), Icon = "boot" };
            string restart = d.Get("reboot");
            rb.Lines.Add(L(KBig, restart == "1" ? Loc.T("Restart pending") : (restart == "0" ? Loc.T("No restart pending") : Loc.T("Restart status unavailable")),
                "", 0, restart == "1" ? Skin.Amber : (restart == "0" ? Skin.Ok : Skin.Muted)));
            if (restart == "1" && d.Get("reboot.why").Length > 0) rb.Lines.Add(L(KMuted, d.Get("reboot.why")));
            rb.Lines.Add(L(KLink, Loc.T("Check for a pending reboot"), "", 0, Skin.Accent, "Check for a pending reboot"));
            cards.Add(rb);

            var warn = new Card { Title = Loc.T("NEEDS ATTENTION"), Icon = "events" };
            var findings = DiagnosticEngine.Evaluate(d, d.Get("check.extended") == "1");
            var actionable = findings.FindAll(DiagnosticEngine.Actionable);
            foreach (var f in actionable)
            {
                Color c = f.State == FindingState.Critical ? Skin.Red : (f.State == FindingState.Warning ? Skin.Amber : Skin.Blue);
                warn.Lines.Add(L(KWarn, f.Title, "", 0, c, f.Command ?? "PC overview (one screen)"));
            }
            bool complete = d.Get("warn.scan") == "1" && d.Get("warn.coverage") != "partial" && !findings.Exists(DiagnosticEngine.Unverified);
            if (actionable.Count == 0) warn.Lines.Add(L(KBig, d.Get("dashboard.incomplete") == "1" ? Loc.T("Checks not finished") :
                complete ? Loc.T("No issues detected") : Loc.T("No issues detected in available checks"), "", 0, complete ? Skin.Ok : Skin.Muted));
            if (!complete) warn.Lines.Add(L(KMuted, Loc.T("Some checks were unavailable.")));

            // Surface actionable issues first, without hiding the existing overview cards.
            cards.Remove(warn);
            cards.Remove(win);
            cards.Remove(cpu);
            cards.Remove(ram);
            cards.Remove(hw);
            cards.Remove(net);
            cards.InsertRange(0, new[] { warn, win, cpu, ram, net, hw });

            var go = new Card { Title = Loc.T("SHORTCUTS"), Icon = "quickfix" };
            go.Lines.Add(L(KMuted, Loc.T("Shortcuts select tools; repairs require Run.")));
            foreach (string t in new string[] { "Full system report", "Last 20 system errors", "Restart a network adapter", "Restart print spooler" })
                go.Lines.Add(L(KLink, Loc.T(t), "", 0, Skin.Accent, t));
            cards.Add(go);
            return cards;
        }

        // ------------------------------------------------------------------ a thin scrollbar in the colors of the theme
        class ThinScroll : Control
        {
            public event EventHandler Scrolled;
            int max = 1, page = 1, val;
            bool drag, hover;
            int dragOffset;

            public ThinScroll()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Width = 12;
                BackColor = Skin.Bg;
            }

            int Range { get { return Math.Max(0, max - page); } }

            public int Value
            {
                get { return val; }
                set
                {
                    int v = Math.Max(0, Math.Min(Range, value));
                    if (v == val) return;
                    val = v;
                    Invalidate();
                    var h = Scrolled;
                    if (h != null) h(this, EventArgs.Empty);
                }
            }

            public void Configure(int maximum, int pageSize)
            {
                max = Math.Max(1, maximum);
                page = Math.Max(1, pageSize);
                val = Math.Min(val, Range);
                Invalidate();
            }

            Rectangle Thumb()
            {
                if (Range <= 0) return Rectangle.Empty;
                int track = Math.Max(1, Height - 4);
                int h = Math.Min(track, Math.Max(28, (int)((double)track * page / max)));
                int y = 2 + (int)((track - h) * (double)val / Range);
                return new Rectangle(3, y, Width - 6, h);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                var t = Thumb();
                if (t.IsEmpty) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = InfoStrip.Round(t, 3))
                using (var brush = new SolidBrush(drag || hover ? Skin.AccentDim : Skin.Line)) e.Graphics.FillPath(brush, path);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                var t = Thumb();
                if (t.IsEmpty) return;
                if (t.Contains(e.Location)) { drag = true; dragOffset = e.Y - t.Y; }
                else Value = val + (e.Y < t.Y ? -page : page);
                Invalidate();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                bool over = Thumb().Contains(e.Location);
                if (over != hover) { hover = over; Invalidate(); }
                if (!drag) return;
                int track = Height - 4, h = Thumb().Height;
                int range = Math.Max(1, track - h);
                Value = (int)((e.Y - dragOffset - 2) * (double)Range / range);
            }

            protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (hover) { hover = false; Invalidate(); } }
        }

        // ------------------------------------------------------------------ the drawing surface
        class Canvas : Control
        {
            DashboardView owner;
            List<Card> cards = new List<Card>();
            int offset;
            Line hoverLine;

            public Canvas(DashboardView owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = Skin.Bg;
            }

            public void SetCards(List<Card> list)
            {
                cards = list;
                hoverLine = null;
                DoLayout(Width);
            }

            public void Relayout() { DoLayout(Width); }

            public void SetOffset(int value) { offset = value; hoverLine = null; Cursor = Cursors.Default; Invalidate(); }

            public void DoLayout(int width)
            {
                width = Math.Max(200, width);
                int margin = 18, gap = 12;
                int cols = width >= 1180 ? 3 : (width >= 760 ? 2 : 1);
                int cardWidth = (width - 2 * margin - gap * (cols - 1)) / cols;
                int[] y = new int[cols];
                for (int i = 0; i < cols; i++) y[i] = 4;
                foreach (var card in cards)
                {
                    int col = 0;
                    for (int i = 1; i < cols; i++) if (y[i] < y[col]) col = i;
                    int x = margin + col * (cardWidth + gap), ly = y[col] + CardHead;
                    foreach (var line in card.Lines)
                    {
                        line.Height = MeasureLine(line, cardWidth - 28);
                        line.Rect = new Rectangle(x + 14, ly, cardWidth - 28, line.Height);
                        ly += line.Height;
                    }
                    card.Rect = new Rectangle(x, y[col], cardWidth, ly - y[col] + CardFoot);
                    y[col] = card.Rect.Bottom + gap;
                }
                int max = 0;
                foreach (int v in y) if (v > max) max = v;
                owner.thin.Configure(max + margin, Height);
                offset = owner.thin.Value;
                hoverLine = null;
                Invalidate();
            }

            Line HitLine(Point screen)
            {
                var p = new Point(screen.X, screen.Y + offset);
                foreach (var card in cards)
                    foreach (var line in card.Lines)
                        if (line.Cmd != null && line.Rect.Contains(p)) return line;
                return null;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                Line h = HitLine(e.Location);
                if (h != hoverLine) { hoverLine = h; Invalidate(); }
                Cursor = h != null ? Cursors.Hand : Cursors.Default;
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (hoverLine != null) { hoverLine = null; Invalidate(); }
                Cursor = Cursors.Default;
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                var line = HitLine(e.Location);
                if (line != null && e.Button == MouseButtons.Left) owner.Raise(line.Cmd);
            }

            Rectangle VisibleRect(Rectangle bounds)
            {
                bounds.Offset(0, -offset);
                return bounds;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (cards.Count == 0)
                {
                    string msg = owner.loading ? Loc.T("Collecting system information...") : Loc.T("Could not collect system information. Press Refresh to try again.");
                    TextRenderer.DrawText(g, msg, fMuted, new Rectangle(12, 36, Math.Max(1, Width - 24), 64), Skin.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    return;
                }
                var titleFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                foreach (var card in cards)
                {
                    // TextRenderer does not honor a GDI+ translation by default. Move
                    // all rectangles explicitly, so scrolling text and hit targets agree.
                    Rectangle r = VisibleRect(card.Rect);
                    if (r.Bottom < 0 || r.Top > Height) continue;
                    using (var path = InfoStrip.Round(r, 8))
                    {
                        using (var fill = new SolidBrush(Skin.Panel)) g.FillPath(fill, path);
                        using (var pen = new Pen(Skin.Line)) g.DrawPath(pen, path);
                    }
                    int headHeight = CardHead;
                    var tile = new Rectangle(r.X + 12, r.Y + (headHeight - 25) / 2 - 2, 25, 25);
                    using (var path = InfoStrip.Round(tile, 5))
                    using (var fill = new SolidBrush(Skin.AccentBg)) g.FillPath(fill, path);
                    Icons.Draw(g, card.Icon, tile.X + 4, tile.Y + 4, Skin.Accent);
                    TextRenderer.DrawText(g, card.Title, fCard, new Rectangle(r.X + 43, r.Y + 4, r.Width - 55, headHeight - 12), Skin.Text, titleFlags);
                    using (var pen = new Pen(Skin.Line)) g.DrawLine(pen, r.X + 14, r.Y + headHeight - 6, r.Right - 14, r.Y + headHeight - 6);
                    foreach (var line in card.Lines) DrawLine(g, line);
                }
            }

            void DrawLine(Graphics g, Line line)
            {
                var r = VisibleRect(line.Rect);
                if (r.Bottom < 0 || r.Top > Height || line.Kind == KGap) return;
                if (line == hoverLine)
                {
                    using (var path = InfoStrip.Round(new Rectangle(r.X - 4, r.Y, r.Width + 8, r.Height), 5))
                    using (var fill = new SolidBrush(Skin.Hover)) g.FillPath(fill, path);
                }
                var body = new Rectangle(r.X, r.Y + 3, r.Width, Math.Max(1, r.Height - 6));
                switch (line.Kind)
                {
                    case KBig:
                        TextRenderer.DrawText(g, line.Text, fBig, body, line.Color, Wrap);
                        break;
                    case KSection:
                        TextRenderer.DrawText(g, line.Text, fSection, body, Skin.Text, Wrap);
                        break;
                    case KText:
                    case KBar:
                    {
                        bool bar = line.Kind == KBar;
                        Font rightFont = bar ? fMuted : fText;
                        int footer = bar ? 14 : 0;
                        if (line.Stacked)
                        {
                            TextRenderer.DrawText(g, line.Text, fMuted, new Rectangle(body.X, body.Y, body.Width, line.LabelHeight), Skin.Muted, Wrap);
                            TextRenderer.DrawText(g, line.Right, rightFont, new Rectangle(body.X, body.Y + line.LabelHeight + 2, body.Width, Math.Max(1, body.Height - line.LabelHeight - 2 - footer)), line.RightColor, Wrap);
                        }
                        else
                        {
                            TextRenderer.DrawText(g, line.Text, fText, new Rectangle(body.X, body.Y, Math.Max(1, body.Width - line.RightWidth), line.LabelHeight), Skin.Text, Wrap);
                            if (line.RightWidth > 0) TextRenderer.DrawText(g, line.Right, rightFont, new Rectangle(body.Right - line.RightWidth, body.Y, line.RightWidth, line.LabelHeight),
                                line.RightColor, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                        }
                        if (bar)
                        {
                            var track = new Rectangle(r.X, r.Bottom - 11, r.Width, 6);
                            using (var path = InfoStrip.Round(track, 3)) using (var brush = new SolidBrush(Skin.Line)) g.FillPath(brush, path);
                            int fillWidth = (int)(track.Width * Math.Max(0, Math.Min(1, line.Value)));
                            if (fillWidth >= 6)
                                using (var path = InfoStrip.Round(new Rectangle(track.X, track.Y, fillWidth, track.Height), 3)) using (var brush = new SolidBrush(line.Color)) g.FillPath(brush, path);
                            else if (fillWidth > 0)
                                using (var brush = new SolidBrush(line.Color)) g.FillRectangle(brush, track.X, track.Y, fillWidth, track.Height);
                        }
                        break;
                    }
                    case KMuted:
                        TextRenderer.DrawText(g, line.Text, fMuted, body, Skin.Muted, Wrap);
                        break;
                    case KWarn:
                    {
                        using (var brush = new SolidBrush(line.Color)) g.FillEllipse(brush, r.X + 1, r.Y + 8, 8, 8);
                        int arrow = line.Cmd != null ? 20 : 0;
                        TextRenderer.DrawText(g, line.Text, fText, new Rectangle(body.X + 16, body.Y, body.Width - 16 - arrow, body.Height), Skin.Text, Wrap);
                        if (arrow > 0) DrawArrow(g, r);
                        break;
                    }
                    case KLink:
                        TextRenderer.DrawText(g, line.Text, fText, new Rectangle(body.X, body.Y, body.Width - 20, body.Height), Skin.Accent, Wrap);
                        DrawArrow(g, r);
                        break;
                }
            }

            static void DrawArrow(Graphics g, Rectangle r)
            {
                TextRenderer.DrawText(g, "\u203A", fBig, new Rectangle(r.Right - 18, r.Y, 18, r.Height), Skin.Accent,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}
