using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
namespace RepairToolkit
{
    // ======================================================================================
    //  Shared look: dark terminal-green palette
    // ======================================================================================
    // WinForms' native disabled Flat button text can be nearly black on a dark theme.
    // Keep disabled controls recognizable without giving them the active accent color.
    public sealed class ThemedButton : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Enabled || FlatStyle != FlatStyle.Flat) { base.OnPaint(e); return; }
            e.Graphics.Clear(BackColor);
            if (FlatAppearance.BorderSize > 0 && Width > 1 && Height > 1)
                using (var pen = new Pen(FlatAppearance.BorderColor))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            var rect = new Rectangle(Padding.Left, Padding.Top,
                Math.Max(0, Width - Padding.Horizontal), Math.Max(0, Height - Padding.Vertical));
            TextRenderer.DrawText(e.Graphics, Text, Font, rect,
                Skin.ReadableText(Skin.Muted, BackColor, Skin.Text),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }
    public class BufferedListView : ListView
    {
        const int WmPaint = 0x000F, LvmGetHeader = 0x101F, LvmGetItemCount = 0x1004, LvmGetItemRect = 0x100E;
        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);
        [DllImport("user32.dll", EntryPoint = "SendMessageW")] static extern IntPtr GetNativeItemRect(IntPtr hWnd, int msg, IntPtr wParam, ref NativeRect rect);

        public BufferedListView() { DoubleBuffered = true; GridLines = false; }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            // The native themed list can leave vertical separators beneath the last row.
            // Cover only the empty client area, never headers, rows or scrollbars.
            if (m.Msg != WmPaint || View != View.Details || !IsHandleCreated || IsDisposed) return;
            var area = ClientRectangle;
            int bottom = 0;
            // During a rapid search/filter refresh WinForms can have a managed count
            // that does not match the native list yet. GetItemRect throws in that window.
            // Query the live native count/rectangle and skip the cosmetic overlay if
            // the list is mutating. Never paint across a possibly live row.
            int managedCount = Items.Count;
            int nativeCount = SendMessage(Handle, LvmGetItemCount, IntPtr.Zero, IntPtr.Zero).ToInt32();
            if (nativeCount != managedCount) return;
            if (nativeCount > 0)
            {
                NativeRect item = new NativeRect(); // LVIR_BOUNDS = 0
                if (GetNativeItemRect(Handle, LvmGetItemRect, new IntPtr(nativeCount - 1), ref item) == IntPtr.Zero) return;
                bottom = item.Bottom;
            }
            else
            {
                NativeRect header;
                IntPtr handle = SendMessage(Handle, LvmGetHeader, IntPtr.Zero, IntPtr.Zero);
                if (handle == IntPtr.Zero || !GetWindowRect(handle, out header)) return;
                bottom = PointToClient(new Point(header.Right, header.Bottom)).Y;
            }
            if (SendMessage(Handle, LvmGetItemCount, IntPtr.Zero, IntPtr.Zero).ToInt32() != nativeCount) return;
            bottom = Math.Max(area.Top, bottom);
            if (bottom < area.Bottom)
                using (var g = Graphics.FromHwnd(Handle))
                using (var bg = new SolidBrush(BackColor)) g.FillRectangle(bg, area.Left, bottom, area.Width, area.Bottom - bottom);
        }
    }

    // Native tree double buffering plus buffered owner drawing; supported on Windows 10/11.
    public class BufferedTreeView : TreeView
    {
        const int TVM_SETEXTENDEDSTYLE = 0x112C;
        const int TVS_EX_DOUBLEBUFFER = 0x0004;
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public BufferedTreeView()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SendMessage(Handle, TVM_SETEXTENDEDSTYLE, new IntPtr(TVS_EX_DOUBLEBUFFER), new IntPtr(TVS_EX_DOUBLEBUFFER));
        }
    }

    public class Theme
    {
        public string Id, Name, NamePl;
        public Color Accent, Bg, Surface, Panel, Line, Hover, Sel, Text, Muted, ConsoleBg, AccentDim, AccentBg, RowAlt;
        public Color Ok, Blue, Amber, Red;
        public bool IsLight;
        public string Label { get { return Loc.Pl ? NamePl : Name; } }
    }

    public static class Skin
    {
        public static Color Bg, Surface, Panel, Line, Hover, Sel, Text, Muted, Accent, AccentDim, AccentBg, RowAlt, ConsoleBg;

        // Semantic meanings stay constant; light surfaces require darker ink.
        public static Color Ok, Blue, Amber, Red;
        public static bool IsLight { get { return Current.IsLight; } }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // Some WinForms controls inherit SystemColors.WindowText (black) rather than
        // Color.Empty. Resolve owner-drawn text against its actual background.
        static double Linear(int value)
        {
            double c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        static double Luminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        public static double Contrast(Color a, Color b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        public static Color ReadableText(Color preferred, Color background, Color fallback)
        {
            if (preferred.IsEmpty || preferred.ToArgb() == SystemColors.WindowText.ToArgb() || preferred.ToArgb() == SystemColors.ControlText.ToArgb())
                preferred = fallback;
            if (Contrast(preferred, background) >= 4.5) return preferred;
            Color target = Contrast(Color.White, background) >= Contrast(Color.Black, background) ? Color.White : Color.Black;
            for (int i = 1; i <= 20; i++)
            {
                Color adjusted = Mix(preferred, target, i / 20.0);
                if (Contrast(adjusted, background) >= 4.5) return adjusted;
            }
            return target;
        }

        // Headless palette regression test; no operating-system or hardware operations.
        public static int ContrastSelfTest()
        {
            Theme original = Current;
            try
            {
                foreach (Theme theme in Themes)
                {
                    Apply(theme);
                    foreach (Color background in new[] { Bg, Panel, Hover, Sel, Surface, AccentBg, ConsoleBg })
                        foreach (Color requested in new[] { Color.Empty, Color.Black, SystemColors.WindowText, Text, Muted, Accent, Ok, Blue, Amber, Red })
                        {
                            Color actual = ReadableText(requested, background, Text);
                            if (Contrast(actual, background) < 4.5 || (!IsLight && actual.ToArgb() == Color.Black.ToArgb())) return 1;
                        }
                    foreach (Color background in new[] { Bg, Surface, Panel, Hover, Sel, AccentBg, ConsoleBg })
                        foreach (Color ink in new[] { Text, Muted, Accent, Ok, Blue, Amber, Red })
                            if (Contrast(ink, background) < 4.5 && IsLight) return 3;
                    if (Contrast(Bg, Accent) < 4.5) return 4;
                    if (IsLight != (Luminance(Bg) > 0.5)) return 5;
                    foreach (Color dot in new[] { Ok, Blue, Amber, Red })
                    {
                        Color pill = Mix(Panel, dot, 0.10);
                        if (Contrast(ReadableText(dot, pill, Text), pill) < 4.5) return 2;
                    }
                }
                return 0;
            }
            finally { Apply(original); }
        }

        // Preserve the five original dark technical palettes.
        static Theme MakeTheme(string id, string name, string namePl, Color accent)
        {
            Color bg = Color.FromArgb(14, 19, 22), surface = Color.FromArgb(18, 24, 27), panel = Color.FromArgb(23, 30, 34);
            return new Theme
            {
                Id = id, Name = name, NamePl = namePl, Accent = accent, Bg = bg, Surface = surface, Panel = panel,
                Line = Color.FromArgb(38, 49, 55), Hover = Mix(panel, accent, 0.06), Sel = Mix(panel, accent, 0.14),
                Text = Color.FromArgb(224, 231, 234), Muted = Color.FromArgb(165, 178, 184), ConsoleBg = Color.FromArgb(11, 14, 16),
                Ok = Color.FromArgb(74, 222, 128), Blue = Color.FromArgb(110, 170, 255),
                Amber = Color.FromArgb(245, 166, 35), Red = Color.FromArgb(255, 99, 99),
                AccentDim = Mix(bg, accent, 0.5), AccentBg = Mix(surface, accent, 0.08), RowAlt = Mix(panel, bg, 0.25)
            };
        }

        static Theme MakeLightTheme()
        {
            Color bg = Color.FromArgb(239, 243, 246), surface = Color.FromArgb(231, 237, 241),
                panel = Color.FromArgb(255, 255, 255), accent = Color.FromArgb(0, 84, 105);
            return new Theme
            {
                Id = "light", Name = "Light", NamePl = "Jasny", IsLight = true,
                Accent = accent, Bg = bg, Surface = surface, Panel = panel,
                Line = Color.FromArgb(190, 202, 212), Hover = Mix(panel, accent, 0.06), Sel = Mix(panel, accent, 0.14),
                Text = Color.FromArgb(23, 44, 55), Muted = Color.FromArgb(56, 76, 91),
                ConsoleBg = Color.FromArgb(249, 251, 252), AccentDim = Mix(bg, accent, 0.5),
                AccentBg = Mix(surface, accent, 0.08), RowAlt = Mix(panel, bg, 0.25),
                Ok = Color.FromArgb(18, 91, 47), Blue = Color.FromArgb(24, 67, 144),
                Amber = Color.FromArgb(112, 67, 0), Red = Color.FromArgb(150, 30, 43)
            };
        }

        public static readonly Theme[] Themes = new Theme[]
        {
            MakeTheme("green", "Green", "Zielony", Color.FromArgb(66, 230, 130)),
            MakeTheme("magenta", "Magenta", "Magenta", Color.FromArgb(255, 95, 230)),
            MakeTheme("cyan", "Cyan", "Cyjan", Color.FromArgb(64, 223, 255)),
            MakeTheme("red", "Red", "Czerwony", Color.FromArgb(255, 92, 92)),
            MakeTheme("white", "White", "Biały", Color.FromArgb(232, 238, 242)),
            MakeLightTheme()
        };

        public static Theme Current;

        static Skin() { Apply(Themes[2]); }   // cyan

        // Takes effect for windows created afterwards (the app rebuilds its window when the color changes).
        public static void Apply(Theme t)
        {
            Current = t;
            Bg = t.Bg; Surface = t.Surface; Panel = t.Panel; Line = t.Line; Hover = t.Hover; Sel = t.Sel; Text = t.Text; Muted = t.Muted;
            Accent = t.Accent; AccentDim = t.AccentDim; AccentBg = t.AccentBg; RowAlt = t.RowAlt; ConsoleBg = t.ConsoleBg;
            Ok = t.Ok; Blue = t.Blue; Amber = t.Amber; Red = t.Red;
        }

        // primary = filled accent (the main action); accentText = subtle border with an accent label; otherwise a quiet secondary button.
        public static Button Button(string text, bool primary = false, bool accentText = false)
        {
            var b = new ThemedButton
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 32),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = primary ? Accent : Panel,
                ForeColor = primary ? Bg : (accentText ? Accent : Text),
                Font = new Font("Segoe UI", 9, primary ? FontStyle.Bold : FontStyle.Regular),
                Padding = new Padding(10, 2, 10, 2),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 6, 0)
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.MouseOverBackColor = primary ? Mix(Accent, IsLight ? Color.Black : Color.White, 0.12) : Hover;
            b.FlatAppearance.MouseDownBackColor = primary ? Mix(Accent, Color.Black, IsLight ? 0.23 : 0.15) : Sel;
            if (primary)
            {
                b.EnabledChanged += (s, e) =>
                {
                    var x = (Button)s;
                    x.BackColor = x.Enabled ? Accent : Panel;
                    x.ForeColor = x.Enabled ? Bg : Muted;
                    x.FlatAppearance.BorderSize = x.Enabled ? 0 : 1;
                };
            }
            return b;
        }

        public static Control Field(string label, Control control)
        {
            var panel = new System.Windows.Forms.Panel { Width = control.Width + 4, Height = 55, Margin = new Padding(0, 0, 7, 0) };
            var title = Label(label, 8, true);
            title.Dock = DockStyle.Top;
            title.Height = 20;
            title.ForeColor = Muted;
            control.Dock = DockStyle.None;
            control.Location = new Point(0, 23);
            panel.Controls.Add(control);
            panel.Controls.Add(title);
            return panel;
        }

        public static Label Label(string text, int size = 10, bool bold = false)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, ForeColor = Text, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), TextAlign = ContentAlignment.MiddleLeft };
        }

        public static TextBox TextBox(bool multi = false)
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = multi,
                ReadOnly = multi,
                ScrollBars = multi ? ScrollBars.Both : ScrollBars.None,
                WordWrap = false,
                BackColor = Bg,
                ForeColor = Text,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font(multi ? "Consolas" : "Segoe UI", 10)
            };
        }

        // Small shield drawn before commands that need administrator rights.
        static void DrawShield(Graphics g, int x, int y)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var pts = new[] { new Point(x + 6, y), new Point(x + 12, y + 2), new Point(x + 12, y + 7), new Point(x + 6, y + 13), new Point(x, y + 7), new Point(x, y + 2) };
            using (var brush = new SolidBrush(Amber)) g.FillPolygon(brush, pts);
            g.SmoothingMode = old;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        // Asks Windows for the dark scrollbar style on a native control (Windows 10 1809 and later; harmless where it is not available).
        public static void DarkScroll(Control c)
        {
            string style = IsLight ? "Explorer" : "DarkMode_Explorer";
            EventHandler apply = (s, e) => { try { SetWindowTheme(c.Handle, style, null); } catch (Exception) { } };
            c.HandleCreated += apply;
            if (c.IsHandleCreated) apply(c, EventArgs.Empty);
        }

        // Microsoft DWM attributes: exact caption colors are supported on Windows 11
        // build 22000 and later. Unsupported calls leave the native frame intact.
        // https://learn.microsoft.com/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute
        const int DwmDarkMode = 20, DwmBorderColor = 34, DwmCaptionColor = 35, DwmTextColor = 36;
        const int DwmColorDefault = unchecked((int)0xffffffff);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static int CaptionColorRef(Color color) { return color.R | (color.G << 8) | (color.B << 16); }

        static bool TryCaptionAttribute(IntPtr hwnd, int attribute, int value)
        {
            try { return DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int)) == 0; }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }
        }

        public static bool ApplyNativeCaption(Form form, Theme theme, bool active)
        {
            if (form == null || !form.IsHandleCreated || form.IsDisposed) return false;
            IntPtr hwnd = form.Handle;
            // Do not impose custom colors over accessibility system themes.
            if (SystemInformation.HighContrast)
            {
                TryCaptionAttribute(hwnd, DwmDarkMode, 0);
                TryCaptionAttribute(hwnd, DwmCaptionColor, DwmColorDefault);
                TryCaptionAttribute(hwnd, DwmTextColor, DwmColorDefault);
                TryCaptionAttribute(hwnd, DwmBorderColor, DwmColorDefault);
                return false;
            }
            TryCaptionAttribute(hwnd, DwmDarkMode, theme.IsLight ? 0 : 1);
            Color caption = active ? theme.Surface : theme.Bg;
            Color ink = ReadableText(active ? theme.Text : theme.Muted, caption, theme.Text);
            bool backgroundSet = TryCaptionAttribute(hwnd, DwmCaptionColor, CaptionColorRef(caption));
            bool textSet = TryCaptionAttribute(hwnd, DwmTextColor, CaptionColorRef(ink));
            if (!backgroundSet || !textSet)
            {
                // Older Windows: no partially applied mismatched text/background.
                TryCaptionAttribute(hwnd, DwmCaptionColor, DwmColorDefault);
                TryCaptionAttribute(hwnd, DwmTextColor, DwmColorDefault);
                TryCaptionAttribute(hwnd, DwmBorderColor, DwmColorDefault);
                return false;
            }
            TryCaptionAttribute(hwnd, DwmBorderColor, CaptionColorRef(active ? theme.AccentDim : theme.Line));
            return true;
        }

        public static void ThemeCaption(Form form)
        {
            Theme theme = Current; // window rebuild creates a new native HWND
            form.HandleCreated += (s,e) => ApplyNativeCaption(form, theme, false);
            form.Activated += (s,e) => ApplyNativeCaption(form, theme, true);
            form.Deactivate += (s,e) => ApplyNativeCaption(form, theme, false);
            if (form.IsHandleCreated) ApplyNativeCaption(form, theme, form.ContainsFocus);
        }

        public const int RowHeight = 36;

        public static ListView Grid(params string[] columns)
        {
            var list = new BufferedListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, BackColor = Panel, ForeColor = Text, BorderStyle = BorderStyle.None, OwnerDraw = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, Font = new Font("Segoe UI", 10) };
            list.SmallImageList = new ImageList { ImageSize = new Size(1, RowHeight) };
            DarkScroll(list);
            foreach (string title in columns) list.Columns.Add(title, 150);
            var nameFont = new Font("Segoe UI", 10);
            var descFont = new Font("Segoe UI", 8.5f);
            var headFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var hot = new int[] { -1 };
            list.MouseMove += (s, e) =>
            {
                var item = list.GetItemAt(e.X, e.Y);
                int index = item == null ? -1 : item.Index;
                if (index != hot[0])
                {
                    int old = hot[0];
                    hot[0] = index;
                    if (old >= 0 && old < list.Items.Count) list.Invalidate(list.Items[old].Bounds);
                    if (index >= 0) list.Invalidate(list.Items[index].Bounds);
                }
            };
            list.MouseLeave += (s, e) =>
            {
                int old = hot[0]; hot[0] = -1;
                if (old >= 0 && old < list.Items.Count) list.Invalidate(list.Items[old].Bounds);
            };
            list.DrawColumnHeader += (s, e) =>
            {
                using (var brush = new SolidBrush(Surface)) e.Graphics.FillRectangle(brush, e.Bounds);
                using (var pen = new Pen(Line)) e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                var bounds = e.Bounds;
                bounds.X += 14;
                TextRenderer.DrawText(e.Graphics, e.Header.Text.ToUpperInvariant(), headFont, bounds, ReadableText(Muted, Surface, Text), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            list.DrawItem += (s, e) => { };
            list.DrawSubItem += (s, e) =>
            {
                bool sel = e.Item.Selected;
                Color back = sel ? Sel : (e.ItemIndex == hot[0] ? Hover : Panel);
                using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
                using (var pen = new Pen(Mix(Panel, Line, 0.7))) e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                var entry = e.Item.Tag as Entry;
                var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                if (entry != null && e.ColumnIndex == 0)
                {
                    if (sel) using (var bar = new SolidBrush(Accent)) e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 6, 3, e.Bounds.Height - 13);
                    int x = e.Bounds.X + 16;
                    if (entry.Admin) { DrawShield(e.Graphics, x, e.Bounds.Y + (e.Bounds.Height - 13) / 2); x += 18; }
                    Color nameColor = entry.CopyOnly && !sel ? Muted : Text;
                    TextRenderer.DrawText(e.Graphics, e.SubItem.Text, nameFont, new Rectangle(x, e.Bounds.Y, Math.Max(0, e.Bounds.Right - x - 8), e.Bounds.Height), ReadableText(nameColor, back, Text), flags);
                    return;
                }
                var bounds = e.Bounds;
                bounds.X += 14;
                bounds.Width -= 18;
                if (entry != null && e.ColumnIndex == 1)
                {
                    Color dot = ReadableText(e.SubItem.ForeColor, back, Muted);
                    var old = e.Graphics.SmoothingMode;
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    int pillWidth = Math.Min(Math.Max(0, bounds.Width), TextRenderer.MeasureText(e.Graphics, e.SubItem.Text, headFont).Width + 18);
                    if (pillWidth > 18)
                    {
                        var pill = new Rectangle(bounds.X, e.Bounds.Y + (e.Bounds.Height - 22) / 2, pillWidth, 22);
                        using (var path = InfoStrip.Round(pill, 9))
                        using (var brush = new SolidBrush(Mix(Panel, dot, 0.10))) e.Graphics.FillPath(brush, path);
                        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, headFont, pill, ReadableText(dot, Mix(Panel, dot, 0.10), Text), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                    e.Graphics.SmoothingMode = old;
                    return;
                }
                // General-purpose grids (including diagnostics) may have no explicit
                // color on the first subitem. Never let the OS default black leak in.
                Color color = e.ColumnIndex == 0 ? Text : e.SubItem.ForeColor;
                if (entry != null && e.ColumnIndex == 2) color = sel ? Text : Muted;
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, entry != null ? descFont : list.Font, bounds, ReadableText(color, back, Text), flags);
            };
            return list;
        }

        public static bool OpenUrl(Control owner, string value)
        {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || (uri.Scheme != "https" && uri.Scheme != "http")) return false;
            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, Loc.T("Cannot open the page.") + "\n" + ex.Message, Loc.T("Web page"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
        }

        public static void Error(Control owner, Exception ex)
        {
            MessageBox.Show(owner, ex.Message, "Tools", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void SetClipboard(Control owner, string text)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try { Clipboard.SetDataObject(text, true); return; }
                catch (Exception) { System.Threading.Thread.Sleep(80); }
            }
            MessageBox.Show(owner, Loc.T("Could not access the clipboard (another program may be using it)."), Loc.T("Clipboard"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static string OneLine(string s)
        {
            if (s == null) return "";
            string t = s.Replace("\r", " ").Replace("\n", " ");
            return t.Length > 240 ? t.Substring(0, 240) + "..." : t;
        }
    }

    // ======================================================================================
    //  Console tab: live output, stdin, stop, copy, save
    // ======================================================================================
    // Pills (risk, shell, administrator) followed by one line of text; drawn by hand so it can look like a status strip.
    public class InfoStrip : Control
    {
        public class Pill { public string Text; public Color Color; }

        List<Pill> pills = new List<Pill>();
        string detail = "";

        public InfoStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 30;
        }

        public override string Text
        {
            get { return detail; }
            set { detail = value ?? ""; pills.Clear(); Invalidate(); }
        }

        public void Set(IEnumerable<Pill> newPills, string text)
        {
            pills = new List<Pill>(newPills);
            detail = text ?? "";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var brush = new SolidBrush(BackColor)) g.FillRectangle(brush, ClientRectangle);
            int x = 4;
            var old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var font = new Font("Segoe UI", 8, FontStyle.Bold))
            {
                foreach (var pill in pills)
                {
                    string label = pill.Text.ToUpperInvariant();
                    int width = TextRenderer.MeasureText(g, label, font).Width + 8;
                    var rect = new Rectangle(x, (Height - 20) / 2, width, 20);
                    using (var path = Round(rect, 9))
                    {
                        using (var fill = new SolidBrush(Skin.Mix(BackColor, pill.Color, 0.14))) g.FillPath(fill, path);
                        using (var pen = new Pen(Skin.Mix(BackColor, pill.Color, 0.55))) g.DrawPath(pen, path);
                    }
                    TextRenderer.DrawText(g, label, font, rect, Skin.ReadableText(pill.Color, Skin.Mix(BackColor, pill.Color, 0.14), Skin.Text), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    x += width + 6;
                }
            }
            g.SmoothingMode = old;
            TextRenderer.DrawText(g, detail, Font, new Rectangle(x + 4, 0, Math.Max(0, Width - x - 8), Height), Skin.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        public static System.Drawing.Drawing2D.GraphicsPath Round(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // Menus in the colors of the current theme (the standard renderer paints a pale blue highlight over the light text).
    public class ThemedColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Skin.Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Skin.Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Skin.Sel; } }
        public override Color MenuItemPressedGradientBegin { get { return Skin.Sel; } }
        public override Color MenuItemPressedGradientMiddle { get { return Skin.Sel; } }
        public override Color MenuItemPressedGradientEnd { get { return Skin.Sel; } }
        public override Color MenuItemBorder { get { return Skin.Accent; } }
        public override Color MenuBorder { get { return Skin.Line; } }
        public override Color ToolStripDropDownBackground { get { return Skin.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Skin.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Skin.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Skin.Surface; } }
        public override Color SeparatorDark { get { return Skin.Line; } }
        public override Color SeparatorLight { get { return Skin.Surface; } }
    }

    public class ThemedRenderer : ToolStripProfessionalRenderer
    {
        public ThemedRenderer() : base(new ThemedColors()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            Color background = e.Item.Selected && e.Item.Enabled ? Skin.Sel : Skin.Surface;
            Color preferred = !e.Item.Enabled ? Skin.Muted : (e.Item.Selected ? Skin.Accent : e.Item.ForeColor);
            e.TextColor = Skin.ReadableText(preferred, background, Skin.Text);
            base.OnRenderItemText(e);
        }
    }

    public sealed class ConsoleFinding
    {
        public readonly string Id;
        public readonly string Evidence;
        public readonly string[] Followups;
        public readonly bool Attention;
        ConsoleFinding(string id, string evidence, bool attention, params string[] followups)
        { Id = id; Evidence = evidence; Attention = attention; Followups = followups; }
        static string L(string en, string pl) { return GuideCatalog.L(en, pl); }
        public string Message
        {
            get
            {
                switch (Id)
                {
                    case "spooler.stopped": return L("Print Spooler is stopped. This may explain printing problems; it does not identify their cause.", "Bufor wydruku jest zatrzymany. Może to tłumaczyć problem z drukowaniem, ale nie wskazuje jego przyczyny.");
                    case "spooler.running": return L("Print Spooler is running. This does not confirm that the printer works.", "Bufor wydruku działa. Nie potwierdza to sprawności drukarki.");
                    case "devices.errors": return L("The queried devices include reported error codes. Check the listed devices.", "Odczytane urządzenia zgłaszają błędy. Sprawdź wskazane urządzenia.");
                    case "devices.clear": return L("No matching error codes in the queried data. Some devices may be unverified.", "Brak pasujących kodów błędów w odczytanych danych. Część urządzeń może nie być zweryfikowana.");
                    case "reboot.pending": return L("Windows reports pending restart indicators. Queued file renames can be harmless.", "Windows zgłasza oznaki oczekującego restartu. Zmiany nazw plików mogą być nieszkodliwe.");
                    default: return L("No recognized result.", "Brak rozpoznanego wyniku.");
                }
            }
        }
        public static bool Supports(string title)
        { return title == "Print Spooler status" || title == "Devices with errors" || title == "Check for a pending reboot"; }
        public static ConsoleFinding Evaluate(string title, string stdout, int exit, bool failedOrPartial)
        {
            if (exit != 0 || failedOrPartial || string.IsNullOrWhiteSpace(stdout)) return null;
            var lines = stdout.Replace("\0", "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().TrimStart('\uFEFF').Trim()).ToArray();
            if (title == "Print Spooler status")
            {
                var rows = lines.Where(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"^Spooler\s+(Running|Stopped)(\s+\S+)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToArray();
                if (rows.Length != 1) return null;
                bool stopped = System.Text.RegularExpressions.Regex.IsMatch(rows[0], @"^Spooler\s+Stopped(\s|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                return stopped ? new ConsoleFinding("spooler.stopped", rows[0], true, "Restart print spooler", "List queued print jobs") :
                    new ConsoleFinding("spooler.running", rows[0], false, "List queued print jobs", "Printer ports (USB, network, IP)");
            }
            if (title == "Devices with errors")
            {
                bool reported = lines.Any(x => x == "Devices with reported errors:" || x == "Urządzenia ze zgłoszonymi błędami:");
                bool clear = lines.Any(x => x == "No matching device error codes in the queried data." || x == "Brak pasujących kodów błędów urządzeń w odczytanych danych.");
                if (clear == reported) return null;
                if (reported)
                {
                    int header = Array.FindIndex(lines, x => x == "Devices with reported errors:" || x == "Urządzenia ze zgłoszonymi błędami:");
                    bool hasErrorRow = false;
                    foreach (string row in lines.Skip(header + 1))
                    {
                        if (row.StartsWith("Disabled (22)", StringComparison.Ordinal) || row.StartsWith("Urządzenia wyłączone (22)", StringComparison.Ordinal)) break;
                        var m = System.Text.RegularExpressions.Regex.Match(row, @"^.+\s+([1-9]\d*)$");
                        int code;
                        if (m.Success && int.TryParse(m.Groups[1].Value, out code) && code != 22 && code != 45) hasErrorRow = true;
                    }
                    if (!hasErrorRow) return null;
                }
                return new ConsoleFinding(reported ? "devices.errors" : "devices.clear",
                    reported ? L("Reported error codes in raw output", "Zgłoszone kody błędów w surowym wyniku") : L("Queried device data only", "Wyłącznie odczytane dane urządzeń"),
                    reported, "Device Manager");
            }
            if (title == "Check for a pending reboot")
            {
                var row = lines.FirstOrDefault(x => x.StartsWith("Reboot pending: ", StringComparison.Ordinal));
                if (row != null) return new ConsoleFinding("reboot.pending", row.Length > 300 ? row.Substring(0, 300) : row, true, "Open Windows Update");
            }
            return null;
        }
    }

    // The result text has a managed source of truth independent of the native
    // window handle. Rebuilding/laying out controls must not erase the summary.
    public sealed class ResultSummaryControl : Control
    {
        string summary = "";
        public string Summary { get { return summary; } }
        public ResultSummaryControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AccessibleRole = AccessibleRole.StaticText;
        }
        public void SetSummary(string value)
        {
            summary = value ?? "";
            AccessibleName = summary;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextRenderer.DrawText(e.Graphics, summary, Font, ClientRectangle,
                Skin.ReadableText(ForeColor, BackColor, Skin.Text),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Top | TextFormatFlags.Left);
        }
    }

    public class ExecutionPanel : UserControl
    {
        RichTextBox output;
        TextBox input;
        Label title, state;
        ResultSummaryControl resultText;
        Panel resultPanel;
        FlowLayoutPanel followupBar;
        TableLayoutPanel consoleLayout;
        ConsoleFinding result;
        Button send, stop, copyOut, save, clear, runAgain, copyTicket;
        Color lastCol = Skin.Text;
        RunSession session;
        readonly StringBuilder curLine = new StringBuilder();
        int lineStart;
        bool pendingCR, sawOutput;
        string stateBase;
        DateTime runStarted;
        System.Windows.Forms.Timer clock;
        public bool Busy { get; private set; }
        public bool LastRunCompleted { get; private set; }
        public event Action BusyChanged;
        public event Action RunAgainRequested;
        public event Action<string> FollowupRequested;

        public ExecutionPanel()
        {
            Dock = DockStyle.Fill;
            BackColor = Skin.Bg;
            Padding = new Padding(22, 14, 22, 10);
            var layout = consoleLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            Controls.Add(layout);

            title = Skin.Label(Loc.T("Operations console"), 20, true);
            state = Skin.Label(Loc.T("Pick a command in the catalog and press Run."));
            state.ForeColor = Skin.Muted;

            output = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Skin.ConsoleBg,
                ForeColor = Skin.Text,
                Font = new Font("Consolas", 10),
                BorderStyle = BorderStyle.None,
                WordWrap = false,
                DetectUrls = true,
                HideSelection = false,
                ScrollBars = RichTextBoxScrollBars.Both
            };
            Skin.DarkScroll(output);
            output.LinkClicked += (s, e) => Skin.OpenUrl(this, e.LinkText);
            clock = new System.Windows.Forms.Timer { Interval = 1000 };
            clock.Tick += (s, e) =>
            {
                if (!Busy || stateBase == null) return;
                TimeSpan t = DateTime.Now - runStarted;
                state.Text = stateBase + " \u2022 " + ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");
            };
            var menu = new ContextMenuStrip { BackColor = Skin.Surface, ForeColor = Skin.Text, ShowImageMargin = false };
            menu.Items.Add(Loc.T("Copy"), null, delegate { if (output.SelectionLength > 0) output.Copy(); });
            menu.Items.Add(Loc.T("Select all"), null, delegate { output.SelectAll(); });
            output.ContextMenuStrip = menu;
            AppendColored(Loc.T("Command output appears here.") + "\n" + Loc.T("Administrator commands stay in this view too."), Skin.Muted);

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(state, 0, 1);
            resultPanel = new Panel { Dock = DockStyle.Fill, BackColor = Skin.Panel, Padding = new Padding(8), Visible = false, Name = "InterpretedResult" };
            resultText = new ResultSummaryControl { Dock = DockStyle.Fill, ForeColor = Skin.Text, BackColor = Skin.Panel, Font = new Font("Segoe UI", 10) };
            followupBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 37, WrapContents = true, AutoScroll = true };
            resultPanel.Controls.Add(resultText); resultPanel.Controls.Add(followupBar);
            layout.Controls.Add(resultPanel, 0, 2);
            layout.Controls.Add(output, 0, 3);
            resultPanel.Resize += (s,e) => FitResultPanel();

            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), WrapContents = false };
            var bar2 = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0), WrapContents = true };
            input = Skin.TextBox();
            input.Dock = DockStyle.None;
            input.Width = 260;
            input.Margin = new Padding(0, 2, 6, 0);
            input.Enabled = false;
            send = Skin.Button(Loc.T("Send reply"));
            send.Enabled = false;
            stop = Skin.Button(Loc.T("Stop"));
            stop.Enabled = false;
            copyOut = Skin.Button(Loc.T("Copy output"));
            save = Skin.Button(Loc.T("Save result"));
            clear = Skin.Button(Loc.T("Clear"));
            runAgain = Skin.Button(Loc.T("Run again"));
            runAgain.Enabled = false;
            copyTicket = Skin.Button(Loc.T("Copy for ticket"));
            bar.Controls.Add(input);
            bar.Controls.Add(send);
            bar.Controls.Add(stop);
            bar.Controls.Add(runAgain);
            bar2.Controls.Add(copyOut);
            bar2.Controls.Add(copyTicket);
            bar2.Controls.Add(save);
            bar2.Controls.Add(clear);
            bar.Resize += (s,e) => {
                int other = bar.Controls.Cast<Control>().Where(c => c != input).Sum(c => c.Width + c.Margin.Horizontal);
                input.Width = Math.Max(75, Math.Min(260, bar.ClientSize.Width - other - 15));
                bar.WrapContents = bar.ClientSize.Width < other + 90;
                float h = bar.WrapContents ? 80 : 46;
                if (layout.RowStyles[4].Height != h) layout.RowStyles[4].Height = h;
            };
            bar2.Resize += (s, e) => { int total = bar2.Controls.Cast<Control>().Sum(c => c.Width + c.Margin.Horizontal); float h = total > bar2.ClientSize.Width ? 73 : 40; if (layout.RowStyles[5].Height != h) layout.RowStyles[5].Height = h; };
            layout.Controls.Add(bar, 0, 4);
            layout.Controls.Add(bar2, 0, 5);
            var hint = Skin.Label(Loc.T("Replies go to the running command. Choose new commands in the catalog."), 9);
            hint.ForeColor = Skin.Muted;
            layout.Controls.Add(hint, 0, 6);

            send.Click += (s, e) => Send();
            input.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { Send(); e.SuppressKeyPress = true; } };
            stop.Click += (s, e) => StopRun();
            copyOut.Click += (s, e) => { if (output.TextLength > 0) Skin.SetClipboard(this, output.Text); };
            save.Click += (s, e) => Save();
            clear.Click += (s, e) => ClearOutput();
            runAgain.Click += (s, e) => { var h = RunAgainRequested; if (h != null) h(); };
            copyTicket.Click += (s, e) => CopyForTicket();
        }

        void FitResultPanel()
        {
            if (result == null || consoleLayout == null) return;
            int width = Math.Max(120, Math.Max(resultPanel.ClientSize.Width, consoleLayout.ClientSize.Width) - 24);
            int buttons = followupBar.Controls.Cast<Control>().Sum(c => c.Width + c.Margin.Horizontal);
            followupBar.Height = buttons > width ? 72 : 37;
            int textHeight = TextRenderer.MeasureText(ResultText(result), resultText.Font, new Size(width, 2000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 10;
            float needed = Math.Min(190, Math.Max(100, textHeight + followupBar.Height + 20));
            if (consoleLayout.RowStyles[2].Height != needed) consoleLayout.RowStyles[2].Height = needed;
        }

        static string ResultText(ConsoleFinding finding)
        { return finding.Message + "\r\n" + GuideCatalog.L("Evidence: ", "Dowód: ") + finding.Evidence; }

        void SetResult(ConsoleFinding finding)
        {
            // PowerShell stream completion may resume on a worker (especially
            // during a modal/fixture message loop). Creating controls there can
            // bind child HWNDs to a different thread and even erase their text.
            // Marshal the entire summary update to this visible console's owner.
            if (IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                Invoke(new Action<ConsoleFinding>(SetResult), finding);
                return;
            }
            result = finding;
            foreach (Control control in followupBar.Controls.Cast<Control>().ToArray()) control.Dispose();
            followupBar.Controls.Clear();
            if (finding == null)
            {
                resultPanel.Visible = false; consoleLayout.RowStyles[2].Height = 0; resultText.SetSummary("");
                return;
            }
            resultText.SetSummary(ResultText(finding));
            resultText.ForeColor = finding.Attention ? Skin.ReadableText(Skin.Amber, Skin.Panel, Skin.Text) : Skin.Text;
            var titles = Catalog.Load().SelectMany(c => c.Entries).ToDictionary(e => e.Title, e => e.Name);
            foreach (string key in finding.Followups)
            {
                string target = key, label;
                if (!titles.TryGetValue(key, out label)) continue;
                var button = Skin.Button(label, false, true);
                button.Tag = target;
                button.Click += (s,e) => { var h = FollowupRequested; if (h != null && !Busy) h(target); };
                followupBar.Controls.Add(button);
            }
            FitResultPanel();
            resultPanel.Visible = true;
            FitResultPanel();
            resultPanel.PerformLayout();
            resultText.Invalidate();
        }

        // Header + output, ready to paste into a ticket.
        void CopyForTicket()
        {
            if (output.TextLength == 0) return;
            string header = "Computer: " + Environment.MachineName + "   User: " + Environment.UserDomainName + "\\" + Environment.UserName +
                            "   Date: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "   Command: " + title.Text;
            Skin.SetClipboard(this, header + "\r\n" + new string('-', 60) + "\r\n" + output.Text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
            state.Text = Loc.T("Copied with a header for a ticket.");
        }

        // The console text is carried over when the window is rebuilt (language / color change).
        public class ConsoleSnapshot { public string Rtf, Title, State; public bool CanRunAgain; public ConsoleFinding Result; public Theme Palette; }
        readonly Theme consolePalette = Skin.Current;

        public ConsoleSnapshot Snapshot()
        {
            return new ConsoleSnapshot { Rtf = output.Rtf, Title = title.Text, State = state.Text, CanRunAgain = runAgain.Enabled, Result = result, Palette = consolePalette };
        }

        static Color TranslateConsoleColor(Color old, Theme from, Theme to)
        {
            if (old.ToArgb() == from.ConsoleBg.ToArgb()) return to.ConsoleBg;
            Color[] before = { from.Text, from.Muted, from.Ok, from.Blue, from.Amber, from.Red, from.Accent };
            Color[] after = { to.Text, to.Muted, to.Ok, to.Blue, to.Amber, to.Red, to.Accent };
            for (int i = 0; i < before.Length; i++)
                if (old.ToArgb() == before[i].ToArgb() ||
                    old.ToArgb() == Skin.ReadableText(before[i], from.ConsoleBg, from.Text).ToArgb())
                    return Skin.ReadableText(after[i], to.ConsoleBg, to.Text);
            return Skin.ReadableText(old, to.ConsoleBg, to.Text);
        }

        public static string RecolorConsoleRtf(string rtf, Theme from, Theme to)
        {
            if (String.IsNullOrEmpty(rtf) || from == null || from == to) return rtf;
            // Restrict replacement to the RTF color table; never alter output text.
            return System.Text.RegularExpressions.Regex.Replace(rtf, @"\{\\colortbl[^}]*\}", table =>
                System.Text.RegularExpressions.Regex.Replace(table.Value, @"\\red(\d+)\\green(\d+)\\blue(\d+)", color =>
                {
                    Color old = Color.FromArgb(Int32.Parse(color.Groups[1].Value), Int32.Parse(color.Groups[2].Value), Int32.Parse(color.Groups[3].Value));
                    Color next = TranslateConsoleColor(old, from, to);
                    return @"\red" + next.R + @"\green" + next.G + @"\blue" + next.B;
                }), System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        }

        public void Restore(ConsoleSnapshot snap)
        {
            try { output.Rtf = RecolorConsoleRtf(snap.Rtf, snap.Palette, consolePalette); } catch (Exception) { }
            output.BackColor = Skin.ConsoleBg;
            title.Text = snap.Title;
            state.Text = snap.State;
            state.ForeColor = Skin.Muted;
            runAgain.Enabled = snap.CanRunAgain;
            SetResult(snap.Result);
            curLine.Length = 0;
            pendingCR = false;
            lineStart = output.TextLength;
            lastCol = Skin.Text;
            output.SelectionStart = output.TextLength;
            output.ScrollToCaret();
        }

        // Select the next occurrence of the text in the output (wraps around).
        public bool Find(string text)
        {
            if (string.IsNullOrEmpty(text) || output.TextLength == 0) return false;
            int start = output.SelectionStart + output.SelectionLength;
            int i = output.Find(text, start, RichTextBoxFinds.None);
            if (i < 0 && start > 0) i = output.Find(text, 0, RichTextBoxFinds.None);
            if (i < 0) return false;
            output.Select(i, text.Length);
            output.ScrollToCaret();
            return true;
        }

        // ---------- output pane (handles carriage-return progress such as DISM's) ----------
        void Feed(string s) { FeedColor(s, Skin.Text); }

        // stdout is drawn in the normal colour, stderr in red; a half-written line is closed when the colour changes.
        void FeedColor(string s, Color col)
        {
            if (col != lastCol && (curLine.Length > 0 || pendingCR)) FeedCore("\n", lastCol);
            lastCol = col;
            FeedCore(s, col);
        }

        void FeedCore(string s, Color col)
        {
            if (output.TextLength > 4000000)
            {
                output.Select(0, 2000000);
                output.SelectedText = "";
                lineStart = Math.Max(0, output.TextLength - curLine.Length);
            }
            StringBuilder done = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '\0' || ch == '\uFEFF' || ch == '\uFFFD') continue;
                if (!char.IsWhiteSpace(ch)) sawOutput = true;
                if (ch == '\r') { pendingCR = true; continue; }
                if (pendingCR)
                {
                    pendingCR = false;
                    if (ch == '\n')
                    {
                        done.Append(curLine.ToString());
                        done.Append('\n');
                        curLine.Length = 0;
                        continue;
                    }
                    curLine.Length = 0;   // bare CR: the program is redrawing the same line
                }
                if (ch == '\n')
                {
                    done.Append(curLine.ToString());
                    done.Append('\n');
                    curLine.Length = 0;
                }
                else curLine.Append(ch);
            }
            if (lineStart > output.TextLength) lineStart = output.TextLength;
            output.SelectionStart = lineStart;
            output.SelectionLength = output.TextLength - lineStart;
            output.SelectionColor = Skin.ReadableText(col, Skin.ConsoleBg, Skin.Text);
            output.SelectedText = done.ToString() + curLine.ToString();
            lineStart = Math.Max(0, output.TextLength - curLine.Length);
            output.SelectionStart = output.TextLength;
            output.ScrollToCaret();
        }

        void AppendColored(string text, Color col)
        {
            if (curLine.Length > 0 || pendingCR) FeedCore("\n", lastCol);
            lastCol = Skin.Text;
            output.SelectionStart = output.TextLength;
            output.SelectionLength = 0;
            output.SelectionColor = Skin.ReadableText(col, Skin.ConsoleBg, Skin.Text);
            output.AppendText(text);
            output.SelectionColor = Skin.Text;
            lineStart = output.TextLength;
            curLine.Length = 0;
            pendingCR = false;
            output.SelectionStart = output.TextLength;
            output.ScrollToCaret();
        }

        void ClearOutput()
        {
            output.Clear();
            SetResult(null);
            curLine.Length = 0;
            lineStart = 0;
            pendingCR = false;
            lastCol = Skin.Text;
        }

        void Append(string value)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action<string>(Append), value); return; }
            value = value.Replace("\0", "");
            Feed(value);
        }

        void AppendErr(string value)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action<string>(AppendErr), value); return; }
            value = value.Replace("\0", "");
            FeedColor(value, Skin.Red);
        }

        // ---------- running ----------
        public void SetZoom(float factor) { output.ZoomFactor = factor; }

        public async Task Start(Entry e, string code, string param, bool restorePoint, string note)
        {
            if (Busy) throw new InvalidOperationException(Loc.T("Wait for the current operation to finish."));
            sawOutput = false;
            stateBase = null;
            LastRunCompleted = false;
            Busy = true;
            Changed();
            title.Text = e.Name;
            state.Text = (e.Admin && !CommandRunner.IsAdmin()) ? Loc.T("Waiting for administrator approval (UAC)...") : Loc.T("Starting...");
            state.ForeColor = Skin.Amber;
            ClearOutput();
            AppendColored("> " + e.Name + "\n", Skin.Amber);
            if (e.Special != "report") AppendColored(Skin.OneLine(code) + "\n\n", Skin.Muted);
            else AppendColored("\n", Skin.Muted);
            if (restorePoint) AppendColored(Loc.T("A restore point is created first (Restore point first is ON).") + "\n\n", Skin.Muted);
            if ((e.Risk == "caution" || e.Risk == "danger") && e.UndoText.Length > 0) AppendColored(Loc.T("Undo: ") + e.UndoText + "\n\n", Skin.Amber);
            if (note != null) AppendColored(note + "\n\n", Skin.Amber);

            session = new RunSession();
            DateTime started = DateTime.Now;
            StringBuilder evidence = ConsoleFinding.Supports(e.Title) ? new StringBuilder() : null;
            bool incomplete = false, errors = false;
            try
            {
                int exit = await session.Run(e, param, value =>
                {
                    if (evidence != null)
                    {
                        if (evidence.Length + value.Length <= 65536 && !incomplete) evidence.Append(value);
                        else incomplete = true;
                    }
                    Append(value);
                }, value => { if (!string.IsNullOrWhiteSpace(value)) errors = true; AppendErr(value); }, delegate
                {
                    send.Enabled = true;
                    input.Enabled = true;
                    stop.Enabled = true;
                    stateBase = Loc.T("Running") + " \u2022 " + (e.Admin ? Loc.T("administrator") : Loc.T("current user"));
                    runStarted = DateTime.Now;
                    state.Text = stateBase + " \u2022 00:00";
                    clock.Start();
                }, restorePoint);
                double secs = (DateTime.Now - started).TotalSeconds;
                if (session.Stopped)
                {
                    state.Text = Loc.T("Stopped");
                    state.ForeColor = Skin.Amber;
                    AppendColored("\n" + Loc.T("[stopped]") + "\n", Skin.Amber);

                }
                else
                {
                    LastRunCompleted = true;
                    if (evidence != null) SetResult(ConsoleFinding.Evaluate(e.Title, evidence.ToString(), exit, incomplete || errors));
                    clock.Stop();
                    state.Text = Loc.F("Finished \u2022 exit code: {0}", exit);
                    state.ForeColor = exit == 0 ? Skin.Ok : Skin.Red;
                    if (!sawOutput)
                        AppendColored("\n" + (exit == 0 ? Loc.T("(No output - the command finished and found nothing to show.)") : Loc.T("(No output was produced.)")) + "\n", Skin.Amber);
                    if (!sawOutput && exit == 0 && secs < 2.0 && code.Length > 5000)
                        AppendColored(Loc.T("A long command ended without output. Check Windows Security protection history or your antivirus log; security software may have blocked it.") + "\n", Skin.Amber);
                    if (exit != 0)
                        AppendColored(Loc.T("A non-zero exit code usually means the command reported a problem or found nothing - the text above explains why. Some tools also need Administrator rights.") + "\n", Skin.Muted);
                    AppendColored("\n" + Loc.F("[finished - exit code {0}, {1} s]", exit, secs.ToString("0.0")) + "\n", exit == 0 ? Skin.Ok : Skin.Red);
                    if (e.Special == "report") AppendColored(Loc.T("Use \"Save result\" below to keep this report.") + "\n", Skin.Muted);

                }
            }
            catch (Win32Exception ex)
            {
                bool cancelled = ex.NativeErrorCode == 1223;
                state.Text = cancelled ? Loc.T("UAC approval was cancelled.") : Loc.T("Could not start the operation.");
                state.ForeColor = Skin.Amber;
                AppendColored("\n" + ex.Message + "\n", Skin.Red);

            }
            catch (Exception ex)
            {
                state.Text = Loc.T("Operation error");
                state.ForeColor = Skin.Red;
                AppendColored("\n" + ex.Message + "\n", Skin.Red);

            }
            finally
            {
                clock.Stop();
                stateBase = null;
                session.Dispose();
                session = null;
                Busy = false;
                send.Enabled = false;
                input.Enabled = false;
                stop.Enabled = false;
                runAgain.Enabled = true;
                Changed();
            }
        }

        void Changed() { var handler = BusyChanged; if (handler != null) handler(); }

        void StopRun()
        {
            if (session == null) return;
            session.Stop();
            stateBase = null;
            state.Text = Loc.T("Stopping...");
            stop.Enabled = false;
        }

        void Send()
        {
            try
            {
                if (session != null) { session.Send(input.Text); input.Clear(); }
            }
            catch (Exception ex) { Skin.Error(this, ex); }
        }

        void Save()
        {
            if (output.TextLength == 0) { MessageBox.Show(this, Loc.T("There is no output to save yet."), Loc.T("Save"), MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = Loc.T("Text file (*.txt)|*.txt|All files (*.*)|*.*");
                dialog.FileName = "PC_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".txt";
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dialog.FileName, output.Text.Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(true));

                    state.Text = Loc.T("Saved: ") + dialog.FileName;
                }
                catch (Exception ex) { Skin.Error(this, ex); }
            }
        }
    }
}
