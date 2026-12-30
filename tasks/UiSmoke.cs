// Test-only harness; compile against the actual portable Windows EXE, never ship it with Tools.
// No production data, screenshots of real hardware, repair commands, UAC, or persistent customer writes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using RepairToolkit;

static class UiSmoke
{
    const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    // Explicit synthetic names/addresses. Use local documentation/test net, never generate traffic.
    const string Fixture =
        "check.extended\t1\nadmin\t0\nwin.caption\tExample Windows\nwin.version\tTest build\nwin.arch\t64-bit\nwin.installed\t2026-01-01\nwin.uptimehours\t12\n" +
        "cpu.name\tExample CPU\ncpu.cores\t8\ncpu.threads\t16\ncpu.health\tOK\ncpu.load\t12\nacpi.temp\t41\nram.total\t32\nram.used\t8\nram.modules\t2\nram.slots\t4\nram.type\tDDR5 6000 MT/s\n" +
        "gpu.name\tExample GPU\ngpu.health\tOK\ngpu.util\t5\ndisk.util\t2\ndisk\tExample SSD|512|SSD NVMe|Healthy||\nreason.disk:1.telemetry\taccess|PermissionDenied\nvol\tC:|TEST|475.7|311.5\n" +
        "net.adapter\tExample adapter|Virtual network fixture\nnet.status\tUp\nnet.speed\t1 Gbps\nnet.ipv4\t192.0.2.10\nnet.gateway\t192.0.2.1\nnet.dns\t192.0.2.53\nnet.internet\tInternet\n" +
        "reboot\t0\ncheck.devices\t0\ncheck.shutdowns\t1\ncheck.whea\t0\ncheck.diskerrors\t0\ncheck.display\t0\ncheck.bugcheck\t0\ncheck.systemerrors\t12\nevent.system.1\tService Control Manager|7000|12|2026-12-26 17:00|2026-12-25 09:00|ExampleService|\n" +
        "check.appcrash\t0\ncheck.memoryrecords\t0\ncheck.defender\t1\ncheck.realtime\t1\ncheck.firewall.total\t3\ncheck.firewall.off\t0\nreason.check.smart\tunsupported|InvalidClass\nreason.gpu.temp\tnotapplicable\nwarn.scan\t0\nwarn.coverage\tpartial\n";

    static void Check(bool condition, string msg) { if (!condition) throw new InvalidOperationException(msg); }
    static T Field<T>(object source, string name) { return (T)source.GetType().GetField(name, Inst).GetValue(source); }
    static void SetProgram(string name, object value)
    { typeof(MainWindow).Assembly.GetType("RepairToolkit.Program").GetField(name, Stat).SetValue(null, value); }
    static object Call(object source, string name, params object[] args)
    { return source.GetType().GetMethod(name, Inst).Invoke(source, args); }

