using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
[assembly: AssemblyTitle("Tools")]
[assembly: AssemblyVersion("7.4.6.0")]
[assembly: AssemblyDescription("Windows service commands and diagnostic tools")]
namespace RepairToolkit
{
    static class Program
    {
        // Used to rebuild the window (language switch) without losing position and category.
        public static bool Restart;
        public static Rectangle SavedBounds;
        public static FormWindowState SavedState;
        public static string SavedCategory, SavedCatalogCategory;
        public static ExecutionPanel.ConsoleSnapshot SavedConsole;   // console text, last command and tab survive a window rebuild
        public static string SavedLastKey, SavedLastParam;
        public static int SavedTab;
        public static string SavedDash;          // last Dashboard data, so a language or color change does not collect it again
        public static DateTime SavedDashStamp;
        public static List<string> RecentKeys = new List<string>();   // commands run in this session (survives the EN/PL rebuild)
        public static readonly Dictionary<string, GuideSession> GuidedSessions = new Dictionary<string, GuideSession>();

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                if (args.Length == 1 && args[0] == "--selftest-colors") return Skin.ContrastSelfTest();
                if (args.Length == 1 && args[0] == "--selftest-collector") return VerifyCollector();
                if (args.Length == 1 && args[0] == "--selftest-diagnostics") return DiagnosticEngine.SelfTest();
                if (args.Length == 1 && args[0] == "--selftest-guides") return GuideCatalog.SelfTest();
                if (args.Length == 2 && args[0] == "--elevated-run") return CommandRunner.ElevatedHelper(args[1]);
                if (args.Length >= 1 && (args[0] == "--run" || args[0] == "--list")) return Cli.Run(args);   // command-line mode, no window
                Loc.Load();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) =>
                {
                    MessageBox.Show(e.Exception.Message, "Tools");
                };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                do
                {
                    Restart = false;
                    using (var window = new MainWindow())
                    {
                        try { Application.Run(window); }
                        finally { window.ReleaseMenus(); }
                    }
                } while (Restart);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("The application could not start.") + "\n" + ex.Message, "Tools");
                return 1;
            }
        }
        // A safe integration probe for the CI Windows VM, not a customer's machine.
        // Do not log device names, network addresses or raw event records in CI.
        static int VerifyCollector()
        {
            var entry = Catalog.Load().SelectMany(c => c.Entries).FirstOrDefault(e => e.Special == "dashboard");
            if (entry == null) return 1;
            foreach (bool polish in new[] { false, true })
            {
                Loc.Pl = polish;
                string output = CommandRunner.RunHidden(entry, 120000, System.Threading.CancellationToken.None, true);
                if (string.IsNullOrEmpty(output)) return 2;
                var d = DashData.Parse(output);
                if (d.Get("check.extended") != "1" || (d.Get("admin") != "0" && d.Get("admin") != "1")) return 3;
                if (d.Get("win.caption").Length == 0 || !d.Values.ContainsKey("ram.total")) return 4;
                if (DiagnosticEngine.Evaluate(d, true).Count == 0) return 5;
                // A missing event/provider result must have a reason, not silently become zero/healthy.
                foreach (string key in new[] { "check.devices", "check.shutdowns", "check.whea", "check.diskerrors",
                    "check.bugcheck", "check.display", "check.systemerrors", "check.appcrash", "check.memoryrecords",
                    "check.smart", "check.defender", "check.realtime", "check.secureboot", "gpu.temp" })
                {
                    if (double.IsNaN(d.Num(key)) && d.Get("reason." + key).Length == 0) return 6;
                    if (!double.IsNaN(d.Num(key)) && d.Num(key) < 0) return 7;
                }
                if (d.Get("net.status").Length == 0 && d.Get("reason.network").Length == 0) return 8;
                if (d.Get("reboot").Length == 0 && d.Get("reason.reboot").Length == 0) return 9;
                if (d.Get("check.firewall.total").Length == 0 && d.Get("reason.check.firewall").Length == 0) return 10;
            }
            return 0;
        }
    }

    public class MainWindow : Form
    {
        readonly Color bg = Skin.Bg, surface = Skin.Surface, text = Skin.Text, muted = Skin.Muted, accent = Skin.Accent;
        static readonly Font fDetailTitle = new Font("Segoe UI", 13, FontStyle.Bold), fDetailSection = new Font("Segoe UI", 9, FontStyle.Bold);
        static readonly Font fHead = new Font("Segoe UI", 11, FontStyle.Bold), fBold = new Font("Segoe UI", 10, FontStyle.Bold),
            fNorm = new Font("Segoe UI", 10), fMono = new Font("Consolas", 10);
        List<Category> catalog;
        Category current;
        TreeView nav;
        TextBox search;
        ListView list;
        RichTextBox reference;
        Label heading, subtitle, status, lblAdmin, lblVersion;
        InfoStrip info;
        LinkLabel linkAdmin;
        Button copy, open, run, btnEn, btnPl;
        SplitContainer split;
        Panel content, toolbar, listHost, detailPane, gridPane, gridHeader;
        Label[] gridHeaderLabels;
        RichTextBox detailBox;
        Label detailHeading;
        ComboBox purposeFilter;
        bool filtering, rebuildingCatalog;
        bool updating;
        Entry selected;
        WorkspaceTabs workspace;
        ExecutionPanel execution;
        WorkspacePage catalogTab, consoleTab;
        Panel catalogPane;
        readonly Category dashboardCategory = new Category { Id = "dashboard", Title = "Dashboard", TitlePl = "Pulpit" };
        string lastCatalogId = "sysinfo", categoryBeforeSearch;
        DashboardView dashboard;
        Entry dashEntry;
        string lastDashOutput;
        DateTime dashStamp = DateTime.MinValue;
        bool dashBusy, diagnosticOpen;
        System.Threading.CancellationTokenSource dashCancellation;
        GuidedDiagnosticDialog guideDialog;
        bool initializing = true;
        TreeNode hotNode;
        ContextMenuStrip menuQuick, menuRecent, menuTheme, menuShell;
        readonly HashSet<string> collapsedGroups = new HashSet<string> { "Reference", "Workstation" };   // Knowledge Base starts collapsed
        readonly ToolTip tips = new ToolTip { AutoPopDelay = 30000 };
        float zoom = 1f;
        readonly Dictionary<string, Entry> entryByTitle = new Dictionary<string, Entry>();
        readonly List<LinkSpan> links = new List<LinkSpan>();

        class LinkSpan { public int Start, Length; public Entry Target; }
        readonly bool isAdmin = CommandRunner.IsAdmin();
        Entry reportEntry;
        Button btnRp, btnRecent, btnTheme;
        bool restorePointFirst;
        Entry lastEntry;
        string lastParam, lastFind = "";

        public MainWindow()
        {
            ToolStripManager.Renderer = new ThemedRenderer();
            catalog = Catalog.Load();
            reportEntry = catalog.SelectMany(c => c.Entries).FirstOrDefault(x => x.Special == "report");
            dashEntry = catalog.SelectMany(c => c.Entries).FirstOrDefault(x => x.Special == "dashboard");
            catalog.RemoveAll(c => c.Hidden);
            foreach (var c0 in catalog) foreach (var e0 in c0.Entries) if (!entryByTitle.ContainsKey(e0.Title)) entryByTitle[e0.Title] = e0;
            if (reportEntry != null && !entryByTitle.ContainsKey(reportEntry.Title)) entryByTitle[reportEntry.Title] = reportEntry;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Tools";
            Skin.ThemeCaption(this);
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            MinimumSize = new Size(850, 480);
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(1320, work.Width), Math.Min(840, work.Height));
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = bg;
            ForeColor = text;
            Font = new Font("Segoe UI", 10);
            KeyPreview = true;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = bg, Margin = Padding.Empty, Padding = Padding.Empty };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            Controls.Add(root);

            // workspace + pages must exist before the top bar (quick menus) and status bar are wired
            split = new SplitContainer { Dock = DockStyle.Fill, BackColor = Skin.Line, FixedPanel = FixedPanel.Panel1, SplitterWidth = 3 };
            split.Panel1.BackColor = surface;
            split.Panel2.BackColor = bg;
            workspace = new WorkspaceTabs { Dock = DockStyle.Fill };
            split.Panel2.Controls.Add(workspace);
            catalogTab = Page(Loc.T("Tool catalog"));
            consoleTab = Page(Loc.T("Operations console"));
            dashboard = new DashboardView { Dock = DockStyle.Fill };
            dashboard.RefreshRequested += RefreshDashboard;
            dashboard.CommandRequested += OpenCommandFromDashboard;
            catalogTab.Controls.Add(dashboard);
            dashboard.Visible = false;
            workspace.SelectedIndexChanged += (s, e) =>
            {
                if (!initializing && workspace.SelectedTab == catalogTab && current == dashboardCategory && (DateTime.Now - dashStamp).TotalSeconds > 120) StartDashboard();
            };
            execution = new ExecutionPanel();
            execution.RunAgainRequested += RunAgain;
            execution.FollowupRequested += OpenCommandFromDashboard;
            consoleTab.Controls.Add(execution);

            root.Controls.Add(BuildTopBar(), 0, 0);
            root.Controls.Add(split, 0, 1);
            root.Controls.Add(BuildStatusBar(), 0, 2);

            BuildNavTree();
            BuildCatalogTab();

            execution.BusyChanged += () =>
            {
                run.Enabled = selected != null && CanRun(selected);
                status.Text = execution.Busy ? Loc.T("OPERATION RUNNING \u2022 Output is in the Operations console tab.") : Loc.T("READY \u2022 Operation finished.");
                consoleTab.Text = Loc.T("Operations console") + (execution.Busy ? "  \u25CF" : "");
                workspace.Invalidate(true);
                if (!execution.Busy) FlashTaskbar();
            };

            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.F)
                {
                    if (workspace.SelectedTab == consoleTab) FindInConsole(true); else { search.Focus(); search.SelectAll(); }
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.F3 && workspace.SelectedTab == consoleTab) { FindInConsole(false); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.F5) { RunAgain(); e.SuppressKeyPress = true; }
                else if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D3)
                {
                    if (e.KeyCode == Keys.D1) GoToCategory("dashboard");
                    else if (e.KeyCode == Keys.D2)
                    {
                        if (current == null || current == dashboardCategory) GoToCategory(lastCatalogId);
                        else workspace.SelectedTab = catalogTab;
                    }
                    else workspace.SelectedTab = consoleTab;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.F1) { GoToCategory("help"); e.SuppressKeyPress = true; }
                else if (e.Control && (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add)) { Zoom(0.1f, false); e.SuppressKeyPress = true; }
                else if (e.Control && (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract)) { Zoom(-0.1f, false); e.SuppressKeyPress = true; }
                else if (e.Control && (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0)) { Zoom(0f, true); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Escape) { search.Clear(); e.SuppressKeyPress = true; }
            };
            Shown += (s, e) =>
            {
                FitStatusBar();
                FitToScreen();
                try
                {
                    float k = Math.Max(1f, CurrentAutoScaleDimensions.Width / 96f);
                    split.SplitterDistance = Math.Max(148, Math.Min((int)(250 * k), split.ClientSize.Width / 4));
                }
                catch (Exception) { }
                lastCatalogId = Program.SavedCatalogCategory ?? "sysinfo";
                BuildNav("");
                RestoreSession();
                initializing = false;
                if (current == dashboardCategory && workspace.SelectedTab == catalogTab) StartDashboard();
            };
            FormClosed += (s, e) => { if (dashCancellation != null) dashCancellation.Cancel(); };
            FormClosing += (s, e) =>
            {
                if (execution.Busy && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    workspace.SelectedTab = consoleTab;
                    status.Text = Loc.T("An operation is still running. Stop it or wait for it to finish before closing.");
                }
            };
        }

        // Restores the window position after a language switch (done after DPI scaling, so it never grows) and keeps it on screen.
        void FitToScreen()
        {
            try
            {
                var wa = Screen.FromControl(this).WorkingArea;
                MinimumSize = new Size(Math.Min(MinimumSize.Width, wa.Width), Math.Min(MinimumSize.Height, wa.Height));
                if (Program.SavedBounds.Width > 0)
                {
                    Bounds = Program.SavedBounds;
                    if (Program.SavedState == FormWindowState.Maximized) WindowState = FormWindowState.Maximized;
                }
                if (WindowState != FormWindowState.Normal) return;
                int w = Math.Min(Width, wa.Width), h = Math.Min(Height, wa.Height);
                int x = Math.Max(wa.Left, Math.Min(Left, wa.Right - w)), y = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - h));
                Bounds = new Rectangle(x, y, w, h);
            }
            catch (Exception) { }
        }

        // ---- Dashboard: the overview that opens first (data comes from the hidden read-only "Dashboard data" command)
        void StartDashboard()
        {
            if (Program.SavedDash != null && (DateTime.Now - Program.SavedDashStamp).TotalSeconds < 120)
            {
                lastDashOutput = Program.SavedDash;
                dashStamp = Program.SavedDashStamp;
                dashboard.SetData(DashData.Parse(lastDashOutput), dashStamp);
                return;
            }
            RefreshDashboard();
        }

        async void RefreshDashboard()
        {
            if (dashEntry == null || dashBusy || diagnosticOpen) return;
            dashBusy = true;
            dashboard.SetLoading();
            var cancellation = new System.Threading.CancellationTokenSource();
            dashCancellation = cancellation;
            string output = null;
            bool cancelled = false;
            var progress = new Progress<string>(partial =>
            {
                if (!IsDisposed && !dashboard.IsDisposed && ReferenceEquals(dashCancellation, cancellation))
                    dashboard.SetPartialData(DashData.Parse(partial));
            });
            try { output = await Task.Run(() => CommandRunner.RunDashboard(dashEntry, 45000, cancellation.Token, p => ((IProgress<string>)progress).Report(p))); }
            catch (Exception) { output = null; }
            finally
            {
                cancelled = cancellation.IsCancellationRequested;
                if (ReferenceEquals(dashCancellation, cancellation)) dashCancellation = null;
                cancellation.Dispose();
                dashBusy = false;
            }
            if (cancelled || IsDisposed || dashboard.IsDisposed) return;
            lastDashOutput = output;
            dashStamp = DateTime.Now;
            dashboard.SetData(output == null ? null : DashData.Parse(output), dashStamp);
        }

        async void OpenCommandFromDashboard(string title)
        {
            if (title == "@admin") { RestartAsAdmin(); return; }
            if (title.StartsWith("@guide:", StringComparison.Ordinal)) { OpenGuided(title.Substring(7)); return; }
            if (title == "@diagnostics")
            {
                if (diagnosticOpen || dashBusy) return;
                diagnosticOpen = true;
                string cmd = null;
                try { using (var dialog = new DiagnosticDialog(dashEntry, output =>
                {
                    lastDashOutput = output; dashStamp = DateTime.Now;
                    dashboard.SetData(DashData.Parse(output), dashStamp);
                }, lastDashOutput == null ? null : DashData.Parse(lastDashOutput)))
                {
                    dialog.ShowDialog(this); cmd = dialog.SelectedCommand;
                } } finally { diagnosticOpen = false; }
                if (!string.IsNullOrEmpty(cmd)) OpenCommandFromDashboard(cmd);
                return;
            }
            Entry target;
            if (!entryByTitle.TryGetValue(title, out target)) return;
            await FollowReferenceEntry(target);
        }

        // Both Dashboard and Knowledge Base links can target the hidden system report.
        // Ordinary catalog links select the command; hidden report links must execute it.
        async Task FollowReferenceEntry(Entry target)
        {
            if (target == null) return;
            if (target == reportEntry) { await ExecuteEntry(target); return; }
            GoToEntry(target);
        }
        void OpenGuided(string id)
        {
            GuidePlan plan = GuideCatalog.Find(id);
            if (plan == null) return;
            if (execution.Busy || diagnosticOpen)
            {
                MessageBox.Show(this, GuideCatalog.L("Wait for the current operation before opening guided troubleshooting.", "Przed otwarciem diagnostyki krok po kroku poczekaj na zakończenie bieżącej operacji."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (guideDialog != null && !guideDialog.IsDisposed)
            {
                if (guideDialog.Session.Plan.Id == id)
                {
                    if (!guideDialog.Visible) guideDialog.Show();
                    guideDialog.Activate();
                    return;
                }
                guideDialog.Close();
            }
            GuideSession session;
            if (!Program.GuidedSessions.TryGetValue(id, out session))
            {
                session = new GuideSession(plan);
                Program.GuidedSessions[id] = session;
            }
            guideDialog = new GuidedDiagnosticDialog(session, FindGuidedEntry, RunGuidedCheck,
                delegate { workspace.SelectedTab = consoleTab; Activate(); });
            guideDialog.FormClosed += (s,e) => { if (guideDialog == s) guideDialog = null; };
            guideDialog.Show(this);
        }

        Entry FindGuidedEntry(string title)
        {
            Entry result;
            return entryByTitle.TryGetValue(title, out result) ? result : null;
        }

        async Task<GuideRunResult> RunGuidedCheck(string title)
        {
            Entry target = FindGuidedEntry(title);
            if (!GuideCatalog.Runnable(target) || execution.Busy || diagnosticOpen) return null;
            // Keep the existing command runner/parameter dialog/UAC and console cancellation behavior.
            bool started = false;
            Action observer = () => { if (execution.Busy) started = true; };
            execution.BusyChanged += observer;
            try { await ExecuteEntry(target); }
            finally { execution.BusyChanged -= observer; }
            if (!started || IsDisposed) return null;
            var snapshot = execution.Snapshot();
            return new GuideRunResult(snapshot.Rtf, snapshot.State, execution.LastRunCompleted, snapshot.Palette);
        }

        WorkspacePage Page(string title)
        {
            var page = new WorkspacePage { Text = title, BackColor = bg, ForeColor = text, Padding = new Padding(0) };
            workspace.TabPages.Add(page);
            return page;
        }

        // ============================================================ top / status bars
        // A thin vertical line between the groups of the top bar.
        Control Separator()
        {
            return new Panel { Width = 1, Height = 26, BackColor = Skin.Line, Margin = new Padding(10, 2, 14, 0) };
        }

        Control BuildTopBar()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = surface, Margin = Padding.Empty };
            var f = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = surface, Padding = new Padding(14, 12, 0, 0), Margin = Padding.Empty };

            var sl = new Label { Text = GuideCatalog.L("Tool or symptom", "Narzędzie lub objaw"), AutoSize = true, ForeColor = muted, Margin = new Padding(0, 6, 6, 0) };
            f.Controls.Add(sl);
            search = new TextBox { Width = 240, BackColor = Skin.Panel, ForeColor = text, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10), Margin = new Padding(0, 2, 4, 0) };
            tips.SetToolTip(search, Loc.T("Search commands by name, code or symptom (for example: slow, no internet, blue screen, will not boot)"));
            search.TextChanged += (s, e) => BuildNav(Query);
            f.Controls.Add(search);
            var clearSearch = Skin.Button(GuideCatalog.L("Clear", "Wyczyść"));
            clearSearch.Enabled = false;
            clearSearch.Click += (s,e) => { search.Clear(); search.Focus(); };
            search.TextChanged += (s,e) => clearSearch.Enabled = Query.Length > 0;
            f.Controls.Add(clearSearch);

            menuQuick = BuildQuickMenu();
            var bq = Skin.Button(Loc.T("Quick") + "  \u25BE", false, true);
            bq.Click += (s, e) => menuQuick.Show(bq, new Point(0, bq.Height));
            f.Controls.Add(bq);
            f.Controls.Add(Separator());

            var shell = Skin.Button(GuideCatalog.L("Terminal tools", "Terminale") + "  \u25BE");
            menuShell = new ContextMenuStrip { BackColor = surface, ForeColor = text, ShowImageMargin = false };
            foreach (var item in new[] { new[] { "PowerShell", "powershell.exe" }, new[] { "CMD", "cmd.exe" }, new[] { "Windows Terminal", "wt.exe" } })
            {
                string exe = item[1];
                menuShell.Items.Add(item[0], null, (s,e) => OpenExternal(exe));
            }
            shell.Click += (s,e) => menuShell.Show(shell, new Point(0, shell.Height));
            f.Controls.Add(shell);
            var br = Skin.Button(Loc.T("Full system report"), false, true);
            br.Click += async (s, e) => await ExecuteEntry(reportEntry);
            f.Controls.Add(br);

            var r = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = surface, Padding = new Padding(0, 12, 14, 0), Margin = Padding.Empty };
            lblVersion = new Label { Text = "v" + AppVersion(), AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 9), Margin = new Padding(0, 8, 14, 0) };
            r.Controls.Add(lblVersion);
            btnTheme = Skin.Button(Loc.T("Color") + "  \u25BE");
            btnTheme.Margin = new Padding(0, 0, 10, 0);
            btnTheme.Click += (s, e) => ShowThemeMenu();
            r.Controls.Add(btnTheme);
            btnEn = Skin.Button("EN");
            btnEn.Margin = new Padding(0, 0, 4, 0);
            btnEn.Click += (s, e) => SetLang(false);
            r.Controls.Add(btnEn);
            btnPl = Skin.Button("PL");
            btnPl.Margin = new Padding(0);
            btnPl.Click += (s, e) => SetLang(true);
            r.Controls.Add(btnPl);
            StyleLang(btnEn, !Loc.Pl);
            StyleLang(btnPl, Loc.Pl);

            p.Controls.Add(f);   // fill first
            p.Controls.Add(r);
            Action fitTop = () => {
                if (f.ClientSize.Width <= 0) return;
                br.Visible = f.ClientSize.Width > 960;
                sl.Visible = f.ClientSize.Width > 570;
                int occupied = f.Controls.Cast<Control>().Where(c => c != search && c.Visible).Sum(c => c.Width + c.Margin.Horizontal);
                search.Width = Math.Max(90, Math.Min(420, f.ClientSize.Width - occupied - f.Padding.Horizontal - search.Margin.Horizontal - 8));
            };
            f.SizeChanged += (s,e) => fitTop();
            p.SizeChanged += (s,e) => fitTop();
            p.VisibleChanged += (s,e) => { if (p.Visible) fitTop(); };
            return p;
        }

        void StyleLang(Button b, bool active)
        {
            b.ForeColor = active ? accent : text;
            b.FlatAppearance.BorderColor = active ? Skin.AccentDim : Skin.Line;
            b.BackColor = active ? Skin.AccentBg : Skin.Panel;
        }

        // The status-bar texts are longer in Polish: size the two right-hand labels to their real text.
        void FitStatusBar()
        {
            lblAdmin.Width = TextRenderer.MeasureText(lblAdmin.Text, lblAdmin.Font).Width + lblAdmin.Padding.Horizontal + 30;
            linkAdmin.Width = linkAdmin.Visible ? TextRenderer.MeasureText(linkAdmin.Text, linkAdmin.Font).Width + 40 : 0;
        }

        Control BuildStatusBar()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = surface, Margin = Padding.Empty };
            status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), ForeColor = muted, Font = new Font("Segoe UI", 8.5f) };
            status.Text = Loc.T("READY \u2022 Pick a command and click Run.");
            linkAdmin = new LinkLabel
            {
                Dock = DockStyle.Right, Width = 230, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8.5f),
                LinkColor = Skin.Blue, ActiveLinkColor = text, VisitedLinkColor = Skin.Blue, BackColor = surface, Text = Loc.T("Restart as administrator"), Visible = !isAdmin
            };
            linkAdmin.LinkClicked += (s, e) => RestartAsAdmin();
            lblAdmin = new Label { Dock = DockStyle.Right, Width = 360, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 10, 0), Font = new Font("Segoe UI", 8.5f) };
            lblAdmin.Text = isAdmin ? Loc.T("Running as Administrator") : Loc.T("Standard user - admin commands ask for UAC");
            lblAdmin.ForeColor = isAdmin ? Skin.Ok : Skin.Amber;
            p.Controls.Add(status);      // fill first
            p.Controls.Add(linkAdmin);
            p.Controls.Add(lblAdmin);
            return p;
        }

        // One menu, two sections: "ps" entries are read-only system information, "cmd" entries are repairs and network tools.
        ContextMenuStrip BuildQuickMenu()
        {
            var m = new ContextMenuStrip { BackColor = surface, ForeColor = text, ShowImageMargin = false };
            AddQuickSection(m, Loc.T("SYSTEM INFO"), "ps");
            m.Items.Add(new ToolStripSeparator());
            AddQuickSection(m, Loc.T("REPAIR AND NETWORK"), "cmd");
            return m;
        }

        void AddQuickSection(ContextMenuStrip m, string header, string kind)
        {
            m.Items.Add(new ToolStripLabel(header) { ForeColor = Skin.Accent, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            foreach (var entry in catalog.SelectMany(c => c.Entries).Where(x => x.Quick == kind))
            {
                Entry en = entry;
                var mi = new ToolStripMenuItem(en.Name) { BackColor = surface, ForeColor = text, ToolTipText = Skin.OneLine(en.Code) };
                mi.Click += async (s, ev) => await ExecuteEntry(en);
                m.Items.Add(mi);
            }
        }

        // ============================================================ navigation tree
        void BuildNavTree()
        {
            nav = new BufferedTreeView
            {
                Dock = DockStyle.Fill, BackColor = surface, ForeColor = text, BorderStyle = BorderStyle.None, HideSelection = false, FullRowSelect = true,
                ShowLines = false, ShowPlusMinus = false, ShowRootLines = false, Indent = 12, ItemHeight = 30, Font = new Font("Segoe UI", 10)
            };
            Skin.DarkScroll(nav);
            split.Panel1.Controls.Add(nav);
            nav.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            nav.DrawNode += (s, e) =>
            {
                bool isGroup = !(e.Node.Tag is Category);
                bool sel = !isGroup && (e.State & TreeNodeStates.Selected) != 0;
                bool hot = !isGroup && !sel && e.Node == hotNode;
                var full = new Rectangle(0, e.Bounds.Y, nav.ClientSize.Width, e.Bounds.Height);
                using (var brush = new SolidBrush(surface)) e.Graphics.FillRectangle(brush, full);
                if (isGroup)
                {
                    using (var pen = new Pen(Skin.Line)) e.Graphics.DrawLine(pen, 12, full.Y, full.Width - 12, full.Y);
                }
                else if ((sel || hot) && full.Width > 24)
                {
                    var r = new Rectangle(7, full.Y + 2, full.Width - 14, full.Height - 4);
                    using (var path = InfoStrip.Round(r, 5))
                    using (var brush = new SolidBrush(sel ? Skin.Sel : Skin.Hover)) e.Graphics.FillPath(brush, path);
                    if (sel) using (var bar = new SolidBrush(Skin.Accent)) e.Graphics.FillRectangle(bar, 8, full.Y + 6, 3, full.Height - 12);
                }
                string label = e.Node.Text, count = "";
                int cut = label.LastIndexOf("  (", StringComparison.Ordinal);
                if (!isGroup && cut > 0 && label.EndsWith(")")) { count = label.Substring(cut + 3, label.Length - cut - 4); label = label.Substring(0, cut); }
                var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                if (count.Length > 0)
                {
                    using (var small = new Font("Segoe UI", 8.5f))
                        TextRenderer.DrawText(e.Graphics, count, small, new Rectangle(full.Width - 50, full.Y, 38, full.Height), sel ? Skin.Accent : Skin.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                var b = full;
                b.X = isGroup ? 12 : 39;
                b.Width -= b.X + (count.Length > 0 ? 49 : 8);
                var category = e.Node.Tag as Category;
                if (category != null)
                    Icons.Draw(e.Graphics, category.Id == "results" ? "search" : category.Id, 18, full.Y + (full.Height - 16) / 2, sel ? accent : muted);
                using (var font = new Font("Segoe UI", isGroup ? 8.5f : 9.5f, isGroup || sel ? FontStyle.Bold : FontStyle.Regular))
                    TextRenderer.DrawText(e.Graphics, (isGroup ? (e.Node.IsExpanded ? "\u25BE  " : "\u25B8  ") : "") + label, font, b,
                        sel ? text : (isGroup ? Skin.Accent : Skin.Mix(text, muted, 0.18)), flags);
            };
            nav.MouseMove += (s, e) =>
            {
                var node = nav.GetNodeAt(e.X, e.Y);
                if (node != hotNode) { var old = hotNode; hotNode = node; InvalidateNavRow(old); InvalidateNavRow(node); }
            };
            nav.MouseLeave += (s, e) => { if (hotNode != null) { var old = hotNode; hotNode = null; InvalidateNavRow(old); } };
            nav.AfterSelect += (s, e) => {
                if (updating || e.Node == null || !(e.Node.Tag is Category)) return;
                var target = (Category)e.Node.Tag;
                if (Query.Length > 0 && target.Id != "results") { BeginInvoke(new Action(() => GoToCategory(target.Id))); return; }
                ShowCategory(target);
            };
            // A group header is never selected; clicking it expands or collapses the group, and the arrow keys skip over it.
            nav.BeforeSelect += (s, e) =>
            {
                if (updating || e.Node == null || e.Node.Tag is Category) return;
                e.Cancel = true;
                if (e.Action == TreeViewAction.ByKeyboard)
                {
                    TreeNode cur = nav.SelectedNode;
                    bool down = cur == null || e.Node.Bounds.Y > cur.Bounds.Y;
                    TreeNode t = down ? e.Node.NextVisibleNode : e.Node.PrevVisibleNode;
                    while (t != null && !(t.Tag is Category)) t = down ? t.NextVisibleNode : t.PrevVisibleNode;
                    if (t != null) { TreeNode go = t; BeginInvoke(new Action(() => nav.SelectedNode = go)); }
                }
            };
            nav.NodeMouseClick += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (!(e.Node.Tag is Category)) ToggleGroup(e.Node);
                else if (workspace.SelectedTab != catalogTab) workspace.SelectedTab = catalogTab;   // also when the category was already selected
            };
        }

        void InvalidateNavRow(TreeNode node)
        {
            if (node == null || node.TreeView != nav || !node.IsVisible) return;
            nav.Invalidate(new Rectangle(0, node.Bounds.Y, nav.ClientSize.Width, node.Bounds.Height));
        }

        [StructLayout(LayoutKind.Sequential)]
        struct FLASHWINFO { public uint cbSize; public IntPtr hwnd; public uint dwFlags; public uint uCount; public uint dwTimeout; }
        [DllImport("user32.dll")]
        static extern bool FlashWindowEx(ref FLASHWINFO info);

        // Flashes the taskbar button until the window is brought to the front (only when it is in the background).
        void FlashTaskbar()
        {
            if (!IsHandleCreated || Form.ActiveForm == this) return;
            var f = new FLASHWINFO { cbSize = (uint)Marshal.SizeOf(typeof(FLASHWINFO)), hwnd = Handle, dwFlags = 3 | 12, uCount = uint.MaxValue, dwTimeout = 0 };
            FlashWindowEx(ref f);
        }

        // Selects a category by id (opens its group when collapsed), for example the Using Tools page on F1.
        TreeNode FindCategoryNode(string id)
        {
            foreach (TreeNode root in nav.Nodes)
            {
                var c = root.Tag as Category;
                if (c != null && c.Id == id) return root;
                foreach (TreeNode n in root.Nodes)
                {
                    c = n.Tag as Category;
                    if (c != null && c.Id == id) return n;
                }
            }
            return null;
        }

        void GoToCategory(string id)
        {
            search.Clear();
            var node = FindCategoryNode(id);
            if (node == null) return;
            if (node.Parent != null && !node.Parent.IsExpanded) ToggleGroup(node.Parent);
            if (nav.SelectedNode == node) ShowCategory((Category)node.Tag);
            else nav.SelectedNode = node;
            node.EnsureVisible();
            workspace.SelectedTab = catalogTab;
        }

        // Ctrl+plus / Ctrl+minus / Ctrl+0: size of the console and the guides.
        void Zoom(float delta, bool reset)
        {
            zoom = reset ? 1f : Math.Max(0.6f, Math.Min(3f, zoom + delta));
            reference.ZoomFactor = zoom;
            execution.SetZoom(zoom);
            status.Text = Loc.F("Zoom: {0}%", (int)Math.Round(zoom * 100));
        }

        void ToggleGroup(TreeNode g)
        {
            bool wasUpdating = updating;
            updating = true;   // collapsing a group that holds the selected category moves the selection; do not react to it
            try
            {
                if (g.IsExpanded) { g.Collapse(); collapsedGroups.Add(g.Name); }
                else
                {
                    g.Expand();
                    collapsedGroups.Remove(g.Name);
                    if (current != null && nav.SelectedNode == g)
                    {
                        foreach (TreeNode child in g.Nodes)
                            if (child.Tag == current) { nav.SelectedNode = child; break; }
                    }
                }
            }
            finally { updating = wasUpdating; }
            nav.Invalidate();
        }

        string Query { get { return search.Text.Trim(); } }
        static bool Match(string s, string q) { return ToolSearch.Match(s, q); }

        bool CategoryMatches(Category c, string q)
        {
            return q.Length == 0 || c.Entries.Any(e => ToolSearch.Score(e, q) > 0) ||
                   Match(c.Title + " " + c.TitlePl + " " + c.Description + " " + c.DescriptionPl + (c.Entries.Count == 0 ? " " + c.BlockText : ""), q);
        }

        string GroupLabel(string group)
        {
            return group == "Setup" ? Loc.T("START") : group == "Search" ? Loc.T("SEARCH RESULTS") : group == "Diagnostics" ? Loc.T("DIAGNOSTICS") : group == "Repair" ? Loc.T("REPAIR") : group == "Maintenance" ? Loc.T("MAINTENANCE") : group == "Workstation" ? Loc.T("WORKSTATION SETUP") : Loc.T("KNOWLEDGE BASE");
        }

        void BuildNav(string q)
        {
            string previous = current != null ? current.Id : (Program.SavedCategory ?? "dashboard");
            if (q.Length > 0 && categoryBeforeSearch == null) categoryBeforeSearch = previous;
            if (q.Length == 0 && categoryBeforeSearch != null)
            {
                previous = categoryBeforeSearch;
                categoryBeforeSearch = null;
            }
            updating = true;
            hotNode = null;
            nav.BeginUpdate();
            nav.Nodes.Clear();
            TreeNode chosen = null, first = null, resultsNode = null;
            var dashboardNode = nav.Nodes.Add(dashboardCategory.Name);
            dashboardNode.Tag = dashboardCategory;
            dashboardNode.Name = dashboardCategory.Id;
            if (q.Length == 0 && previous == dashboardCategory.Id) chosen = dashboardNode;
            if (q.Length > 0)
            {
                var results = new Category
                {
                    Id = "results", Title = "Search results", TitlePl = "Wyniki wyszukiwania", Group = "Search",
                    Description = "Every command that matches the search, from all categories.", DescriptionPl = "Każde polecenie pasujące do wyszukiwania, ze wszystkich kategorii."
                };
                results.Entries.AddRange(catalog.SelectMany(c => c.Entries)
                    .Select(en => new { Entry = en, Score = ToolSearch.Score(en, q) })
                    .Where(x => x.Score > 0).OrderByDescending(x => x.Score).Select(x => x.Entry));
                if (results.Entries.Count > 0)
                {
                    var rg = nav.Nodes.Add(GroupLabel("Search"));
                    rg.Name = "Search";
                    resultsNode = rg.Nodes.Add(results.Name + "  (" + results.Entries.Count + ")");
                    resultsNode.Tag = results;
                }
            }
            foreach (var group in catalog.GroupBy(c => c.Group))
            {
                var members = group.ToList();
                if (members.Count == 0) continue;
                var groupNode = nav.Nodes.Add(GroupLabel(group.Key));
                groupNode.Name = group.Key;
                foreach (var c in members)
                {
                    int count = c.Entries.Count;
                    var n = groupNode.Nodes.Add(c.Name + (c.Entries.Count > 0 ? "  (" + count + ")" : ""));
                    n.Tag = c;
                    if (first == null) first = n;
                    if (c.Id == previous) chosen = n;
                }
            }
            nav.ExpandAll();
            TreeNode refMatch = q.Length == 0 ? null : nav.Nodes.Cast<TreeNode>().SelectMany(n => n.Nodes.Cast<TreeNode>())
                .FirstOrDefault(n => n.Tag is Category && ((Category)n.Tag).Entries.Count == 0 && CategoryMatches((Category)n.Tag, q));
            TreeNode keep = q.Length > 0 ? (resultsNode ?? refMatch) : (chosen ?? first ?? dashboardNode);
            foreach (TreeNode g0 in nav.Nodes) if (collapsedGroups.Contains(g0.Name) && (keep == null || keep.Parent != g0)) g0.Collapse();
            nav.SelectedNode = keep;
            nav.EndUpdate();
            updating = false;
            if (keep != null) ShowCategory((Category)keep.Tag);
            else
            {
                current = new Category { Id = "results" };
                dashboard.Visible = false;
                catalogPane.Visible = true;
                catalogPane.BringToFront();
                workspace.SelectedTab = catalogTab;
                heading.Text = Loc.T("No results");
                subtitle.Text = Loc.T("Change the search or press Esc to clear the filter.");
                list.Items.Clear();
                selected = null;
                run.Enabled = copy.Enabled = false;
                open.Visible = false;
                list.Visible = false;
                listHost.Visible = false;
                SetDetailMessage(GuideCatalog.L("No matching tools.", "Brak pasujących narzędzi."));
                purposeFilter.Enabled = false;
                toolbar.Visible = false;
                reference.Visible = false;
                status.Text = Loc.T("No results for: ") + q;
            }
        }

        // ============================================================ catalog tab
        void BuildCatalogTab()
        {
            var center = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1, Padding = new Padding(14, 8, 14, 8), BackColor = bg };
            center.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            center.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            center.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            center.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            catalogPane = center;
            catalogTab.Controls.Add(center);

            heading = new Label { Dock = DockStyle.Fill, ForeColor = text, Font = new Font("Segoe UI", 20, FontStyle.Bold) };
            subtitle = new Label { Dock = DockStyle.Fill, ForeColor = muted, Font = new Font("Segoe UI", 9) };
            center.Controls.Add(heading, 0, 0);
            center.Controls.Add(subtitle, 0, 1);


            // slim toolbar: Run / Copy command / Open page + one line about the selected entry (full text is in the row tooltip)
            toolbar = new Panel { Dock = DockStyle.Fill, BackColor = bg, Margin = Padding.Empty };
            info = new InfoStrip { Dock = DockStyle.Fill, BackColor = bg, ForeColor = muted, Font = new Font("Segoe UI", 9) };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = bg, Padding = new Padding(0, 3, 0, 0) };
            run = Skin.Button(Loc.T("\u25B6 Run"), true);
            run.Enabled = false;
            run.Click += async (s, e) => await ExecuteEntry(selected);
            copy = Skin.Button(Loc.T("Copy command"));
            copy.Enabled = false;
            copy.Click += (s, e) => Copy();
            open = Skin.Button(Loc.T("Open page"));
            open.Visible = false;
            open.Click += (s, e) => { if (selected != null) LaunchUrl(selected.Code); };
            buttons.Controls.Add(run);
            buttons.Controls.Add(copy);
            buttons.Controls.Add(open);
            btnRecent = Skin.Button(Loc.T("Recent") + "  \u25BE");
            btnRecent.Click += (s, e) => ShowRecent();
            btnRp = Skin.Button("");
            btnRp.Click += (s, e) => { restorePointFirst = !restorePointFirst; UpdateRpButton(); };
            new ToolTip().SetToolTip(btnRp, Loc.T("Creates a System Restore point before every Caution or High-risk command (administrator rights needed)."));
            UpdateRpButton();
            tips.SetToolTip(run, Loc.T("Run the selected command (Enter or double-click)"));
            tips.SetToolTip(copy, Loc.T("Copy the command text (Ctrl+C)"));
            tips.SetToolTip(btnRecent, Loc.T("The last 10 commands run in this session"));
            var rightBar = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = bg, Padding = new Padding(0, 6, 0, 0) };
            rightBar.Controls.Add(btnRp);
            rightBar.Controls.Add(btnRecent);
            toolbar.Controls.Add(info);      // fill first
            toolbar.Controls.Add(buttons);
            toolbar.Controls.Add(rightBar);
            toolbar.SizeChanged += (s,e) =>
            {
                bool narrow = toolbar.ClientSize.Width < 680;
                rightBar.Dock = narrow ? DockStyle.Bottom : DockStyle.Right;
                rightBar.Height = 36;
                buttons.Dock = narrow ? DockStyle.Top : DockStyle.Left;
                buttons.Height = 36;
                info.Visible = !narrow;
                float height = narrow ? 78 : 42;
                if (center.RowStyles[2].Height != height) center.RowStyles[2].Height = height;
            };
            center.Controls.Add(toolbar, 0, 2);

            content = new Panel { Dock = DockStyle.Fill, BackColor = bg };
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = bg, WrapContents = false, Margin = Padding.Empty };
            purposeFilter = new ComboBox { Name = "ToolPurposeFilter", DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Skin.Panel, ForeColor = Skin.Text, FlatStyle = FlatStyle.Flat, Width = 214 };
            purposeFilter.Items.AddRange(new object[] { GuideCatalog.L("All tools", "Wszystkie narzędzia"), GuideCatalog.L("Check / open tool", "Sprawdź / otwórz"), GuideCatalog.L("Action / repair", "Działanie / naprawa"), GuideCatalog.L("Instructions", "Instrukcje") });
            purposeFilter.SelectedIndex = 0;
            purposeFilter.SelectedIndexChanged += (s,e) => { if (!filtering && current != null && current.Entries.Count > 0) PopulateCatalogList(current); };
            filters.Controls.Add(purposeFilter);
            var backSearch = Skin.Button(GuideCatalog.L("Clear search / return", "Wyczyść wyszukiwanie / wróć"));
            backSearch.Click += (s,e) => search.Clear();
            backSearch.Visible = false;
            search.TextChanged += (s,e) => backSearch.Visible = Query.Length > 0;
            filters.Controls.Add(backSearch);
            center.Controls.Add(filters, 0, 3);
            center.Controls.Add(content, 0, 4);
            listHost = new Panel { Dock = DockStyle.Fill, BackColor = bg };
            content.Controls.Add(listHost);

            list = Skin.Grid(Loc.T("Command / tool"), Loc.T("Risk"), GuideCatalog.L("Action / requirements", "Działanie / wymagania"));
            // The native header leaves an OS-painted corner at the far right on
            // some dark Windows themes. The catalog owns its entire header instead.
            list.HeaderStyle = ColumnHeaderStyle.None;
            list.AccessibleName = Loc.T("Tool catalog");
            list.ShowItemToolTips = true;
            list.Columns[0].Width = 450;
            list.Columns[1].Width = 110;
            list.Columns[2].Width = 230;
            list.SelectedIndexChanged += (s, e) => { if (rebuildingCatalog) return; if (list.SelectedItems.Count > 0) ShowEntry((Entry)list.SelectedItems[0].Tag); else if (detailBox != null) ClearToolDetails(); };
            list.DoubleClick += async (s, e) => { if (selected != null) await ExecuteEntry(selected); };
            list.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && selected != null) { e.SuppressKeyPress = true; await ExecuteEntry(selected); }
                else if (e.Control && e.KeyCode == Keys.C) { e.SuppressKeyPress = true; Copy(); }
            };
            var menu = new ContextMenuStrip { BackColor = surface, ForeColor = text, ShowImageMargin = false };
            menu.Items.Add(Loc.T("\u25B6 Run"), null, async (s, e) => { if (selected != null) await ExecuteEntry(selected); });
            menu.Items.Add(Loc.T("Copy command"), null, (s, e) => Copy());
            list.ContextMenuStrip = menu;
            gridPane = new Panel { Dock = DockStyle.Fill, BackColor = bg, Name = "CatalogGridPane" };
            gridHeader = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = surface, Name = "CatalogColumnHeader" };
            gridHeaderLabels = list.Columns.Cast<ColumnHeader>().Select(c => new Label
            {
                Text = c.Text, BackColor = surface, ForeColor = Skin.ReadableText(muted, surface, text),
                Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true, Padding = new Padding(12, 0, 4, 0)
            }).ToArray();
            foreach (Label label in gridHeaderLabels) gridHeader.Controls.Add(label);
            gridHeader.Paint += (s,e) => { using (var pen = new Pen(Skin.Line)) e.Graphics.DrawLine(pen, 0, gridHeader.Height - 1, gridHeader.Width, gridHeader.Height - 1); };
            gridPane.Controls.Add(list);
            gridPane.Controls.Add(gridHeader);
            listHost.Controls.Add(gridPane);
            list.ClientSizeChanged += (s,e) => SizeCatalogColumns();
            gridHeader.SizeChanged += (s,e) => SizeCatalogColumns();

            detailPane = new Panel { Dock = DockStyle.Right, Width = 320, BackColor = Skin.Panel, Padding = new Padding(14, 8, 14, 12), Name = "SelectedToolPanel" };
            detailPane.Paint += (s,e) =>
            {
                if (detailPane.Width <= 0 || detailPane.Height <= 0) return;
                using (var pen = new Pen(Skin.Line)) e.Graphics.DrawRectangle(pen, 0, 0, detailPane.Width - 1, detailPane.Height - 1);
                using (var brush = new SolidBrush(accent)) e.Graphics.FillRectangle(brush, 0, 0, detailPane.Width, 2);
            };
            detailHeading = new Label { Dock = DockStyle.Top, Height = 28, ForeColor = Skin.ReadableText(muted, Skin.Panel, text), Font = fDetailSection,
                Text = GuideCatalog.L("SELECTED TOOL", "WYBRANE NARZĘDZIE"), TextAlign = ContentAlignment.MiddleLeft };
            detailBox = new RichTextBox { Dock = DockStyle.Fill, Name = "SelectedToolDetails", BorderStyle = BorderStyle.None, BackColor = Skin.Panel,
                ForeColor = text, Font = fNorm, ReadOnly = true, WordWrap = true, ScrollBars = RichTextBoxScrollBars.Vertical, DetectUrls = false,
                AccessibleName = GuideCatalog.L("Selected tool details", "Szczegóły wybranego narzędzia") };
            Skin.DarkScroll(detailBox);
            detailPane.Controls.Add(detailBox);
            detailPane.Controls.Add(detailHeading);
            listHost.Controls.Add(detailPane);
            listHost.Resize += (s,e) => PlaceDetails();
            PlaceDetails();

            reference = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = surface, ForeColor = text, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 10), DetectUrls = true, Visible = false };
            Skin.DarkScroll(reference);
            reference.LinkClicked += (s, e) => LaunchUrl(e.LinkText);
            reference.MouseMove += (s, e) => { reference.Cursor = LinkAt(e.Location) != null ? Cursors.Hand : Cursors.IBeam; };
            reference.MouseClick += async (s, e) =>
            {
                if (e.Button != MouseButtons.Left || reference.SelectionLength > 0) return;
                var l = LinkAt(e.Location);
                if (l != null) await FollowReferenceEntry(l.Target);
            };
            content.Controls.Add(reference);
        }

        bool sizingCatalogColumns;
        void SizeCatalogColumns()
        {
            if (sizingCatalogColumns || list == null || gridHeaderLabels == null || Math.Min(list.ClientSize.Width, gridHeader.ClientSize.Width) < 30) return;
            sizingCatalogColumns = true;
            try
            {
                // ClientSize already excludes the native vertical scrollbar. Keep columns
                // inside it; the remaining header area is painted by our themed panel.
                int width = Math.Max(1, Math.Min(gridHeader.ClientSize.Width, list.ClientSize.Width) - 2);
                int[] widths = { (int)(width * 0.52), (int)(width * 0.14), 0 };
                widths[2] = width - widths[0] - widths[1];
                int x = 0;
                for (int i = 0; i < widths.Length; i++)
                {
                    if (list.Columns[i].Width != widths[i]) list.Columns[i].Width = widths[i];
                    gridHeaderLabels[i].Bounds = new Rectangle(x, 0, widths[i], Math.Max(0, gridHeader.Height - 1));
                    x += widths[i];
                }
            }
            finally { sizingCatalogColumns = false; }
        }

        void PlaceDetails()
        {
            if (listHost == null || detailPane == null || gridPane == null) return;
            listHost.SuspendLayout();
            try
            {
                bool wide = listHost.ClientSize.Width >= 805;
                gridPane.Padding = wide ? new Padding(0, 0, 10, 0) : new Padding(0, 0, 0, 10);
                detailPane.Dock = wide ? DockStyle.Right : DockStyle.Bottom;
                if (wide) detailPane.Width = Math.Min(370, Math.Max(300, listHost.ClientSize.Width / 3));
                else detailPane.Height = Math.Max(92, Math.Min(205, listHost.ClientSize.Height / 2));
            }
            finally { listHost.ResumeLayout(true); }
            SizeCatalogColumns();
        }

        static int ToolPurpose(Entry e)
        {
            if (e.CopyOnly || e.Shell == "Reference" || e.Title == "GPU driver clean reinstall") return 3;
            if (e.Risk == "caution" || e.Risk == "danger" || LowRiskActions.Contains(e.Title) || e.Shell == "Shortcut" || RestartTools.Contains(e.Title)) return 2;
            return 1;
        }

        ContextMenuStrip PreparePopup(ref ContextMenuStrip popup, bool imageMargin)
        {
            if (popup == null || popup.IsDisposed)
                popup = new ContextMenuStrip { BackColor = surface, ForeColor = text, ShowImageMargin = imageMargin };
            if (popup.Visible) return null;
            ClearPopupItems(popup);
            return popup;
        }

        static void ClearPopupItems(ContextMenuStrip popup)
        {
            while (popup.Items.Count > 0)
            {
                ToolStripItem old = popup.Items[0];
                popup.Items.RemoveAt(0);
                Image icon = old.Image;
                old.Image = null;
                old.Dispose();
                if (icon != null) icon.Dispose();
            }
        }

        // Release only after the form's message loop has returned, not from any menu event.
        public void ReleaseMenus()
        {
            foreach (ContextMenuStrip popup in new[] { menuRecent, menuTheme, menuQuick, menuShell })
            {
                if (popup == null || popup.IsDisposed) continue;
                ClearPopupItems(popup);
                popup.Dispose();
            }
            menuRecent = menuTheme = menuQuick = menuShell = null;
        }

        static readonly HashSet<string> RestartTools = new HashSet<string>(new[] { "Restart into UEFI setup", "Windows Memory Diagnostic", "Advanced startup", "Network reset - last resort",
            "Reset TCP/IP stack", "Reset Winsock catalogue", "Reset network stack (TCP/IP + Winsock + DNS cache)", "Schedule a disk check of the system drive at next restart" });
        static readonly HashSet<string> LowRiskActions = new HashSet<string>(new[] { "Flush DNS cache", "Reset Microsoft Store cache", "Restart graphics driver", "Defender quick scan",
            "Create restore point", "Print a test page on the default printer" });
        string ActionLabel(Entry e)
        {
            if (e.CopyOnly) return GuideCatalog.L("Recovery instructions", "Instrukcja odzyskiwania");
            string label;
            if (RestartTools.Contains(e.Title)) label = GuideCatalog.L("Restart required / possible", "Restart wymagany / możliwy");
            else if (e.Shell == "Reference") label = GuideCatalog.L("Reference", "Instrukcja");
            else if (e.Risk == "caution" || e.Risk == "danger" || LowRiskActions.Contains(e.Title) || e.Shell == "Shortcut")
                label = GuideCatalog.L("Action / changes", "Działanie / zmiany");
            else if (e.Launch) label = GuideCatalog.L("Open tool", "Otwórz narzędzie");
            else label = GuideCatalog.L("Check / information", "Test / informacje");
            return label + (e.Admin ? "  \u2022  " + GuideCatalog.L("Admin", "Admin") : "");
        }

        string RiskLabel(string risk)
        {
            return risk == "safe" ? Loc.T("Low") : risk == "caution" ? Loc.T("Caution") : risk == "danger" ? Loc.T("High") : Loc.T("Info");
        }

        Color RiskColor(string risk)
        {
            return risk == "danger" ? Skin.Red : risk == "caution" ? Skin.Amber : risk == "safe" ? Skin.Ok : Skin.Blue;
        }

        void ShowCategory(Category c)
        {
            current = c;
            workspace.SelectedTab = catalogTab;
            if (c == dashboardCategory)
            {
                catalogPane.Visible = false;
                dashboard.Visible = true;
                dashboard.BringToFront();
                selected = null;
                if (!initializing && (DateTime.Now - dashStamp).TotalSeconds > 120) StartDashboard();
                status.Text = Loc.T("Dashboard");
                return;
            }
            dashboard.Visible = false;
            catalogPane.Visible = true;
            catalogPane.BringToFront();
            if (c.Id != "results") lastCatalogId = c.Id;
            heading.Text = c.Name;
            subtitle.Text = c.Desc;
            filtering = true;
            purposeFilter.SelectedIndex = 0;
            filtering = false;
            bool showReference = c.Entries.Count == 0;
            reference.Visible = showReference;
            listHost.Visible = !showReference;
            list.Visible = !showReference;
            toolbar.Visible = !showReference;
            purposeFilter.Enabled = !showReference;
            if (showReference)
            {
                ClearToolDetails();
                RenderBlocks(reference, c);
                reference.BringToFront();
            }
            else
            {
                listHost.BringToFront();
                PopulateCatalogList(c);
            }
            status.Text = Loc.F("{0} categories \u2022 {1} commands and links \u2022 {2}", catalog.Count, catalog.Sum(x => x.Entries.Count),
                Query.Length > 0 ? Loc.T("Filter: ") + Query : (showReference ? Loc.T("Ready - pick a command and click Run") :
                GuideCatalog.L("Showing ", "Widoczne: ") + list.Items.Count + "/" + c.Entries.Count + GuideCatalog.L(" commands", " poleceń")));
        }

        void ClearToolDetails()
        {
            selected = null; copy.Enabled = false; run.Enabled = false; open.Visible = false;
            info.Text = ""; tips.SetToolTip(info, "");
            SetDetailMessage(GuideCatalog.L("Select an item to see what it does.", "Wybierz pozycję, aby zobaczyć, co robi."));
        }

        void PopulateCatalogList(Category c)
        {
            ClearToolDetails();
            rebuildingCatalog = true;
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                bool titleMatch = Match(c.Title + " " + c.TitlePl + " " + c.Description + " " + c.DescriptionPl, Query);
            foreach (var e in c.Entries.Where(x => c.Id == "results" || Query.Length == 0 || titleMatch || ToolSearch.Score(x, Query) > 0))
            {
                if (purposeFilter.SelectedIndex > 0 && ToolPurpose(e) != purposeFilter.SelectedIndex) continue;
                var item = new ListViewItem(e.Name) { Tag = e };
                item.SubItems.Add(RiskLabel(e.Risk));
                item.SubItems.Add((c.Id == "results" ? e.Category.Name + "  \u2022  " : "") + ActionLabel(e));
                item.UseItemStyleForSubItems = false;
                item.SubItems[1].ForeColor = RiskColor(e.Risk);
                if (e.CopyOnly) item.SubItems[0].ForeColor = muted;
                item.ToolTipText = (e.Desc ?? "") + "\n\n" + Skin.OneLine(e.Code);
                list.Items.Add(item);
            }
            }
            finally
            {
                list.EndUpdate();
                rebuildingCatalog = false;
            }
            SizeCatalogColumns();
            if (list.Items.Count > 0) { list.Items[0].Selected = true; ShowEntry((Entry)list.Items[0].Tag); }
            else SetDetailMessage(GuideCatalog.L("No commands match this view. Select All tools.", "Brak narzędzi w tym widoku. Wybierz Wszystkie narzędzia."));
        }

        void RenderBlocks(RichTextBox box, Category c)
        {
            box.Clear();
            links.Clear();
            if (c.Id == "changelog") Put(box, Loc.F("Version {0}", AppVersion()) + "\n", fHead, accent);
            foreach (var b in c.ActiveBlocks) AddText(box, b.Value, b.Key);
            box.SelectionStart = 0;
            box.SelectionLength = 0;
            box.ScrollToCaret();
        }

        static readonly Font fLinkNorm = new Font("Segoe UI", 10, FontStyle.Underline), fLinkBold = new Font("Segoe UI", 10, FontStyle.Bold | FontStyle.Underline);

        // Text may contain [[Command title]] markers; on the reference pages each becomes a link that jumps to that command.
        void Put(RichTextBox box, string value, Font font, Color color)
        {
            int pos = 0;
            while (pos < value.Length)
            {
                int a = value.IndexOf("[[", pos, StringComparison.Ordinal);
                int b = a < 0 ? -1 : value.IndexOf("]]", a + 2, StringComparison.Ordinal);
                if (a < 0 || b < 0) { PutRaw(box, value.Substring(pos), font, color); break; }
                if (a > pos) PutRaw(box, value.Substring(pos, a - pos), font, color);
                string key = value.Substring(a + 2, b - a - 2);
                Entry target;
                if (box == reference && entryByTitle.TryGetValue(key, out target))
                {
                    int start = box.TextLength;
                    PutRaw(box, target.Name, font.Bold ? fLinkBold : fLinkNorm, accent);
                    links.Add(new LinkSpan { Start = start, Length = box.TextLength - start, Target = target });
                }
                else PutRaw(box, key, font, color);
                pos = b + 2;
            }
        }

        LinkSpan LinkAt(Point pt)
        {
            if (links.Count == 0) return null;
            int i = reference.GetCharIndexFromPosition(pt);
            foreach (var l in links) if (i >= l.Start && i < l.Start + l.Length) return l;
            return null;
        }

        // Jumps to a command: clears the search, selects its category and its row.
        void GoToEntry(Entry target)
        {
            search.Clear();
            BuildNav("");
            GoToCategory(target.Category.Id);
            foreach (ListViewItem it in list.Items)
                if (it.Tag == target) { it.Selected = true; it.EnsureVisible(); list.Focus(); break; }
        }

        static void PutRaw(RichTextBox box, string value, Font font, Color color)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionFont = font;
            box.SelectionColor = Skin.ReadableText(color, box.BackColor, Skin.Text);
            box.AppendText(value);
        }

        // "Label — description" lines and "Key: value" rows get a bold label so the reference pages are easy to scan.
        void AddText(RichTextBox box, string value, string kind)
        {
            if (kind == "heading")
            {
                if (box.TextLength > 0) Put(box, "\n", fNorm, text);
                Put(box, value + "\n\n", fHead, accent);
                return;
            }
            if (kind == "mono") { Put(box, value + "\n\n", fMono, text); return; }
            if (kind == "tip") { Put(box, value + "\n\n", fNorm, Skin.Amber); return; }
            if (kind == "text")
            {
                int i = value.IndexOf(" \u2014 ", StringComparison.Ordinal);
                if (i > 0)
                {
                    Put(box, value.Substring(0, i), fBold, text);
                    Put(box, "  \u2014  " + value.Substring(i + 3) + "\n", fNorm, muted);
                    return;
                }
                Put(box, value + "\n", fNorm, text);
                return;
            }
            // "row": several "Key: value" lines
            foreach (string line in value.Split('\n'))
            {
                int i = line.IndexOf(": ", StringComparison.Ordinal);
                if (i > 0 && i < 40 && line.IndexOf("://", StringComparison.Ordinal) < 0)
                {
                    Put(box, line.Substring(0, i + 1) + " ", fBold, muted);
                    Put(box, line.Substring(i + 2) + "\n", fNorm, text);
                }
                else Put(box, line + "\n", fNorm, text);
            }
            Put(box, "\n", fNorm, text);
        }

        // Entries that open a window, a web page or only copy text do not use the console, so they work while a command is running.
        static bool NeedsConsole(Entry e)
        {
            return !(e.CopyOnly || e.Launch || e.Shell == "Reference" || e.Shell == "Shortcut");
        }

        bool CanRun(Entry e) { return !execution.Busy || !NeedsConsole(e); }

        void SetDetailMessage(string message)
        {
            detailBox.Clear();
            PutRaw(detailBox, message, fNorm, muted);
            detailBox.Select(0, 0);
        }

        void RenderToolDetails(Entry e, string undo)
        {
            detailBox.Clear();
            PutRaw(detailBox, e.Name + "\n", fDetailTitle, text);
            PutRaw(detailBox, GuideCatalog.L("Risk: ", "Ryzyko: "), fNorm, muted);
            PutRaw(detailBox, RiskLabel(e.Risk), fBold, RiskColor(e.Risk));
            PutRaw(detailBox, "  |  " + (e.Admin ? Loc.T("Administrator required") :
                GuideCatalog.L("No admin required", "Bez administratora")) + "\n\n", fNorm, muted);

            PutRaw(detailBox, GuideCatalog.L("WHAT IT DOES", "CO ZROBI") + "\n", fDetailSection, accent);
            PutRaw(detailBox, (e.Desc ?? "") + "\n\n", fNorm, text);
            PutRaw(detailBox, GuideCatalog.L("ACTION AND REQUIREMENTS", "DZIAŁANIE I WYMAGANIA") + "\n", fDetailSection, accent);
            PutRaw(detailBox, ActionLabel(e) + "\n", fNorm, text);
            if (undo.Length > 0)
            {
                PutRaw(detailBox, "\n" + GuideCatalog.L("UNDO / RECOVERY", "COFNIĘCIE / PRZYWRACANIE") + "\n", fDetailSection, accent);
                PutRaw(detailBox, undo + "\n", fNorm, text);
            }
            if (e.Shell == "Shortcut")
            {
                PutRaw(detailBox, "\n" + GuideCatalog.L("KEYBOARD SHORTCUT", "SKRÓT KLAWISZOWY") + "\n", fDetailSection, accent);
                PutRaw(detailBox, e.Code, fBold, text);
            }
            detailBox.Select(0, 0);
            detailBox.ScrollToCaret();
        }

        void ShowEntry(Entry e)
        {
            selected = e;
            string undo = (e.Risk == "caution" || e.Risk == "danger") ? e.UndoText : "";
            var pills = new List<InfoStrip.Pill>();
            pills.Add(new InfoStrip.Pill { Text = RiskLabel(e.Risk), Color = RiskColor(e.Risk) });
            pills.Add(new InfoStrip.Pill { Text = ActionLabel(e), Color = muted });
            if (e.Admin) pills.Add(new InfoStrip.Pill { Text = Loc.T("Administrator"), Color = Skin.Amber });
            string head = RiskLabel(e.Risk) + "  \u2022  " + e.Shell + (e.Admin ? "  \u2022  " + Loc.T("Administrator required") : "");
            info.Set(pills, undo.Length > 0 ? Loc.T("Undo: ") + undo : "");
            tips.SetToolTip(info, head + "\n" + (e.Desc ?? "") + (undo.Length > 0 ? "\n" + Loc.T("Undo: ") + undo : ""));
            RenderToolDetails(e, undo);
            copy.Enabled = true;
            run.Enabled = CanRun(e);
            run.Text = e.CopyOnly ? Loc.T("Copy (WinRE only)")
                     : e.Shell == "Reference" ? Loc.T("Open page")
                     : e.Shell == "Shortcut" ? Loc.T("Run shortcut")
                     : e.Launch ? Loc.T("Open")
                     : (e.Admin && !isAdmin) ? Loc.T("\u25B6 Run as admin (UAC)") : Loc.T("\u25B6 Run");
            Uri url;
            open.Visible = Uri.TryCreate(e.Code, UriKind.Absolute, out url) && (url.Scheme == "https" || url.Scheme == "http");
        }

        // ============================================================ actions
        async Task ExecuteEntry(Entry e, string presetParam = null)
        {
            if (e == null) return;
            if (e.CopyOnly)
            {
                Skin.SetClipboard(this, e.Code);

                status.Text = Loc.T("Copied: ") + Skin.OneLine(e.Code);
                MessageBox.Show(this,
                    Loc.T("This command only works from the Windows Recovery Environment (boot from a Windows USB, then Repair, then Command Prompt).\n\nIt has been copied to your clipboard."),
                    Loc.T("Copied"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (e.Shell == "Reference") { LaunchUrl(e.Code); return; }
            if (NeedsConsole(e) && execution.Busy) { workspace.SelectedTab = consoleTab; return; }
            if (e.Shell == "Shortcut")
            {
                try { CommandRunner.ResetGraphics(); }
                catch (Exception ex) { Skin.Error(this, ex); }
                return;
            }
            string param = null;
            if (e.Param != null)
            {
                param = presetParam ?? PromptText(Loc.Pl && e.ParamLabelPl != null ? e.ParamLabelPl : e.ParamLabel, CommandRunner.ExpandDefault(e.ParamDefault));
                if (param == null) return;
                if (!CommandRunner.ValidParam(param))
                {
                    MessageBox.Show(this, Loc.T("The value contains a character that is not allowed (quotes, backtick or a control character), is empty, or is longer than 260 characters."), Loc.T("Invalid input"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            string run1 = CommandRunner.Build(e, param);
            if (e.Risk == "caution" || e.Risk == "danger")
            {
                var answer = MessageBox.Show(this, e.Name + "\n\n" + e.Desc + "\n\n" + Skin.OneLine(run1) + (e.UndoText.Length > 0 ? "\n\n" + Loc.T("How to undo: ") + e.UndoText : "") + "\n\n" + Loc.T("Run this operation?"),
                    Loc.T("Confirm operation"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {

                    return;
                }
            }
            AddRecent(e);
            if (e.Launch) { StartGui(e); return; }
            bool rp = restorePointFirst && (e.Risk == "caution" || e.Risk == "danger") && !e.NoRp;
            string note = null;
            if (rp && !(isAdmin || e.Admin))
            {
                rp = false;
                note = Loc.T("Restore point skipped: this command runs without administrator rights, so Windows would refuse it. Use Restart as administrator.");
            }
            lastEntry = e;
            lastParam = param;
            workspace.SelectedTab = consoleTab;
            await execution.Start(e, run1, param, rp, note);
        }

        // ---------- session helpers: Run again, Recent, Find, restore-point switch ----------
        async void RunAgain()
        {
            if (lastEntry != null && !execution.Busy) await ExecuteEntry(lastEntry, lastParam);
        }

        void AddRecent(Entry e)
        {
            string key = e.Category.Id + "\n" + e.Title;
            Program.RecentKeys.Remove(key);
            Program.RecentKeys.Insert(0, key);
            if (Program.RecentKeys.Count > 10) Program.RecentKeys.RemoveRange(10, Program.RecentKeys.Count - 10);
        }

        void ShowRecent()
        {
            ContextMenuStrip m = PreparePopup(ref menuRecent, false);
            if (m == null) return;
            var all = catalog.SelectMany(c => c.Entries).ToList();
            if (reportEntry != null) all.Add(reportEntry);
            int count = 0;
            foreach (string key in Program.RecentKeys)
            {
                Entry target = all.FirstOrDefault(x => x.Category.Id + "\n" + x.Title == key);
                if (target == null) continue;
                var mi = new ToolStripMenuItem(target.Name) { BackColor = surface, ForeColor = text, ToolTipText = Skin.OneLine(target.Code) };
                mi.Click += async (s, ev) => await ExecuteEntry(target);
                m.Items.Add(mi);
                count++;
            }
            if (count == 0) m.Items.Add(new ToolStripMenuItem(Loc.T("(none yet)")) { Enabled = false });
            m.Show(btnRecent, new Point(0, btnRecent.Height));
        }

        void FindInConsole(bool ask)
        {
            if (ask)
            {
                string q = PromptText(Loc.T("Find in output:"), lastFind);
                if (q == null) return;
                lastFind = q;
            }
            if (lastFind.Length == 0) return;
            if (!execution.Find(lastFind)) status.Text = Loc.T("Nothing found: ") + lastFind;
        }

        void UpdateRpButton()
        {
            btnRp.Text = restorePointFirst ? Loc.T("Restore point first: ON") : Loc.T("Restore point first: OFF");
            btnRp.ForeColor = restorePointFirst ? accent : text;
            btnRp.FlatAppearance.BorderColor = restorePointFirst ? accent : Skin.Line;
        }

        static string AppVersion()
        {
            Version v = Assembly.GetExecutingAssembly().GetName().Version;
            return v.ToString(v.Revision > 0 ? 4 : (v.Build > 0 ? 3 : 2));
        }

        void StartGui(Entry e)
        {
            try
            {
                CommandRunner.Launch(e);

                status.Text = Loc.T("Opened: ") + e.Name;
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return;

                MessageBox.Show(this, Loc.F("Could not open {0}:\n{1}", e.Code, ex.Message), Loc.T("Launch failed"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {

                MessageBox.Show(this, Loc.F("Could not open {0}:\n{1}", e.Code, ex.Message), Loc.T("Launch failed"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void Copy()
        {
            if (selected == null) return;
            Skin.SetClipboard(this, CommandRunner.CopyText(selected));
            status.Text = Loc.T("Copied: ") + selected.Name;
        }

        void LaunchUrl(string value) { Skin.OpenUrl(this, value); }

        void OpenExternal(string exe)
        {
            try
            {
                var psi = new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) };
                if (!isAdmin) psi.Verb = "runas";
                Process.Start(psi);

            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return;   // UAC cancelled
                if (exe == "wt.exe" && (ex.NativeErrorCode == 2 || ex.NativeErrorCode == 1920))
                {
                    MessageBox.Show(this, Loc.T("Windows Terminal (wt.exe) is not installed on this PC."), Loc.T("Launch failed"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                MessageBox.Show(this, Loc.F("Could not open {0}:\n{1}", exe, ex.Message), Loc.T("Launch failed"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.F("Could not open {0}:\n{1}", exe, ex.Message), Loc.T("Launch failed"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        static bool HasVolatileSession()
        {
            return Program.RecentKeys.Count > 0 ||
                Program.GuidedSessions.Values.Any(g => g.Decisions.Count > 0 || g.Result != null);
        }
        void RestartAsAdmin()
        {
            if (execution.Busy)
            {
                MessageBox.Show(this, Loc.T("An operation is still running. Stop it or wait for it to finish before closing."), Loc.T("Busy"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (HasVolatileSession() && MessageBox.Show(this,
                GuideCatalog.L("Restarting as administrator opens a new empty session. Copy any results you need first. Continue?",
                    "Ponowne uruchomienie jako administrator otworzy nową, pustą sesję. Najpierw skopiuj potrzebne wyniki. Kontynuować?"),
                GuideCatalog.L("Session data", "Dane sesji"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" });

                Close();
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode != 1223) MessageBox.Show(this, ex.Message, Loc.T("Launch failed"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void SetLang(bool polish)
        {
            if (Loc.Pl == polish) return;
            if (execution.Busy)
            {
                MessageBox.Show(this, Loc.T("An operation is still running. Stop it or wait for it to finish before closing."), Loc.T("Busy"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Loc.Pl = polish;
            PrepareRestart();
            Program.SavedDash = null;
            Program.SavedDashStamp = DateTime.MinValue;
            Close();
        }

        // ---------- window rebuild (language / color): keep position, category, tab, console text and last command ----------
        void PrepareRestart()
        {
            Program.SavedBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Program.SavedState = WindowState;
            Program.SavedCategory = current != null && current.Id != "results" ? current.Id : lastCatalogId;
            Program.SavedCatalogCategory = lastCatalogId;
            Program.SavedTab = workspace.SelectedIndex;
            Program.SavedDash = lastDashOutput;
            Program.SavedDashStamp = dashStamp;
            Program.SavedConsole = execution.Snapshot();
            Program.SavedLastKey = lastEntry != null ? lastEntry.Category.Id + "\n" + lastEntry.Title : null;
            Program.SavedLastParam = lastParam;
            Program.Restart = true;
        }

        void RestoreSession()
        {
            if (Program.SavedConsole != null) { execution.Restore(Program.SavedConsole); Program.SavedConsole = null; }
            if (Program.SavedLastKey != null)
            {
                string key = Program.SavedLastKey;
                lastEntry = catalog.SelectMany(c => c.Entries).FirstOrDefault(x => x.Category.Id + "\n" + x.Title == key);
                if (lastEntry == null && reportEntry != null && reportEntry.Category.Id + "\n" + reportEntry.Title == key) lastEntry = reportEntry;
                lastParam = Program.SavedLastParam;
                Program.SavedLastKey = null;
                Program.SavedLastParam = null;
            }
            if (Program.SavedTab > 0) workspace.SelectedIndex = Program.SavedTab;
            Program.SavedTab = 0;
        }

        void ShowThemeMenu()
        {
            ContextMenuStrip m = PreparePopup(ref menuTheme, true);
            if (m == null) return;
            foreach (Theme t in Skin.Themes)
            {
                Theme th = t;
                var swatch = new Bitmap(16, 16);
                using (var g = Graphics.FromImage(swatch))
                {
                    g.Clear(th.IsLight ? th.Panel : th.Accent);
                    if (th.IsLight)
                    {
                        using (var ink = new SolidBrush(th.Accent)) g.FillRectangle(ink, 3, 10, 10, 3);
                        using (var pen = new Pen(th.Line)) g.DrawRectangle(pen, 0, 0, 15, 15);
                    }
                }
                var mi = new ToolStripMenuItem(th.Label, swatch) { BackColor = surface, ForeColor = text, Checked = th == Skin.Current };
                mi.Click += (s, e) => SetTheme(th);
                m.Items.Add(mi);
            }
            m.Show(btnTheme, new Point(0, btnTheme.Height));
        }

        void SetTheme(Theme t)
        {
            if (t == Skin.Current) return;
            if (execution.Busy)
            {
                MessageBox.Show(this, Loc.T("An operation is still running. Stop it or wait for it to finish before closing."), Loc.T("Busy"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            PrepareRestart(); // capture the old palette before switching its colors
            Skin.Apply(t);
            Close();
        }

        string PromptText(string label, string def)
        {
            using (var f = new Form())
            {
                f.Text = Loc.T("Input needed");
                Skin.ThemeCaption(f);
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.ShowInTaskbar = false;
                f.AutoScaleDimensions = new SizeF(96f, 96f);
                f.AutoScaleMode = AutoScaleMode.Dpi;
                f.ClientSize = new Size(480, 140);
                f.BackColor = surface;
                f.ForeColor = text;
                f.Font = new Font("Segoe UI", 9);
                var l = new Label { Left = 12, Top = 12, Width = 456, Height = 44, Text = label };
                var t = new TextBox { Left = 12, Top = 62, Width = 456, BackColor = bg, ForeColor = text, BorderStyle = BorderStyle.FixedSingle, Text = def ?? "" };
                var ok = Skin.Button(Loc.T("OK"), true);
                ok.AutoSize = false;
                ok.SetBounds(300, 100, 80, 30);
                ok.DialogResult = DialogResult.OK;
                var cancel = Skin.Button(Loc.T("Cancel"));
                cancel.AutoSize = false;
                cancel.SetBounds(388, 100, 80, 30);
                cancel.DialogResult = DialogResult.Cancel;
                f.Controls.Add(l);
                f.Controls.Add(t);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.AcceptButton = ok;
                f.CancelButton = cancel;
                if (f.ShowDialog(this) != DialogResult.OK) return null;
                string v = t.Text.Trim();
                return v.Length == 0 ? null : v;
            }
        }
    }
}
