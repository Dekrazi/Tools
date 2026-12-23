using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace RepairToolkit
{
    // Result of the read-only "Dashboard data" command: lines of  key <TAB> value  (vol, disk and warn can repeat).
    public class DashData
    {
        public Dictionary<string, string> Values = new Dictionary<string, string>();
        public List<string[]> Volumes = new List<string[]>();     // letter | label | total GB | free GB
        public List<string[]> Disks = new List<string[]>();       // name | size GB | kind | health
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
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : double.NaN;
        }

        public double Num(string key) { return ToNum(Get(key)); }
    }

    public class DashboardView : Panel
    {
        public event Action RefreshRequested;
        public event Action<string> CommandRequested;

        const int KBig = 0, KText = 1, KMuted = 2, KBar = 3, KWarn = 4, KLink = 5, KGap = 6;

        class Line
        {
            public int Kind;
            public string Text = "", Right = "", Cmd;
            public double Value;
            public Color Color, RightColor;
            public Rectangle Rect;
        }

        class Card
        {
            public string Title = "";
            public List<Line> Lines = new List<Line>();
            public Rectangle Rect;
            public int Height
            {
                get
                {
                    int h = 44;
                    foreach (var l in Lines) h += LineHeight(l.Kind);
                    return h + 12;
                }
            }
        }

        static int LineHeight(int kind)
        {
            switch (kind)
            {
                case KBig: return 34;
                case KText: return 24;
                case KMuted: return 20;
                case KBar: return 38;
                case KWarn: return 26;
                case KLink: return 26;
                default: return 8;
            }
        }

        static readonly Font fTitle = new Font("Segoe UI", 20, FontStyle.Bold);
        static readonly Font fCard = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        static readonly Font fBig = new Font("Segoe UI", 13, FontStyle.Bold);
        static readonly Font fText = new Font("Segoe UI", 9.5f);
        static readonly Font fMuted = new Font("Segoe UI", 9);

        Panel head, scroller;
        ThinScroll thin;
        Label title, subtitle, stamp;
        Button refresh;
        Canvas canvas;
        bool loading, failed;

        public DashboardView()
        {
            BackColor = Skin.Bg;
            head = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Skin.Bg };
            title = new Label { Text = Loc.T("Dashboard"), Font = fTitle, ForeColor = Skin.Text, AutoSize = true, Location = new Point(18, 10) };
            subtitle = new Label { Text = Loc.T("Overview of this PC - read-only, nothing is changed"), Font = fMuted, ForeColor = Skin.Muted, AutoSize = true, Location = new Point(21, 52) };
            stamp = new Label { Font = fMuted, ForeColor = Skin.Muted, AutoSize = true, Text = "" };
            refresh = Skin.Button(Loc.T("Refresh"));
            refresh.Margin = new Padding(0);
            refresh.Click += (s, e) => { var h = RefreshRequested; if (h != null) h(); };
            head.Controls.Add(title);
            head.Controls.Add(subtitle);
            head.Controls.Add(stamp);
            head.Controls.Add(refresh);
            head.Resize += (s, e) => PlaceHeader();
            scroller = new Panel { Dock = DockStyle.Fill, BackColor = Skin.Bg };
            canvas = new Canvas(this) { Dock = DockStyle.Fill };
            thin = new ThinScroll { Dock = DockStyle.Right };
            thin.Scrolled += (s, e) => canvas.SetOffset(thin.Value);
            canvas.Resize += (s, e) => canvas.Relayout();
            canvas.MouseWheel += (s, e) => thin.Value = thin.Value - e.Delta / 2;
            scroller.Controls.Add(canvas);
            scroller.Controls.Add(thin);
            Controls.Add(scroller);
            Controls.Add(head);
            PlaceHeader();
            loading = true;
        }

        void PlaceHeader()
        {
            refresh.Location = new Point(Math.Max(20, head.ClientSize.Width - refresh.Width - 18), 20);
            stamp.Location = new Point(Math.Max(20, refresh.Left - stamp.Width - 14), 28);
        }

        public void SetLoading()
        {
            loading = true;
            refresh.Enabled = false;
            stamp.Text = Loc.T("Collecting system information...");
            PlaceHeader();
            canvas.Invalidate();
        }

        public void SetData(DashData d, DateTime when)
        {
            loading = false;
            failed = d == null || (d.Values.Count == 0 && d.Volumes.Count == 0);
            refresh.Enabled = true;
            stamp.Text = failed ? "" : Loc.F("Updated {0}", when.ToString("HH:mm:ss"));
            PlaceHeader();
            canvas.SetCards(failed ? new List<Card>() : BuildCards(d));
        }

        void Raise(string cmd) { var h = CommandRequested; if (h != null && !string.IsNullOrEmpty(cmd)) h(cmd); }

        // ------------------------------------------------------------------ what the cards show
        static string Na(string s) { return string.IsNullOrEmpty(s) ? Loc.T("n/a") : s; }

        static Color LoadColor(double pct) { return pct >= 90 ? Skin.Red : (pct >= 70 ? Skin.Amber : Skin.Ok); }

        static string Uptime(double hours)
        {
            if (double.IsNaN(hours)) return Loc.T("n/a");
            int total = (int)Math.Round(hours * 60);
            int days = total / 1440, h = (total % 1440) / 60, m = total % 60;
            if (days > 0) return Loc.F("{0} d {1} h", days, h);
            return Loc.F("{0} h {1} min", h, m);
        }

        static Line L(int kind, string text, string right = "", double value = 0, Color? color = null, string cmd = null)
        {
            return new Line { Kind = kind, Text = text, Right = right, Value = value, Color = color ?? Skin.Text, RightColor = Skin.Muted, Cmd = cmd };
        }

        List<Card> BuildCards(DashData d)
        {
            var cards = new List<Card>();

            var win = new Card { Title = Loc.T("WINDOWS") };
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

            var cpu = new Card { Title = Loc.T("PROCESSOR") };
            cpu.Lines.Add(L(KBig, Na(d.Get("cpu.name"))));
            cpu.Lines.Add(L(KMuted, Loc.F("{0} cores / {1} threads", Na(d.Get("cpu.cores")), Na(d.Get("cpu.threads"))) + "  \u2022  " + Na(d.Get("cpu.mhz")) + " MHz"));
            cpu.Lines.Add(L(KGap, ""));
            double load = d.Num("cpu.load");
            cpu.Lines.Add(double.IsNaN(load) ? L(KText, Loc.T("Load"), Loc.T("n/a")) : L(KBar, Loc.T("Load"), Math.Round(load) + "%", load / 100.0, LoadColor(load)));
            cards.Add(cpu);

            var ram = new Card { Title = Loc.T("MEMORY") };
            double total = d.Num("ram.total"), used = d.Num("ram.used");
            if (double.IsNaN(total) || double.IsNaN(used)) ram.Lines.Add(L(KBig, Loc.T("n/a")));
            else
            {
                double pct = total > 0 ? used / total * 100.0 : 0;
                ram.Lines.Add(L(KBig, used.ToString("0.0", CultureInfo.CurrentCulture) + " / " + total.ToString("0.0", CultureInfo.CurrentCulture) + " GB"));
                ram.Lines.Add(L(KBar, Loc.T("In use"), Math.Round(pct) + "%", pct / 100.0, LoadColor(pct)));
            }
            string mods = d.Get("ram.modules");
            if (mods.Length > 0) ram.Lines.Add(L(KMuted, Loc.F("{0} of {1} slots", mods, Na(d.Get("ram.slots"))) + (d.Get("ram.type").Length > 0 ? "  \u2022  " + d.Get("ram.type") : "")));
            cards.Add(ram);

            var rb = new Card { Title = Loc.T("RESTART") };
            bool pending = d.Get("reboot") == "1";
            rb.Lines.Add(L(KBig, pending ? Loc.T("Restart pending") : Loc.T("No restart pending"), "", 0, pending ? Skin.Amber : Skin.Ok));
            if (pending && d.Get("reboot.why").Length > 0) rb.Lines.Add(L(KMuted, d.Get("reboot.why")));
            cards.Add(rb);

            var disk = new Card { Title = Loc.T("STORAGE") };
            foreach (var v in d.Volumes)
            {
                if (v.Length < 4) continue;
                double size = DashData.ToNum(v[2]), free = DashData.ToNum(v[3]);
                if (double.IsNaN(size) || size <= 0 || double.IsNaN(free)) continue;
                double freePct = free / size * 100.0;
                Color c = freePct < 10 ? Skin.Red : (freePct < 20 ? Skin.Amber : Skin.Ok);
                string name = v[0] + (v[1].Length > 0 ? "  " + v[1] : "");
                disk.Lines.Add(L(KBar, name, Loc.F("{0} GB free of {1} GB", Math.Round(free), Math.Round(size)), (size - free) / size, c));
            }
            if (d.Disks.Count > 0) disk.Lines.Add(L(KGap, ""));
            foreach (var k in d.Disks)
            {
                if (k.Length < 4) continue;
                var line = L(KText, k[0] + "  (" + k[2] + ", " + k[1] + " GB)", k[3]);
                line.RightColor = string.Equals(k[3], "Healthy", StringComparison.OrdinalIgnoreCase) ? Skin.Ok : Skin.Red;
                disk.Lines.Add(line);
            }
            if (disk.Lines.Count == 0) disk.Lines.Add(L(KBig, Loc.T("n/a")));
            cards.Add(disk);

            var warn = new Card { Title = Loc.T("HARDWARE WARNINGS") };
            foreach (var w in d.Warnings)
            {
                if (w.Length < 2) continue;
                Color c = w[0] == "red" ? Skin.Red : (w[0] == "amber" ? Skin.Amber : Skin.Blue);
                warn.Lines.Add(L(KWarn, w[1], "", 0, c, w.Length > 2 && w[2].Length > 0 ? w[2] : null));
            }
            if (warn.Lines.Count == 0) warn.Lines.Add(L(KBig, Loc.T("No hardware warnings found"), "", 0, Skin.Ok));
            cards.Add(warn);

            var go = new Card { Title = Loc.T("SHORTCUTS") };
            foreach (string t in new string[] { "Hardware inventory (what this PC has)", "PC overview (one screen)", "Full system report", "Last 20 system errors" })
                go.Lines.Add(L(KLink, t, "", 0, Skin.Accent, t));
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
                int track = Height - 4;
                int h = Math.Max(30, track * page / max);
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
            int totalHeight = 200, offset;

            public Canvas(DashboardView owner)
            {
                this.owner = owner;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = Skin.Bg;
            }

            public void SetCards(List<Card> list)
            {
                cards = list;
                offset = 0;
                DoLayout(Width);
            }

            public void Relayout() { DoLayout(Width); }

            public void SetOffset(int value) { offset = value; Invalidate(); }

            public void DoLayout(int width)
            {
                if (width < 200) width = 200;
                int margin = 18, gap = 16;
                int cols = width >= 1180 ? 3 : (width >= 760 ? 2 : 1);
                int cardWidth = (width - 2 * margin - gap * (cols - 1)) / cols;
                int[] y = new int[cols];
                for (int i = 0; i < cols; i++) y[i] = 4;
                foreach (var card in cards)
                {
                    int col = 0;
                    for (int i = 1; i < cols; i++) if (y[i] < y[col]) col = i;
                    card.Rect = new Rectangle(margin + col * (cardWidth + gap), y[col], cardWidth, card.Height);
                    int ly = card.Rect.Y + 44;
                    foreach (var line in card.Lines)
                    {
                        line.Rect = new Rectangle(card.Rect.X + 14, ly, card.Rect.Width - 28, LineHeight(line.Kind));
                        ly += LineHeight(line.Kind);
                    }
                    y[col] += card.Height + gap;
                }
                int max = 0;
                foreach (int v in y) if (v > max) max = v;
                totalHeight = max + margin;
                owner.thin.Configure(totalHeight, Height);
                offset = owner.thin.Value;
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
                Cursor = HitLine(e.Location) != null ? Cursors.Hand : Cursors.Default;
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                var line = HitLine(e.Location);
                if (line != null && e.Button == MouseButtons.Left) owner.Raise(line.Cmd);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(0, -offset);
                if (cards.Count == 0)
                {
                    string msg = owner.loading ? Loc.T("Collecting system information...") : Loc.T("Could not collect system information. Press Refresh to try again.");
                    TextRenderer.DrawText(g, msg, fMuted, new Rectangle(0, 40, Width, 40), Skin.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    return;
                }
                var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                foreach (var card in cards)
                {
                    using (var path = InfoStrip.Round(card.Rect, 8))
                    {
                        using (var fill = new SolidBrush(Skin.Panel)) g.FillPath(fill, path);
                        using (var pen = new Pen(Skin.Line)) g.DrawPath(pen, path);
                    }
                    TextRenderer.DrawText(g, card.Title, fCard, new Rectangle(card.Rect.X + 14, card.Rect.Y + 12, card.Rect.Width - 28, 20), Skin.Accent, flags);
                    foreach (var line in card.Lines) DrawLine(g, line, flags);
                }
            }

            void DrawLine(Graphics g, Line line, TextFormatFlags flags)
            {
                var r = line.Rect;
                switch (line.Kind)
                {
                    case KBig:
                        TextRenderer.DrawText(g, line.Text, fBig, r, line.Color, flags);
                        break;
                    case KText:
                    {
                        int rightWidth = line.Right.Length > 0 ? TextRenderer.MeasureText(g, line.Right, fText).Width + 6 : 0;
                        TextRenderer.DrawText(g, line.Text, fText, new Rectangle(r.X, r.Y, r.Width - rightWidth, r.Height), Skin.Text, flags);
                        if (rightWidth > 0) TextRenderer.DrawText(g, line.Right, fText, new Rectangle(r.Right - rightWidth, r.Y, rightWidth, r.Height), line.RightColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        break;
                    }
                    case KMuted:
                        TextRenderer.DrawText(g, line.Text, fMuted, r, Skin.Muted, flags);
                        break;
                    case KBar:
                    {
                        int rightWidth = line.Right.Length > 0 ? TextRenderer.MeasureText(g, line.Right, fMuted).Width + 6 : 0;
                        TextRenderer.DrawText(g, line.Text, fText, new Rectangle(r.X, r.Y, r.Width - rightWidth, 20), Skin.Text, flags);
                        if (rightWidth > 0) TextRenderer.DrawText(g, line.Right, fMuted, new Rectangle(r.Right - rightWidth, r.Y, rightWidth, 20), Skin.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        var track = new Rectangle(r.X, r.Y + 24, r.Width, 8);
                        using (var path = InfoStrip.Round(track, 4)) using (var brush = new SolidBrush(Skin.Mix(Skin.Panel, Skin.Line, 0.9))) g.FillPath(brush, path);
                        double v = Math.Max(0, Math.Min(1, line.Value));
                        int fillWidth = (int)(track.Width * v);
                        if (fillWidth >= 8)
                            using (var path = InfoStrip.Round(new Rectangle(track.X, track.Y, fillWidth, track.Height), 4)) using (var brush = new SolidBrush(line.Color)) g.FillPath(brush, path);
                        else if (fillWidth > 0)
                            using (var brush = new SolidBrush(line.Color)) g.FillRectangle(brush, track.X, track.Y, fillWidth, track.Height);
                        break;
                    }
                    case KWarn:
                    {
                        using (var brush = new SolidBrush(line.Color)) g.FillEllipse(brush, r.X, r.Y + (r.Height - 8) / 2, 8, 8);
                        int arrow = line.Cmd != null ? 20 : 0;
                        TextRenderer.DrawText(g, line.Text, fText, new Rectangle(r.X + 16, r.Y, r.Width - 16 - arrow, r.Height), Skin.Text, flags);
                        if (arrow > 0) TextRenderer.DrawText(g, "\u203A", fBig, new Rectangle(r.Right - arrow, r.Y, arrow, r.Height), Skin.Accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        break;
                    }
                    case KLink:
                        TextRenderer.DrawText(g, "\u203A  " + line.Text, fText, r, Skin.Accent, flags);
                        break;
                }
            }
        }
    }
}