    static void Pump() { Application.DoEvents(); }
    static void Until(Func<bool> done, int milliseconds, string label)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!done() && watch.ElapsedMilliseconds < milliseconds) { Pump(); Thread.Sleep(10); }
        Pump(); Check(done(), label + " timed out");
    }

    // Exercise actual WinForms painting on the Windows runner. This checks control rendering
    // and nonempty output, not physical monitor/DPI appearance or pixel-perfect visual QA.
    static void Paint(Control c)
    {
        Check(c.Width > 10 && c.Height > 10, "Control has unusable bounds: " + c.Name);
        using (var bmp = new Bitmap(c.Width, c.Height))
        {
            c.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            Color first = bmp.GetPixel(0, 0);
            bool varied = false;
            for (int y = 0; y < bmp.Height && !varied; y += 7)
                for (int x = 0; x < bmp.Width && !varied; x += 7)
                    if (bmp.GetPixel(x, y).ToArgb() != first.ToArgb()) varied = true;
            Check(varied, "Control rendered a single flat color: " + c.GetType().Name);
        }
    }

    // Optional verified fixture previews; this harness is not part of the portable app.
    static readonly HashSet<string> Previewed = new HashSet<string>();
    static void Preview(Control c, string filename)
    {
        string directory = Environment.GetEnvironmentVariable("TOOLS_QA_PREVIEW_DIR");
        if (string.IsNullOrEmpty(directory) || !System.IO.Directory.Exists(directory) || !Previewed.Add(filename)) return;
        using (var bmp = new Bitmap(c.Width, c.Height))
        {
            c.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(System.IO.Path.Combine(directory, filename), System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    static void CheckCaption(Form window, Theme theme)
    {
        Check(window.ControlBox && window.FormBorderStyle != FormBorderStyle.None, "Native window chrome removed");
        Check(Skin.CaptionColorRef(Color.FromArgb(0x12, 0x34, 0x56)) == 0x563412, "DWM COLORREF channel order");
        bool active = Skin.ApplyNativeCaption(window, theme, true);
        bool inactive = Skin.ApplyNativeCaption(window, theme, false);
        if (active && inactive)
        {
            int value;
            if (DwmGetWindowAttribute(window.Handle, 35, out value, 4) == 0)
                Check(value == Skin.CaptionColorRef(theme.Bg), "Inactive caption color mismatch");
            Check(Skin.ApplyNativeCaption(window, theme, true), "Caption refresh failed");
            if (DwmGetWindowAttribute(window.Handle, 35, out value, 4) == 0)
                Check(value == Skin.CaptionColorRef(theme.Surface), "Active caption color mismatch");
            Console.WriteLine("CHECK: native DWM caption attributes accepted " + theme.Id);
        }
        else Console.WriteLine("CHECK: native frame fallback " + theme.Id);
    }

    static void CheckConsoleColors(MainWindow window)
    {
        var panel = Field<ExecutionPanel>(window, "execution");
        var output = Field<RichTextBox>(panel, "output");
        Check(output.BackColor.ToArgb() == Skin.ConsoleBg.ToArgb(), "Console background not themed");
        foreach (var spec in new[] {
            new { Text = "QA_THEME_NORMAL", Color = Skin.Text },
            new { Text = "QA_THEME_ERROR", Color = Skin.Red },
            new { Text = "QA_THEME_OK", Color = Skin.Ok },
            new { Text = "QA_THEME_WARNING", Color = Skin.Amber },
            new { Text = "QA_THEME_MUTED", Color = Skin.Muted } })
        {
            int offset = output.Text.IndexOf(spec.Text, StringComparison.Ordinal);
            Check(offset >= 0, "Console history lost: " + spec.Text);
            output.Select(offset, spec.Text.Length);
            Check(output.SelectionColor.ToArgb() == Skin.ReadableText(spec.Color, Skin.ConsoleBg, Skin.Text).ToArgb()
                && Skin.Contrast(output.SelectionColor, output.BackColor) >= 4.5,
                "Console palette not translated: " + spec.Text + " " + output.SelectionColor);
        }
        output.Select(output.TextLength, 0);
    }

    static void CheckCatalogLayout(MainWindow window, ListView list)
    {
        var grid = Field<Panel>(window, "gridPane");
        var header = Field<Panel>(window, "gridHeader");
        var details = Field<Panel>(window, "detailPane");
        var labels = Field<Label[]>(window, "gridHeaderLabels");
        Check(list.HeaderStyle == ColumnHeaderStyle.None && header.Visible && header.BackColor == Skin.Surface && labels.Length == 3, "Native or unthemed catalog header");
        Check(list.Columns.Cast<ColumnHeader>().Sum(col => col.Width) <= list.ClientSize.Width, "Horizontal catalog overflow");
        int x = 0;
        for (int i = 0; i < labels.Length; i++)
        {
            Check(labels[i].Left == x && labels[i].Width == list.Columns[i].Width && labels[i].Text == list.Columns[i].Text,
                "Catalog header and rows misaligned");
            x += labels[i].Width;
        }
        Check(grid.BackColor == Skin.Bg && details.BackColor == Skin.Panel && details.Padding.Left >= 10, "Details background/gutter not themed");
        Check(details.Dock == DockStyle.Right ? grid.Padding.Right >= 8 : grid.Padding.Bottom >= 8, "Missing catalog/detail gutter");
        using (var bmp = new Bitmap(header.Width, header.Height))
        {
            header.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            // No OS-painted header square in the unused trailing area.
            Color edge = bmp.GetPixel(bmp.Width - 1, 2);
            Check(edge.ToArgb() == Skin.Surface.ToArgb(), "Unthemed catalog header edge: " + edge);
        }
        using (var bmp = new Bitmap(grid.Width, grid.Height))
        {
            grid.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            Color edge = details.Dock == DockStyle.Right ? bmp.GetPixel(bmp.Width - 3, 5) : bmp.GetPixel(5, bmp.Height - 3);
            Check(edge.ToArgb() == Skin.Bg.ToArgb(), "Unthemed catalog/details separator: " + edge);
        }
    }

    static void TestDashboard(DashboardView dashboard)
    {
        var canvas = Field<Control>(dashboard, "canvas");
        var cards = ((IEnumerable)Field<object>(canvas, "cards")).Cast<object>().ToList();
        var hw = cards.First(c => Field<string>(c, "Title") == Loc.T("HARDWARE HEALTH"));
        var network = cards.First(c => Field<string>(c, "Title") == Loc.T("NETWORK"));
        var lines = ((IEnumerable)Field<object>(hw, "Lines")).Cast<object>().ToList();
        Check(lines.Any(l => Field<string>(l, "Text") == Loc.T("CPU core temperature") && Field<string>(l, "Right") == Loc.T("n/a")), "CPU temperature fabricated");
        Check(lines.Any(l => Field<string>(l, "Text") == Loc.T("ACPI thermal zone (not CPU core)") && Field<string>(l, "Right").Contains("41")), "ACPI reading missing");
        Check(lines.Any(l => Field<string>(l, "Text") == Loc.T("Restart as administrator for additional readings") && Field<string>(l, "Cmd") == "@admin"), "Elevation link missing");
        var nets = ((IEnumerable)Field<object>(network, "Lines")).Cast<object>().ToList();
        Check(nets.Any(l => Field<string>(l, "Right") == "192.0.2.10"), "IPv4 reading missing");
        Check(nets.Any(l => Field<string>(l, "Cmd") == "Latency and packet loss test (gateway and internet)"), "Manual latency link missing");
        Check(cards.First(c => Field<string>(c,"Title") == Loc.T("NEEDS ATTENTION")) != null, "Needs attention missing");
        var quick = Field<FlowLayoutPanel>(dashboard, "quickChoices");
        Check(quick.Controls.Cast<Button>().Count() == 6 && quick.Controls.Cast<Button>().Select(b => (string)b.Tag).SequenceEqual(GuideCatalog.Plans.Select(p => p.Id)), "Six symptom shortcuts missing");
        var iconSignatures = new HashSet<string>();
        foreach (Button b in quick.Controls.Cast<Button>())
        {
            var icon = b.Image as Bitmap;
            Check(icon != null && b.TextImageRelation == TextImageRelation.ImageBeforeText, "Missing symptom icon or image alignment");
            var signature = new System.Text.StringBuilder();
            int visiblePixels = 0;
            for (int y = 0; y < icon.Height; y++)
                for (int x = 0; x < icon.Width; x++)
                {
                    Color pixel = icon.GetPixel(x, y);
                    if (pixel.A > 0) visiblePixels++;
                    signature.Append(pixel.ToArgb().ToString("X8"));
                }
            Check(visiblePixels > 20 && iconSignatures.Add(signature.ToString()), "Blank or duplicate symptom icon");
            Check(b.Bottom <= quick.ClientSize.Height && b.Right <= quick.ClientSize.Width, "Symptom shortcut clipped in layout");
        }
        var overview = Field<Panel>(dashboard, "overviewPanel");
        var overviewButtons = overview.Controls[0].Controls.Cast<Button>().ToList();
        Check(overview.Visible && overviewButtons.Count == 2 &&
            overviewButtons.Select(b => (string)b.Tag).SequenceEqual(new[] { "PC overview (one screen)", "Hardware inventory (what this PC has)" }), "Overview/inventory shortcuts missing");
        var access = Field<Panel>(dashboard, "accessPanel");
        var accessButtons = access.Controls[0].Controls.Cast<Button>().ToList();
        Check(accessButtons.Select(b => (string)b.Tag).SequenceEqual(new[] { "Device Manager", "Open Windows Update", "Flush DNS cache", "Restart graphics driver" }), "Quick access shortcuts missing");
        Check(accessButtons.All(b => b.Enabled && b.Right <= access.Controls[0].ClientSize.Width && b.Bottom <= access.Controls[0].ClientSize.Height), "Quick access clipped");
        dashboard.SetLoading();
        dashboard.SetPartialData(DashData.Parse("pc.name\tProgress fixture\n"));
        var partialCards = ((IEnumerable)Field<object>(canvas, "cards")).Cast<object>().ToList();
        var partialLines = ((IEnumerable)Field<object>(partialCards.First(c => Field<string>(c, "Title") == Loc.T("NEEDS ATTENTION")), "Lines")).Cast<object>();
        Check(partialLines.Any(l => Field<string>(l, "Text") == Loc.T("Checks not finished")), "Partial readings misrepresented as completed scan");
        Check(overviewButtons.All(b => b.Enabled), "Overview/inventory shortcuts disabled during collection");
        dashboard.SetData(DashData.Parse("pc.name\tProgress fixture\ndashboard.incomplete\t1\nwarn.scan\t0\n"), DateTime.Now);
        Check(Field<Label>(dashboard, "stamp").Text == Loc.T("Partial snapshot - refresh to retry") && Field<Button>(dashboard, "refresh").Enabled, "Incomplete refresh cannot be retried");
        dashboard.SetData(DashData.Parse(Fixture), DateTime.Now);
        Paint(dashboard);
        Preview(dashboard, "Tools_7.4.6_" + (Skin.IsLight ? "Light" : "Dark") + "_Dashboard_fixture.png");
    }

    static void TestDialog(MainWindow owner)
    {
        using (var dialog = new DiagnosticDialog(null, null, DashData.Parse(Fixture)))
        {
            dialog.Show(owner); Pump();
            Check(dialog.BackColor == Skin.Bg && dialog.ForeColor == Skin.Text, "Diagnostic dialog palette mismatch");
            CheckCaption(dialog, Skin.Current);
            var list = Field<ListView>(dialog, "list");
            var filter = Field<ComboBox>(dialog, "filter");
            var details = Field<TextBox>(dialog, "details");
            Check(filter.SelectedIndex == 0 && list.Items.Count >= 2, "Actionable default missing");
            Check(list.Items.Cast<ListViewItem>().All(i => DiagnosticEngine.Actionable((DiagnosticFinding)i.Tag)), "Nonactionable rows in default view");
            Check(list.Items.Cast<ListViewItem>().All(i => Skin.Contrast(i.ForeColor, Skin.Panel) >= 4.5), "Diagnostic row text low contrast");
            Check(details.Text.Length > 0, "No diagnostic details");
            Paint(dialog);
            filter.SelectedIndex = 1; Pump();
            Check(list.Items.Count > 0 && list.Items.Cast<ListViewItem>().All(i => ((DiagnosticFinding)i.Tag).State == FindingState.Passed), "Passed filter incorrect");
            filter.SelectedIndex = 2; Pump();
            Check(list.Items.Count > 0 && list.Items.Cast<ListViewItem>().All(i => DiagnosticEngine.Unverified((DiagnosticFinding)i.Tag)), "Unverified filter incorrect");
            Check(list.Items.Cast<ListViewItem>().Any(i => ((DiagnosticFinding)i.Tag).Id == "cpu.temp"), "Missing CPU unsupported row");
            filter.SelectedIndex = 3; Pump();
            Check(list.Items.Count > 0 && list.Items.Cast<ListViewItem>().All(i => ((DiagnosticFinding)i.Tag).State == FindingState.Information), "Context filter incorrect");
            filter.SelectedIndex = 4; Pump();
            Check(list.Items.Count == DiagnosticEngine.Evaluate(DashData.Parse(Fixture), true).Count, "All results filter incomplete");
            Check(typeof(DiagnosticDialog).GetField("useBefore", Inst) == null && typeof(DiagnosticDialog).GetField("useAfter", Inst) == null, "Removed service capture remains");
            dialog.Close(); Pump();
        }
    }

    static void TestGuided(MainWindow owner)
    {
        var all = Catalog.Load().SelectMany(c => c.Entries).ToList();
        var session = new GuideSession(GuideCatalog.Find("network"));
        using (var g = new GuidedDiagnosticDialog(session, t => all.FirstOrDefault(e => e.Title == t),
            t => Task.FromResult(new GuideRunResult(@"{\rtf1\ansi QA_GUIDE}", "Synthetic test status", true)), null))
        {
            g.Show(owner); Pump();
            CheckCaption(g, Skin.Current);
            Check(g.BackColor == Skin.Bg && Field<RichTextBox>(g, "output").BackColor == Skin.ConsoleBg, "Guide palette mismatch");
            var run = Field<Button>(g, "run");
            var expected = Field<Button>(g, "expected");
            var problem = Field<Button>(g, "problem");
            var unknown = Field<Button>(g, "unknown");
            Check(!expected.Enabled && !problem.Enabled && unknown.Enabled, "Must classify only after execution");
            run.PerformClick(); Pump();
            Check(expected.Enabled && problem.Enabled && Field<RichTextBox>(g, "output").Text.Contains("QA_GUIDE"), "Guide output");
            problem.PerformClick(); Pump();
            Check(session.Current.Id == "device" && session.Decisions.Count == 1, "Adaptive branch");
            Field<Button>(g, "back").PerformClick(); Pump();
            Check(session.Current.Id == "adapter" && !expected.Enabled, "Back resets evidence");
            Paint(g); Preview(g, "Tools_7.4.6_" + (Skin.IsLight ? "Light" : "Dark") + "_Guided_fixture.png"); g.Close(); Pump();
        }
    }
    static void TestConsole(MainWindow window)
    {
        var panel = Field<ExecutionPanel>(window, "execution");
        Field<WorkspaceTabs>(window,"workspace").SelectedTab = Field<WorkspacePage>(window, "consoleTab");
        var output = Field<RichTextBox>(panel, "output");
        var stop = Field<Button>(panel, "stop");
        var e = new Entry { Title = "Safe UI QA command", TitlePl = "Bezpieczny test UI", Risk = "safe", Shell = "PowerShell", Code = "Write-Output ('QA_'+'TOKEN')" };
        Task task = panel.Start(e, e.Code, null, false, null);
        Until(() => task.IsCompleted, 15000, "Console command"); task.GetAwaiter().GetResult();
        Check(!panel.Busy && panel.LastRunCompleted && output.Text.Contains("QA_TOKEN"), "Console did not receive output");
        Check(panel.Find("QA_TOKEN"), "Console find failed");
        var snap = panel.Snapshot();
        panel.Restore(snap);
        Check(output.Text.Contains("QA_TOKEN"), "Console snapshot lost output");
        Check(!Field<Panel>(panel, "resultPanel").Visible, "Unrecognized output interpreted");
        var stopped = ConsoleFinding.Evaluate("Print Spooler status", "Name Status StartType\r\nSpooler Stopped Automatic", 0, false);
        Check(stopped != null && stopped.Id == "spooler.stopped" && stopped.Attention, "Stopped spooler summary missing");
        Check(ConsoleFinding.Evaluate("Print Spooler status", "\uFEFFSpooler Running Automatic", 0, false).Id == "spooler.running", "Running spooler summary missing");
        Check(ConsoleFinding.Evaluate("Print Spooler status", "Spooler Stopped Automatic", 1, false) == null &&
              ConsoleFinding.Evaluate("Print Spooler status", "Spooler Stopped Automatic", 0, true) == null &&
              ConsoleFinding.Evaluate("Print Spooler status", "The service was not found", 0, false) == null &&
              ConsoleFinding.Evaluate("Print Spooler status", "Spooler Stopped Automatic\nSpooler Running Automatic", 0, false) == null,
              "Ambiguous or failed output interpreted");
        Check(ConsoleFinding.Evaluate("Devices with errors", "Devices with reported errors:\nBluetooth 28", 0, false).Id == "devices.errors", "Device error summary missing");
        Check(ConsoleFinding.Evaluate("Devices with errors", "Devices with reported errors:\nDisabled (22) or non-present (45) devices (can be intentional):\nDisabled 22", 0, false) == null, "Context device became error");
        Check(ConsoleFinding.Evaluate("Check for a pending reboot", "Reboot pending: Windows Update", 0, false).Id == "reboot.pending", "Pending restart summary missing");
        var fixtureEntry = new Entry { Title = "Print Spooler status", TitlePl = "Stan bufora", Risk = "safe", Shell = "PowerShell", Code = "Write-Output 'Spooler Stopped Automatic'" };
        // Synthetic read-only output is the only command executed here; the follow-up click navigates, never repairs.
        var fixtureTask = panel.Start(fixtureEntry, fixtureEntry.Code, null, false, null);
        Until(() => fixtureTask.IsCompleted, 15000, "Console summary fixture"); fixtureTask.GetAwaiter().GetResult();
        var summarySnapshot = panel.Snapshot();
        Check(summarySnapshot.Result != null && Field<Panel>(panel, "resultPanel").Visible &&
              Field<ResultSummaryControl>(panel, "resultText").Summary.Contains("Spooler Stopped Automatic"),
              "Live summary evidence missing. Visible=" + Field<Panel>(panel, "resultPanel").Visible +
              ", finding=" + (summarySnapshot.Result == null ? "(none)" : summarySnapshot.Result.Id) +
              ", state=" + Field<Label>(panel, "state").Text + ", raw fixture output=" + output.Text +
              ", summary=" + Field<ResultSummaryControl>(panel, "resultText").Summary);
        panel.Restore(summarySnapshot);
        Task threadUpdate = Task.Run(() => Call(panel, "SetResult", stopped));
        Until(() => threadUpdate.IsCompleted, 10000, "Worker-thread summary dispatch"); threadUpdate.GetAwaiter().GetResult();
        Check(Field<Panel>(panel, "resultPanel").Visible && Field<ResultSummaryControl>(panel, "resultText").Summary.Contains("Spooler Stopped Automatic"), "Summary not restored");
        Paint(Field<ResultSummaryControl>(panel, "resultText"));
        var follow = Field<FlowLayoutPanel>(panel, "followupBar").Controls.Cast<Button>().First();
        Check((string)follow.Tag == "Restart print spooler", "Follow-up target mismatch");
        follow.PerformClick(); Pump();
        Check(!panel.Busy && Field<Entry>(window, "selected").Title == "Restart print spooler", "Follow-up did not select tool safely");
        Field<WorkspaceTabs>(window,"workspace").SelectedTab = Field<WorkspacePage>(window, "consoleTab");
        Preview(panel, "Tools_7.4.6_" + (Skin.IsLight ? "Light" : "Dark") + "_Result_fixture.png");
        Paint(panel);

        e.Code = "$value = Read-Host 'QA input'; Write-Output ('ROUNDTRIP_' + $value)";
        Task unicode = panel.Start(e, e.Code, null, false, null);
        var send = Field<Button>(panel, "send");
        var input = Field<TextBox>(panel, "input");
        Until(() => panel.Busy && send.Enabled, 10000, "Unicode stdin ready");
        string path = "Zażółć gęślą jaźń – 工具";
        input.Text = path; send.PerformClick();
        Until(() => unicode.IsCompleted, 15000, "Unicode stdin");
        unicode.GetAwaiter().GetResult();
        Check(panel.LastRunCompleted && output.Text.Contains("ROUNDTRIP_" + path), "Unicode stdin round trip failed");
        string tempBase = System.IO.Path.GetFullPath(System.IO.Path.GetTempPath());
        string fixture = System.IO.Path.Combine(tempBase, "ToolsUiBackup_" + Guid.NewGuid().ToString("N"));
        Check(System.IO.Path.GetFullPath(fixture).StartsWith(tempBase, StringComparison.OrdinalIgnoreCase), "Unsafe test fixture location");
        System.IO.Directory.CreateDirectory(fixture);
        try
        {
            string src = System.IO.Path.Combine(fixture, "źródło");
            string dest = System.IO.Path.Combine(fixture, "cel");
            System.IO.Directory.CreateDirectory(src); System.IO.Directory.CreateDirectory(dest);
            System.IO.File.WriteAllText(System.IO.Path.Combine(src, "próba_工具.txt"), "QA_FIXTURE");
            var backup = Catalog.Load().SelectMany(c => c.Entries).First(x => x.Title == "Back up selected files and folders");
            Task copying = panel.Start(backup, backup.Code, null, false, null);
            Until(() => panel.Busy && send.Enabled && output.Text.Contains("Enter absolute paths"), 15000, "Backup source prompt");
            input.Text = src; send.PerformClick();
            Until(() => output.Text.Contains("Enter an existing destination"), 15000, "Backup destination prompt");
            input.Text = dest; send.PerformClick();
            Until(() => output.Text.Contains("No files have been created"), 15000, "Backup preview");
            Check(System.IO.Directory.GetFileSystemEntries(dest).Length == 0, "Backup wrote before confirmation");
            input.Text = "COPY"; send.PerformClick();
            Until(() => copying.IsCompleted, 15000, "Backup copy");
            copying.GetAwaiter().GetResult();
            var files = System.IO.Directory.GetFiles(dest, "*.txt", System.IO.SearchOption.AllDirectories);
            Check(panel.LastRunCompleted && files.Length == 1 && System.IO.File.ReadAllText(files[0]) == "QA_FIXTURE" &&
                System.IO.Path.GetFileName(files[0]) == "próba_工具.txt", "Embedded backup fixture failed");
        }
        finally { if (System.IO.Directory.Exists(fixture)) System.IO.Directory.Delete(fixture, true); }
        e.Code = "Write-Output ('READY_'+'STOP'); Start-Sleep -Seconds 30";
        Task cancelled = panel.Start(e, e.Code, null, false, null);
        Until(() => panel.Busy && stop.Enabled, 10000, "Console stop button");
        stop.PerformClick();
        Until(() => cancelled.IsCompleted, 15000, "Console cancel"); cancelled.GetAwaiter().GetResult();
        Check(!panel.Busy && !panel.LastRunCompleted && output.Text.Contains(Loc.T("[stopped]")), "Cancel state missing");
    }

    static void Scenario(Theme theme, bool polish, bool runConsole)
    {
        Console.WriteLine("START: WinForms scenario " + theme.Id + "/" + (polish ? "PL" : "EN"));
        Skin.Apply(theme); Loc.Pl = polish;
        SetProgram("SavedDash", Fixture); SetProgram("SavedDashStamp", DateTime.Now);
        SetProgram("SavedCategory", null); SetProgram("SavedCatalogCategory", null); SetProgram("SavedTab", 0);
        using (var window = new MainWindow())
        {
            window.ShowInTaskbar = false; window.Show(); Pump();
            Check(window.MaximizeBox && window.MinimizeBox, "Native maximize/minimize disabled");
            CheckCaption(window, theme);
            Check(window.BackColor == theme.Bg && window.ForeColor == theme.Text, "Main window palette mismatch");
            Check(Skin.IsLight == (theme.Id == "light"), "Light theme not a distinct palette");
            var nav = Field<TreeView>(window,"nav");
            var ws = Field<WorkspaceTabs>(window,"workspace");
            var dashboard = Field<DashboardView>(window,"dashboard");
            var search = Field<TextBox>(window,"search");
            var list = Field<ListView>(window,"list");
            Check(nav.Nodes.Count > 1 && ((Category)nav.Nodes[0].Tag).Id == "dashboard", "Dashboard navigation root missing");
            Check(ws.TabPages.Count == 2 && dashboard.Visible, "Incorrect workspace");
            Console.WriteLine("CHECK: Dashboard");
            TestDashboard(dashboard);
            var overviewPanel = Field<Panel>(dashboard, "overviewPanel");
            foreach (Button b in overviewPanel.Controls[0].Controls)
            {
                b.PerformClick(); Pump();
                Check(list.Visible && list.SelectedItems.Count == 1 && ((Entry)list.SelectedItems[0].Tag).Title == (string)b.Tag, "Overview shortcut navigation failed");
                Call(window, "GoToCategory", "dashboard"); Pump();
            }
            var workstationGroup = nav.Nodes.Cast<TreeNode>().Single(n => n.Name == "Workstation");
            Check(!workstationGroup.IsExpanded && workstationGroup.Nodes.Count == 3, "Workstation setup is not collapsed/separated by default");
            foreach (string os in new[] { "10", "11" })
            {
                Call(window, "GoToCategory", "workstation" + os); Pump();
                Check(list.Items.Count == 7 && list.Items.Cast<ListViewItem>().All(item => ((Entry)item.Tag).Title.StartsWith("Windows " + os + ": ")), "Wrong OS setup list");
            }
            Check(!Field<List<Category>>(window, "catalog").Any(c => c.Id == "start" || c.Entries.Any(e => e.Title == "Performance options" || e.Title.StartsWith("Self-test: long command"))), "Removed tool remains in catalog");
            Console.WriteLine("CHECK: guided and navigation");
            TestGuided(window);

            Call(window, "GoToCategory", "drivers"); Pump();
            Check(list.Visible && list.Items.Count > 1 && ((Entry)list.Items[0].Tag).Title == "Device Manager", "Driver catalog navigation failed");
            Check(list.Items[0].Text == ((Entry)list.Items[0].Tag).Name, "Wrong localization");
            Paint(list);
            foreach (var category in Field<List<Category>>(window, "catalog").Where(c => c.Entries.Count > 0))
            {
                Call(window, "GoToCategory", category.Id); Pump();
                Check(list.Items.Cast<ListViewItem>().Select(item => (Entry)item.Tag).SequenceEqual(category.Entries),
                      "Incomplete catalog category: " + category.Id);
            }
            Call(window, "GoToCategory", "network"); Pump();
            list.Items[0].Selected = true; Pump();
            Check(typeof(MainWindow).GetField("btnFavorites", Inst) == null, "Removed Favorites button still exists");
            foreach (string[] spec in new[] { new[] { "ShowRecent", "menuRecent" }, new[] { "ShowThemeMenu", "menuTheme" } })
            {
                ContextMenuStrip priorMenu = null;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    Call(window, spec[0]); Pump();
                    var menu = Field<ContextMenuStrip>(window, spec[1]);
                    Check(menu.Visible && menu.Items.Count > 0, "Dynamic menu did not open: " + spec[0]);
                    if (priorMenu != null) Check(Object.ReferenceEquals(priorMenu, menu), "Dynamic menu not reused");
                    priorMenu = menu;
                    menu.Close(); Pump();
                    Check(!menu.IsDisposed && !menu.Visible, "Dynamic menu disposed during close");
                }
            }
            Call(window, "GoToCategory", "gpu"); Pump();
            Check(list.Items.Cast<ListViewItem>().Any(item => ((Entry)item.Tag).Title == "Restart graphics driver"), "GPU restart missing from catalog");
            const string advancedGpu = "Monitors (manufacturer, model, year)";
            Check(list.Items.Cast<ListViewItem>().Any(item => ((Entry)item.Tag).Title == advancedGpu), "Advanced GPU tool missing by default");
            Console.WriteLine("CHECK: search and selected tool");
            search.Text = Loc.Pl ? "czarny ekran" : "black screen"; Pump();
            Check(list.Items.Count > 0 && ((Entry)list.Items[0].Tag).Title == "Restart graphics driver", "Symptom search ranking failed");
            var detailText = Field<RichTextBox>(window,"detailBox");
            Check(detailText.Visible && detailText.Text.Contains("Win + Ctrl + Shift + B") && detailText.Text.Contains(((Entry)list.Items[0].Tag).Name), "Selected tool detail missing");
            Check(detailText.ReadOnly && detailText.WordWrap && detailText.BorderStyle == BorderStyle.None && detailText.BackColor == Skin.Panel, "Selected tool styling is not themed");
            string section = Loc.Pl ? "CO ZROBI" : "WHAT IT DOES";
            int sectionAt = detailText.Text.IndexOf(section, StringComparison.Ordinal);
            Check(sectionAt >= 0, "Details section missing");
            detailText.Select(sectionAt, section.Length);
            Check(detailText.SelectionFont.Bold && detailText.SelectionColor.ToArgb() == Skin.ReadableText(Skin.Accent, Skin.Panel, Skin.Text).ToArgb(), "Detail heading contrast/style lost");
            detailText.Select(0, 0);
            Check(detailText.SelectionFont.Bold && detailText.SelectionFont.Size >= 12f, "Tool title not prominent");
            CheckCatalogLayout(window, list);
            var prior = (Entry)list.Items[0].Tag;
            var risky = Field<List<Category>>(window, "catalog").SelectMany(c => c.Entries)
                .First(e => e.Admin && (e.Risk == "danger" || e.Risk == "caution") && !String.IsNullOrEmpty(e.UndoText));
            Call(window, "ShowEntry", risky); Pump();
            Check(detailText.Text.Contains(risky.Name) && detailText.Text.Contains(risky.UndoText) &&
                detailText.Text.Contains(Loc.T("Administrator required")), "Admin/recovery details lost");
            Call(window, "ShowEntry", prior); Pump();
            Check(!detailText.Text.Contains(risky.UndoText), "Previous selection leaked into details");
            var purposes = Field<ComboBox>(window,"purposeFilter");
            int all = list.Items.Count;
            purposes.SelectedIndex = 2; Pump();
            Check(list.Items.Count > 0 && list.Items.Cast<ListViewItem>().Any(item => ((Entry)item.Tag).Title == "Restart graphics driver"), "Action filter lost graphics shortcut");
            purposes.SelectedIndex = 0; Pump(); Check(list.Items.Count == all, "All filter lost results");
            // Exercise the native painting window while the list shrinks and grows.
            for (int repeat = 0; repeat < 3; repeat++)
            {
                search.Text = Loc.Pl ? "czarny ekran" : "black screen";
                purposes.SelectedIndex = 2; list.Refresh(); Pump();
                purposes.SelectedIndex = 0; list.Refresh(); Pump();
                search.Text = "zzzzzzzz-no-match"; list.Refresh(); Pump();
                search.Text = Loc.Pl ? "czarny ekran" : "black screen"; list.Refresh(); Pump();
            }
            Check(list.Items.Count == all, "Repeated filtering lost rows");
            Check(ToolSearch.Normalize("Zażółć gęślą jaźń") == "zazolc gesla jazn", "Polish normalization failed");
            Check(nav.Nodes.Cast<TreeNode>().SelectMany(n => n.Nodes.Cast<TreeNode>()).Any(n => n.Tag is Category && ((Category)n.Tag).Id == "printers"), "Search hid other categories");
            Preview(window, "Tools_7.4.6_" + (theme.IsLight ? "Light" : "Dark") + "_Search_fixture.png");
            search.Text = advancedGpu; Pump();
            Check(list.Items.Cast<ListViewItem>().Any(item => ((Entry)item.Tag).Title == advancedGpu), "Search did not find advanced GPU tool");
            search.Clear(); Pump(); Call(window, "GoToCategory", "gpu"); Pump();
            Call(window, "GoToCategory", "drivers"); Pump();
            search.Text = "zzzzzzzzzzz-no-tool"; Pump();
            Check(list.Items.Count == 0 && !Field<Button>(window,"run").Enabled, "Search no-results not safe");
            search.Text = "Device Manager"; Pump();
            Check(list.Items.Count > 0 && list.Items.Cast<ListViewItem>().Any(i => ((Entry)i.Tag).Title == "Device Manager"), "Search did not return expected tool");
            search.Clear(); Pump();
            Call(window, "GoToCategory", "gpu"); Pump();
            window.WindowState = FormWindowState.Normal;
            window.Size = new Size(1000, 620); Pump();
            var host = Field<Panel>(window, "listHost");
            var detailsPane = Field<Panel>(window, "detailPane");
            Check(detailsPane.Visible && (host.ClientSize.Width < 805 ? detailsPane.Dock == DockStyle.Bottom : detailsPane.Dock == DockStyle.Right), "Responsive tool details mode incorrect");
            CheckCatalogLayout(window, list);
            window.Size = new Size(1320, 840); Pump();
            CheckCatalogLayout(window, list);
            Call(window, "GoToCategory", "changelog"); Pump();
            var reference = Field<RichTextBox>(window, "reference");
            Check(reference.Visible && reference.Text.Contains("7.4.6"), "Versioned changelog missing");
            Call(window, "GoToCategory", "dashboard"); Pump();
            Check(dashboard.Visible && ws.SelectedTab == Field<WorkspacePage>(window,"catalogTab"), "Dashboard return failed");
            Console.WriteLine("CHECK: diagnostic dialog");
            TestDialog(window);
            if (runConsole)
            {
                var timeoutEntry = new Entry { Title = "QA partial", Shell = "PowerShell", Risk = "safe", Code = "Write-Output (\"pc.name\" + [char]9 + \"QA fixture\"); Start-Sleep -Seconds 30" };
                string streamed = null;
                string timed = CommandRunner.RunDashboard(timeoutEntry, 7000, System.Threading.CancellationToken.None, value => streamed = value);
                Check(streamed != null && streamed.Contains("QA fixture") && timed != null &&
                    DashData.Parse(timed).Get("dashboard.incomplete") == "1" && DashData.Parse(timed).Get("pc.name") == "QA fixture", "Slow provider lost partial Dashboard data");
                timeoutEntry.Code = "Write-Output (\"pc.name\" + [char]9 + \"QA fixture\"); Write-Output (\"warn.scan\" + [char]9 + \"1\")";
                string finished = CommandRunner.RunDashboard(timeoutEntry, 15000, System.Threading.CancellationToken.None, null);
                Check(finished != null && DashData.Parse(finished).Get("warn.scan") == "1" && DashData.Parse(finished).Get("dashboard.incomplete") == "", "Complete reply labelled partial");
                Console.WriteLine("CHECK: console");
                TestConsole(window);
                // Exercise the same link handler used by Dashboard and the Knowledge Base with harmless fixture code.
                var reportEntry = Field<Entry>(window, "reportEntry");
                string originalReportCode = reportEntry.Code;
                try
                {
                    reportEntry.Code = "Write-Output 'QA_REFERENCE_REPORT'";
                    var reportTask = (Task)Call(window, "FollowReferenceEntry", reportEntry);
                    Until(() => reportTask.IsCompleted, 15000, "Reference report");
                    reportTask.GetAwaiter().GetResult();
                    var panel = Field<ExecutionPanel>(window, "execution");
                    Check(Field<RichTextBox>(panel, "output").Text.Contains("QA_REFERENCE_REPORT"), "Hidden report link did not execute");
                }
                finally { reportEntry.Code = originalReportCode; }
            }
            // Closing the parent while a drop-down is open must also be safe.
            Call(window, "GoToCategory", "network"); Pump();
            Call(window, "ShowRecent"); Pump();
            var activeMenu = Field<ContextMenuStrip>(window, "menuRecent");
            System.Threading.CancellationToken dashboardToken = System.Threading.CancellationToken.None;
            if (runConsole)
            {
                var slowDash = new Entry { Title = "Synthetic slow dashboard", Shell = "PowerShell", Risk = "safe", Code = "Write-Output (\"pc.name\" + [char]9 + \"QA progressive\"); Start-Sleep -Seconds 30" };
                window.GetType().GetField("dashEntry", Inst).SetValue(window, slowDash);
                Call(window, "RefreshDashboard"); Pump();
                var source = Field<System.Threading.CancellationTokenSource>(window, "dashCancellation");
                Check(source != null && Field<bool>(window, "dashBusy"), "Synthetic dashboard did not start");
                dashboardToken = source.Token;
                Thread.Sleep(500); Pump();
            }
            window.Close(); Pump();
            if (runConsole)
            {
                Check(dashboardToken.IsCancellationRequested, "Dashboard collector was not cancelled with parent close");
                Until(() => !Field<bool>(window, "dashBusy"), 10000, "Cancelled dashboard collector");
            }
            window.ReleaseMenus();
            Check(activeMenu.IsDisposed, "Menu was not released after the form closed");
        }
        Console.WriteLine("PASS: actual WinForms scenario " + theme.Id + "/" + (polish ? "PL" : "EN"));
    }

    static void TestRebuild()
    {
        Skin.Apply(Skin.Themes[0]); Loc.Pl = false;
        SetProgram("SavedDash", Fixture); SetProgram("SavedDashStamp", DateTime.Now);
        SetProgram("SavedCategory", null); SetProgram("SavedCatalogCategory", null); SetProgram("SavedTab", 0);
        SetProgram("Restart", false);
        var recentKeys = new List<string> { "Device Manager" }; SetProgram("RecentKeys", recentKeys);
        using (var first = new MainWindow())
        {
            first.ShowInTaskbar = false; first.Show(); Pump();
            Call(first, "GoToCategory", "gpu"); Pump();
            var execution = Field<ExecutionPanel>(first, "execution");
            Call(execution, "AppendColored", "\nQA_THEME_NORMAL\n", Skin.Text);
            Call(execution, "AppendColored", "QA_THEME_ERROR\n", Skin.Red);
            Call(execution, "AppendColored", "QA_THEME_OK\n", Skin.Ok);
            Call(execution, "AppendColored", "QA_THEME_WARNING\n", Skin.Amber);
            Call(execution, "AppendColored", "QA_THEME_MUTED\n", Skin.Muted);
            CheckConsoleColors(first);
            Call(first, "SetLang", true); Pump();
            first.ReleaseMenus();
        }
        Check(Loc.Pl && recentKeys.Contains("Device Manager"), "Language rebuild lost session");
        using (var second = new MainWindow())
        {
            second.ShowInTaskbar = false; second.Show(); Pump();
            Check(Field<Category>(second, "current").Id == "gpu", "Language rebuild lost category");
            Call(second, "ShowThemeMenu"); Pump();
            var themeMenu = Field<ContextMenuStrip>(second, "menuTheme");
            Check(themeMenu.Visible && themeMenu.Items.Count == Skin.Themes.Length, "Theme menu failed");
            themeMenu.Items[Skin.Themes.Length - 1].PerformClick(); Pump();
            second.ReleaseMenus();
        }
        Check(Skin.IsLight && recentKeys.Contains("Device Manager"), "Light theme rebuild lost notes or palette");
        using (var third = new MainWindow())
        {
            third.ShowInTaskbar = false; third.Show(); Pump();
            Check(Field<Category>(third, "current").Id == "gpu", "Theme rebuild lost category");
            CheckConsoleColors(third);
            CheckCaption(third, Skin.Current);
            Call(third, "ShowThemeMenu"); Pump();
            Field<ContextMenuStrip>(third, "menuTheme").Items[1].PerformClick(); Pump(); third.ReleaseMenus();
        }
        Check(!Skin.IsLight && Skin.Current.Id == "magenta", "Could not return from light to dark");
        using (var fourth = new MainWindow())
        {
            fourth.ShowInTaskbar = false; fourth.Show(); Pump();
            CheckConsoleColors(fourth);
            CheckCaption(fourth, Skin.Current);
            fourth.Close(); Pump(); fourth.ReleaseMenus();
        }
        recentKeys.Clear(); SetProgram("Restart", false);
        Console.WriteLine("PASS: actual language and theme rebuild preserve session/category and close menus safely.");
    }
    [STAThread]
    static int Main()
    {
        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool first = true;
            foreach (Theme theme in Skin.Themes)
                foreach (bool polish in new[] { false, true })
                {
                    Scenario(theme, polish, first || (theme.IsLight && !polish));
                    first = false;
                }
            TestRebuild();
            Console.WriteLine("PASS: 12 live WinForms UI scenarios and safe console execution/cancel.");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine("FAIL: " + ex.ToString()); return 1; }
    }
}
