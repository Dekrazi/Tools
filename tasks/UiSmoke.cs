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
        Paint(dashboard);
    }

    static void TestDialog(MainWindow owner)
    {
        using (var dialog = new DiagnosticDialog(null, null, DashData.Parse(Fixture)))
        {
            dialog.Show(owner); Pump();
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
            dialog.Close(); Pump();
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
        Check(!panel.Busy && output.Text.Contains("QA_TOKEN"), "Console did not receive output");
        Check(panel.Find("QA_TOKEN"), "Console find failed");
        var snap = panel.Snapshot();
        panel.Restore(snap);
        Check(output.Text.Contains("QA_TOKEN"), "Console snapshot lost output");
        Paint(panel);

        e.Code = "Write-Output ('READY_'+'STOP'); Start-Sleep -Seconds 30";
        Task cancelled = panel.Start(e, e.Code, null, false, null);
        Until(() => panel.Busy && stop.Enabled, 10000, "Console stop button");
        stop.PerformClick();
        Until(() => cancelled.IsCompleted, 15000, "Console cancel"); cancelled.GetAwaiter().GetResult();
        Check(!panel.Busy && output.Text.Contains(Loc.T("[stopped]")), "Cancel state missing");
    }

    static void Scenario(Theme theme, bool polish, bool runConsole)
    {
        Skin.Apply(theme); Loc.Pl = polish;
        SetProgram("SavedDash", Fixture); SetProgram("SavedDashStamp", DateTime.Now);
        SetProgram("SavedCategory", null); SetProgram("SavedCatalogCategory", null); SetProgram("SavedTab", 0);
        using (var window = new MainWindow())
        {
            window.ShowInTaskbar = false; window.Show(); Pump();
            var nav = Field<TreeView>(window,"nav");
            var ws = Field<WorkspaceTabs>(window,"workspace");
            var dashboard = Field<DashboardView>(window,"dashboard");
            var search = Field<TextBox>(window,"search");
            var list = Field<ListView>(window,"list");
            Check(nav.Nodes.Count > 1 && ((Category)nav.Nodes[0].Tag).Id == "dashboard", "Dashboard navigation root missing");
            Check(ws.TabPages.Count == 2 && dashboard.Visible, "Incorrect workspace");
            TestDashboard(dashboard);

            Call(window, "GoToCategory", "drivers"); Pump();
            Check(list.Visible && list.Items.Count > 1 && ((Entry)list.Items[0].Tag).Title == "Device Manager", "Driver catalog navigation failed");
            Check(list.Items[0].Text == ((Entry)list.Items[0].Tag).Name, "Wrong localization");
            Paint(list);
            search.Text = "zzzzzzzzzzz-no-tool"; Pump();
            Check(list.Items.Count == 0 && !Field<Button>(window,"run").Enabled, "Search no-results not safe");
            search.Text = "Device Manager"; Pump();
            Check(list.Items.Count > 0 && list.Items.Cast<ListViewItem>().Any(i => ((Entry)i.Tag).Title == "Device Manager"), "Search did not return expected tool");
            search.Clear(); Pump();
            Call(window, "GoToCategory", "changelog"); Pump();
            var reference = Field<RichTextBox>(window, "reference");
            Check(reference.Visible && reference.Text.Contains("7.3.1"), "Versioned changelog missing");
            Call(window, "GoToCategory", "dashboard"); Pump();
            Check(dashboard.Visible && ws.SelectedTab == Field<WorkspacePage>(window,"catalogTab"), "Dashboard return failed");
            TestDialog(window);
            if (runConsole) TestConsole(window);
            window.Close(); Pump();
        }
        Console.WriteLine("PASS: actual WinForms scenario " + theme.Id + "/" + (polish ? "PL" : "EN"));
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
                    Scenario(theme, polish, first);
                    first = false;
                }
            Console.WriteLine("PASS: 10 live WinForms UI scenarios and safe console execution/cancel.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.ToString()); return 1; }
    }
}
