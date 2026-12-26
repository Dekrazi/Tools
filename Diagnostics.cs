using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RepairToolkit
{
    // Stable rule IDs and explicit states; no rules inspect localized warning prose.
    public enum FindingState { Passed, Information, Warning, Critical, Unavailable }
    public sealed class DiagnosticFinding
    {
        public string Id, Title, Evidence, Next, Command;
        public FindingState State;
    }

    public static class DiagnosticEngine
    {
        public static string L(string en, string pl) { return Loc.Pl ? pl : en; }
        public static string StateName(FindingState state)
        {
            switch (state)
            {
                case FindingState.Passed: return L("Passed (check only)", "Zaliczono (tylko kontrola)");
                case FindingState.Information: return L("Observation", "Obserwacja");
                case FindingState.Warning: return L("Warning", "Ostrzeżenie");
                case FindingState.Critical: return L("Critical", "Krytyczny");
                default: return L("Unavailable", "Niedostępne");
            }
        }

        static DiagnosticFinding F(string id, FindingState state, string title, string evidence, string next, string command)
        {
            return new DiagnosticFinding { Id = id, State = state, Title = title, Evidence = evidence, Next = next, Command = command };
        }
        static readonly string unavailableEn = "No supported reading was returned; permission or provider may be missing.";
        static readonly string unavailablePl = "Nie uzyskano odczytu; może brakować uprawnień lub obsługi dostawcy.";
        static string Unknown { get { return L(unavailableEn, unavailablePl); } }
        static bool Available(string v) { return !string.IsNullOrWhiteSpace(v) && !v.Equals("Unknown", StringComparison.OrdinalIgnoreCase) && !v.Equals("n/a", StringComparison.OrdinalIgnoreCase); }
        static bool Number(double v) { return !double.IsNaN(v) && v >= 0; }

        static void Reading(List<DiagnosticFinding> list, string id, string title, string value, string next, string command)
        {
            list.Add(F(id, Available(value) ? FindingState.Information : FindingState.Unavailable, title, Available(value) ? value : Unknown, next, command));
        }

        static void Count(List<DiagnosticFinding> list, DashData d, string key, string title, string next, string command, bool observation = false, bool coveredByWarning = false)
        {
            double n = d.Num(key);
            if (!Number(n)) list.Add(F(key, FindingState.Unavailable, title, Unknown, next, command));
            else if (n == 0) list.Add(F(key, FindingState.Passed, title, L("No matching records in the queried data.", "Brak pasujących wpisów w odczytanych danych."), next, command));
            else if (!coveredByWarning || !d.Warnings.Any(w => w.Length >= 3 && w[2] == command))
                list.Add(F(key, observation ? FindingState.Information : FindingState.Warning, title,
                    string.Format(CultureInfo.CurrentCulture, L("Matching records: {0}. Cause not established.", "Pasujące wpisy: {0}. Przyczyna nieustalona."), n), next, command));
        }

        static string NextFor(string command)
        {
            switch (command)
            {
                case "Physical disks and health":
                case "SMART counters (temperature, wear, power-on hours, errors)":
                    return L("Back up important data first; verify the reported disk and its provider with manufacturer diagnostics. Do not stress or repair a suspect drive before backup.", "Najpierw wykonaj kopię ważnych danych; sprawdź wskazany dysk i dostawcę odczytu narzędziem producenta. Nie obciążaj ani nie naprawiaj podejrzanego dysku przed kopią.");
                case "Volumes and free space":
                    return L("Verify which volume is low on space. Review data before deleting anything.", "Sprawdź, na którym woluminie brakuje miejsca. Przejrzyj dane przed usunięciem.");
                case "Crashes and unexpected shutdowns (IDs 41, 1001, 6008)":
                    return L("Check nearby bugcheck and WHEA records and Reliability Monitor. Event 41 alone does not identify a faulty component.", "Sprawdź sąsiednie wpisy bugcheck i WHEA oraz Monitor niezawodności. Samo zdarzenie 41 nie wskazuje uszkodzonej części.");
                case "Hardware errors (WHEA, last 20)":
                    return L("Inspect the WHEA records and correlate their timestamps with symptoms; choose controlled CPU / memory tests if appropriate.", "Sprawdź wpisy WHEA i porównaj ich czas z objawami; w razie potrzeby wybierz kontrolowane testy CPU / RAM.");
                case "Devices with errors":
                    return L("Inspect the device name and error code in Device Manager; verify the correct driver with the manufacturer.", "Sprawdź nazwę urządzenia i kod w Menedżerze urządzeń; zweryfikuj właściwy sterownik u producenta.");
                case "IP / gateway / DNS details":
                    return L("Inspect IP, gateway and DNS configuration. If needed, start the catalog's manual latency and DNS tests; no probe ran automatically.", "Sprawdź konfigurację IP, bramy i DNS. W razie potrzeby uruchom ręczne testy opóźnień i DNS z katalogu; skan nie wysyłał sond automatycznie.");
                case "Check for a pending reboot":
                    return L("Review the pending-restart reason and arrange a safe restart with the user.", "Sprawdź powód oczekującego restartu i uzgodnij bezpieczny restart z użytkownikiem.");
                case "GPU and driver details":
                    return L("Check the exact GPU, driver and temperature source. Investigate cooling before a controlled load test.", "Sprawdź dokładny model GPU, sterownik i źródło temperatury. Oceń chłodzenie przed kontrolowanym testem obciążenia.");
                default:
                    return L("Open the related tool for more evidence; this observation does not establish a cause.", "Otwórz powiązane narzędzie, aby zebrać dalsze dane; obserwacja nie ustala przyczyny.");
            }
        }

        public static List<DiagnosticFinding> Evaluate(DashData d, bool extended)
        {
            var list = new List<DiagnosticFinding>();
            if (d == null) { list.Add(F("scan", FindingState.Unavailable, L("Diagnostic scan", "Skan diagnostyczny"), Unknown, L("Retry the read-only scan.", "Ponów skan tylko do odczytu."), null)); return list; }
            int occurrence = 0;
            foreach (var w in d.Warnings)
            {
                if (w.Length < 3 || string.IsNullOrWhiteSpace(w[1])) continue;
                string cmd = w[2];
                // A shutdown record or thermal observation is not a confirmed component fault.
                FindingState state = w[0] == "red" ? FindingState.Critical : (w[0] == "amber" ? FindingState.Warning : FindingState.Information);
                if (cmd == "Crashes and unexpected shutdowns (IDs 41, 1001, 6008)") state = FindingState.Warning;
                list.Add(F("collector:" + cmd + ":" + (++occurrence), state, w[1], w[1], NextFor(cmd), cmd));
            }
            // Dashboard and detail use the same findings, including the inherited observations.
            Count(list, d, "check.devices", L("Device Manager errors", "Błędy Menedżera urządzeń"), NextFor("Devices with errors"), "Devices with errors", false, true);
            Count(list, d, "check.shutdowns", L("Unexpected shutdowns (30 days)", "Nieoczekiwane wyłączenia (30 dni)"), NextFor("Crashes and unexpected shutdowns (IDs 41, 1001, 6008)"), "Crashes and unexpected shutdowns (IDs 41, 1001, 6008)", false, true);
            Count(list, d, "check.whea", L("WHEA records (30 days)", "Wpisy WHEA (30 dni)"), NextFor("Hardware errors (WHEA, last 20)"), "Hardware errors (WHEA, last 20)", false, true);
            if (Number(d.Num("check.smart")) && d.Num("check.smart") > 0 && !d.Warnings.Any(w => w.Length >= 3 && w[2] == "SMART counters (temperature, wear, power-on hours, errors)" && w[0] == "red"))
                list.Add(F("check.smart", FindingState.Critical, L("SMART predicts failure", "SMART przewiduje awarię"), L("Failure prediction from a storage provider.", "Dostawca pamięci masowej zgłosił przewidywaną awarię."), NextFor("SMART counters (temperature, wear, power-on hours, errors)"), "SMART counters (temperature, wear, power-on hours, errors)"));
            if (!extended) return list;

            Reading(list, "cpu.status", L("CPU / Windows-reported status", "CPU / stan zgłoszony przez Windows"), d.Get("cpu.health"), L("Check CPU inventory and a controlled workload if needed.", "Sprawdź dane CPU i w razie potrzeby kontrolowane obciążenie."), "Full CPU information");
            Reading(list, "cpu.load", L("CPU load (snapshot, %)", "Obciążenie CPU (pomiar chwilowy, %)"), d.Get("cpu.load"), L("A single load reading is not a diagnosis.", "Pojedynczy odczyt obciążenia nie jest diagnozą."), "Current CPU load %");
            Reading(list, "cpu.temp", L("CPU core temperature", "Temperatura rdzeni CPU"), d.Get("cpu.temp"), L("ACPI is not CPU core temperature; use a supported sensor tool.", "ACPI nie jest temperaturą rdzeni CPU; użyj narzędzia obsługującego czujniki."), "ACPI thermal zone (not CPU core temperature)");
            Reading(list, "ram.capacity", L("RAM capacity (GB)", "Pojemność RAM (GB)"), d.Get("ram.total"), L("Check installed modules and configured speed.", "Sprawdź zainstalowane moduły i ustawioną prędkość."), "RAM modules and configured speed");
            Reading(list, "ram.modules", L("RAM modules", "Moduły RAM"), d.Get("ram.modules"), L("Verify the physical configuration.", "Zweryfikuj fizyczną konfigurację."), "RAM modules and configured speed");
            Count(list, d, "check.memoryrecords", L("Memory diagnostic records (30 days)", "Wpisy diagnostyki pamięci (30 dni)"), L("Read the diagnostic result in Event Viewer; the presence or absence of records is not a memory test.", "Odczytaj wynik diagnostyki w Podglądzie zdarzeń; obecność lub brak wpisów nie jest testem pamięci."), "Open Event Viewer", true);
            if (d.Disks.Count == 0) Reading(list, "disk.inventory", L("Physical disk health", "Stan dysków fizycznych"), "", NextFor("Physical disks and health"), "Physical disks and health");
            int disk = 0;
            foreach (var k in d.Disks)
            {
                if (k.Length < 4) continue;
                string id = "disk:" + (++disk);
                Reading(list, id + ":status", L("Reported disk status: ", "Zgłoszony stan dysku: ") + k[0], k[3], NextFor("Physical disks and health"), "Physical disks and health");
                Reading(list, id + ":temp", L("Disk temperature (C): ", "Temperatura dysku (C): ") + k[0], k.Length > 4 ? k[4] : "", NextFor("SMART counters (temperature, wear, power-on hours, errors)"), "SMART counters (temperature, wear, power-on hours, errors)");
                Reading(list, id + ":wear", L("Disk wear (%): ", "Zużycie dysku (%): ") + k[0], k.Length > 5 ? k[5] : "", NextFor("SMART counters (temperature, wear, power-on hours, errors)"), "SMART counters (temperature, wear, power-on hours, errors)");
            }
            if (d.Volumes.Count == 0) Reading(list, "volumes", L("Volume free space", "Wolne miejsce na woluminach"), "", NextFor("Volumes and free space"), "Volumes and free space");
            foreach (var v in d.Volumes)
            {
                if (v.Length < 4) continue;
                double total = DashData.ToNum(v[2]), free = DashData.ToNum(v[3]);
                Reading(list, "volume:" + v[0], L("Free space: ", "Wolne miejsce: ") + v[0],
                    Number(free) && total > 0 && free <= total ? free.ToString("0.#") + " / " + total.ToString("0.#") + " GB" : "", NextFor("Volumes and free space"), "Volumes and free space");
            }
            if (!Number(d.Num("check.smart"))) Reading(list, "check.smart", "SMART", "", NextFor("SMART counters (temperature, wear, power-on hours, errors)"), "SMART counters (temperature, wear, power-on hours, errors)");
            else if (d.Num("check.smart") == 0) list.Add(F("check.smart", FindingState.Information, "SMART", L("No predicted failure in available provider records; not proof of disk health.", "Brak przewidywanej awarii w dostępnych wpisach dostawcy; nie dowodzi sprawności dysku."), NextFor("SMART counters (temperature, wear, power-on hours, errors)"), "SMART counters (temperature, wear, power-on hours, errors)"));
            Count(list, d, "check.diskerrors", L("Disk driver events (30 days)", "Zdarzenia sterownika dysku (30 dni)"), NextFor("Physical disks and health"), "Physical disks and health");
            Reading(list, "gpu.status", L("GPU / Windows-reported status", "GPU / stan zgłoszony przez Windows"), d.Get("gpu.health"), NextFor("GPU and driver details"), "GPU and driver details");
            Reading(list, "gpu.temp", L("NVIDIA GPU temperature (C)", "Temperatura GPU NVIDIA (C)"), d.Get("gpu.temp"), NextFor("GPU and driver details"), "GPU and driver details");
            Count(list, d, "check.display", L("Display driver recovery events (30 days)", "Zdarzenia odzyskania sterownika ekranu (30 dni)"), NextFor("GPU and driver details"), "GPU and driver details");
            Count(list, d, "check.systemerrors", L("System error records (30 days)", "Wpisy błędów systemu (30 dni)"), L("Inspect the event sources, timestamps and affected services.", "Sprawdź źródła, czas i usługi związane ze zdarzeniami."), "Last 20 system errors", true);
            Count(list, d, "check.bugcheck", L("Bugcheck records (30 days)", "Wpisy bugcheck (30 dni)"), L("Review stop codes and minidumps; do not infer a cause solely from the count.", "Sprawdź kody zatrzymania i minizrzuty; sama liczba nie określa przyczyny."), "Last crash summary (stop code and minidumps)");
            Count(list, d, "check.appcrash", L("Application crash records (30 days)", "Wpisy awarii aplikacji (30 dni)"), L("Review affected applications and correlate timestamps.", "Sprawdź aplikacje i porównaj czas zdarzeń."), "Last 20 application errors", true);
            Reading(list, "check.hotfix", L("Latest locally reported hotfix date", "Data ostatniej lokalnie zgłoszonej poprawki"), d.Get("check.hotfix"), L("Check Windows Update manually; this is not a check for missing updates.", "Sprawdź Windows Update ręcznie; to nie jest kontrola brakujących aktualizacji."), "Installed updates (last 30)");
            if (d.Get("reboot") == "0") list.Add(F("reboot", FindingState.Passed, L("Pending restart", "Oczekujący restart"), L("No pending restart reported by queried keys.", "Odczytane klucze nie zgłaszają oczekującego restartu."), NextFor("Check for a pending reboot"), "Check for a pending reboot"));
            else if (d.Get("reboot") != "1") Reading(list, "reboot", L("Pending restart", "Oczekujący restart"), "", NextFor("Check for a pending reboot"), "Check for a pending reboot");
            Reading(list, "network.status", L("Active network status", "Stan aktywnej sieci"), d.Get("net.status"), NextFor("IP / gateway / DNS details"), "IP / gateway / DNS details");
            Reading(list, "network.dns", L("DNS server configuration", "Konfiguracja serwerów DNS"), Available(d.Get("net.dns")) ? L("DNS address configured; resolution not tested.", "Adres DNS jest skonfigurowany; nie sprawdzano rozwiązywania nazw.") : "", NextFor("IP / gateway / DNS details"), "DNS lookup for a name");
            Setting(list, d, "check.defender", L("Microsoft Defender antivirus", "Antywirus Microsoft Defender"), "Microsoft Defender status");
            Setting(list, d, "check.realtime", L("Defender real-time protection", "Ochrona Defender w czasie rzeczywistym"), "Microsoft Defender status");
            double off = d.Num("check.firewall.off"), profiles = d.Num("check.firewall.total");
            if (Number(off) && profiles > 0 && off <= profiles)
                list.Add(F("check.firewall", off > 0 ? FindingState.Warning : FindingState.Passed, L("Windows Firewall profiles", "Profile Zapory Windows"), L("Disabled profiles: ", "Wyłączone profile: ") + off + " / " + profiles, L("Review active policy; do not change it automatically.", "Sprawdź aktywne zasady; nie zmieniaj ich automatycznie."), "Firewall status"));
            else Reading(list, "check.firewall", L("Windows Firewall profiles", "Profile Zapory Windows"), "", L("Review active policy.", "Sprawdź aktywne zasady."), "Firewall status");
            Setting(list, d, "check.secureboot", "Secure Boot", "Boot mode (UEFI or Legacy) and Secure Boot");
            if (d.Num("check.whea") > 0 && d.Num("check.shutdowns") > 0)
                list.Add(F("correlation.stability", FindingState.Warning, L("Possible stability issue", "Możliwy problem ze stabilnością"), L("WHEA and unexpected-shutdown records both exist in the 30-day window; timing and cause are unverified.", "W oknie 30 dni są wpisy WHEA i nieoczekiwanych wyłączeń; związek czasowy i przyczyna niepotwierdzone."), NextFor("Hardware errors (WHEA, last 20)"), "Hardware errors (WHEA, last 20)"));
            if (d.Num("check.diskerrors") > 0 && (d.Num("check.smart") > 0 || d.Disks.Any(x => x.Length >= 4 && (x[3] == "Warning" || x[3] == "Unhealthy"))))
                list.Add(F("correlation.storage", FindingState.Warning, L("Possible storage degradation", "Możliwa degradacja pamięci masowej"), L("Disk driver errors and provider health warning coexist; the affected devices may differ.", "Występują błędy sterownika i ostrzeżenie dostawcy o stanie; mogą dotyczyć różnych urządzeń."), NextFor("Physical disks and health"), "Physical disks and health"));
            if (d.Num("check.display") > 0 && d.Num("check.shutdowns") > 0)
                list.Add(F("correlation.graphics", FindingState.Warning, L("Possible graphics instability", "Możliwa niestabilność grafiki"), L("Display recovery and unexpected shutdown records coexist; correlation does not establish a cause.", "Występują wpisy odzyskania ekranu i nieoczekiwanych wyłączeń; współwystępowanie nie ustala przyczyny."), NextFor("GPU and driver details"), "GPU and driver details"));
            return list;
        }

        static void Setting(List<DiagnosticFinding> list, DashData d, string key, string title, string command)
        {
            string v = d.Get(key);
            var state = v == "1" ? FindingState.Passed : (v == "0" ? FindingState.Warning : FindingState.Unavailable);
            string evidence = v == "1" ? L("Reported enabled.", "Zgłoszono włączenie.") : (v == "0" ? L("Reported disabled; configuration may be intentional or managed.", "Zgłoszono wyłączenie; konfiguracja może być celowa lub zarządzana.") : Unknown);
            list.Add(F(key, state, title, evidence, L("Review the related setting; do not modify security or firmware automatically.", "Sprawdź powiązane ustawienie; nie zmieniaj automatycznie zabezpieczeń ani BIOS/UEFI."), command));
        }

        public static int SelfTest()
        {
            try
            {
                var d = DashData.Parse("check.shutdowns\t3\ncheck.whea\t0\ncheck.devices\t0\nwarn\tred|Unexpected shutdown|Crashes and unexpected shutdowns (IDs 41, 1001, 6008)\n");
                var f = Evaluate(d, true);
                if (f.Any(x => x.State == FindingState.Critical) || !f.Any(x => x.Id == "check.smart" && x.State == FindingState.Unavailable)) return 1;
                d.Values["check.smart"] = "1"; d.Values["check.diskerrors"] = "2"; d.Values["check.whea"] = "1";
                f = Evaluate(d, true);
                if (!f.Any(x => x.Id == "check.smart" && x.State == FindingState.Critical) || !f.Any(x => x.Id == "correlation.storage") || !f.Any(x => x.Id == "correlation.stability")) return 2;
                if (Evaluate(null, true).Any(x => x.State == FindingState.Passed)) return 3;
                // All follow-up commands are existing catalog links.
                var titles = new HashSet<string>(Catalog.Load().SelectMany(c => c.Entries).Select(e => e.Title));
                if (f.Any(x => x.Command != null && !titles.Contains(x.Command))) return 4;
                // Both bilingual workstation scripts must fit the actual Windows launcher without running them.
                foreach (var e in Catalog.Load().SelectMany(c => c.Entries).Where(x => x.Title.Contains("2. User settings")))
                    foreach (bool pl in new[] { false, true }) { Loc.Pl = pl; if (CommandRunner.ScriptArguments(CommandRunner.Wrap(e.Code)).Length > 31020) return 5; }
                // The inherited long-command self-test is non-destructive; exercise real PowerShell quoting in both languages.
                var probe = Catalog.Load().SelectMany(c => c.Entries).First(x => x.Title == "Self-test: long command (changes nothing)");
                foreach (bool pl in new[] { false, true })
                {
                    Loc.Pl = pl;
                    string result = CommandRunner.RunHidden(probe, 30000);
                    if (result == null || !result.Contains("OK -") || !result.Contains("Zażółć gęślą jaźń")) return 6;
                }
                return 0;
            }
            catch { return 9; }
        }
    }

    // Modal details preserve the existing two workspace tabs. Scan is explicit, never a repair.
    public sealed class DiagnosticDialog : Form
    {
        readonly Entry entry;
        readonly Action<string> completed;
        readonly ListView list;
        readonly TextBox details;
        readonly Label summary, status;
        readonly Button run, cancel, open, export;
        readonly ProgressBar progress;
        CancellationTokenSource cancellation;
        List<DiagnosticFinding> findings = new List<DiagnosticFinding>();
        public string SelectedCommand { get; private set; }

        static string L(string en, string pl) { return DiagnosticEngine.L(en, pl); }
        public DiagnosticDialog(Entry entry, Action<string> completed, DashData cached)
        {
            this.entry = entry; this.completed = completed;
            Text = L("Diagnostic Intelligence", "Inteligentna diagnostyka");
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Skin.Bg; ForeColor = Skin.Text;
            Size = new Size(920, 680); MinimumSize = new Size(600, 440); ShowInTaskbar = false;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(12), BackColor = Skin.Bg };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            summary = Skin.Label(L("Read-only scan • evidence, not a component diagnosis", "Skan tylko do odczytu • dowody, nie diagnoza części"), 12, true);
            status = Skin.Label(CommandRunner.IsAdmin() ? L("Administrator privileges", "Uprawnienia administratora") : L("Standard user — some checks may be unavailable", "Zwykły użytkownik — część kontroli może być niedostępna"), 9);
            list = Skin.Grid(L("Finding", "Wynik"), L("State", "Stan")); list.Columns[0].Width = 480; list.Columns[1].Width = 210;
            list.Resize += (s, e) => { int w = Math.Max(100, list.ClientSize.Width - 20); list.Columns[0].Width = (int)(w * .68); list.Columns[1].Width = w - list.Columns[0].Width; };
            list.SelectedIndexChanged += (s, e) => ShowSelected();
            details = Skin.TextBox(true); details.WordWrap = true; details.ScrollBars = ScrollBars.Vertical;
            progress = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, Visible = false, MarqueeAnimationSpeed = 35 };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Skin.Bg, WrapContents = false, AutoScroll = true };
            run = Skin.Button(L("Run diagnostics", "Uruchom diagnostykę"), true);
            cancel = Skin.Button(L("Cancel scan", "Anuluj skan")); cancel.Enabled = false;
            open = Skin.Button(L("Open follow-up tool", "Otwórz kolejne narzędzie")); open.Enabled = false;
            export = Skin.Button(L("Export report", "Eksportuj raport")); export.Enabled = false;
            run.Click += (s, e) => Scan(); cancel.Click += (s, e) => { if (cancellation != null) cancellation.Cancel(); };
            open.Click += (s, e) => { if (list.SelectedItems.Count == 1) { SelectedCommand = ((DiagnosticFinding)list.SelectedItems[0].Tag).Command; if (SelectedCommand != null) Close(); } };
            export.Click += (s, e) => Export();
            buttons.Controls.AddRange(new Control[] { run, cancel, open, export });
            layout.Controls.Add(summary,0,0); layout.Controls.Add(status,0,1); layout.Controls.Add(list,0,2); layout.Controls.Add(details,0,3); layout.Controls.Add(progress,0,4); layout.Controls.Add(buttons,0,5);
            Controls.Add(layout);
            if (cached != null && cached.Get("check.extended") == "1") SetResults(cached);
            Shown += (s,e) => Scan();
            FormClosing += (s,e) => { if (cancellation != null) { cancellation.Cancel(); e.Cancel = true; } };
        }
        async void Scan()
        {
            if (entry == null || cancellation != null) return;
            cancellation = new CancellationTokenSource(); var token = cancellation.Token;
            run.Enabled = open.Enabled = export.Enabled = false; cancel.Enabled = true; progress.Visible = true;
            status.Text = L("Collecting read-only evidence…", "Zbieranie danych tylko do odczytu…");
            string output = null;
            try { output = await Task.Run(() => CommandRunner.RunHidden(entry, 120000, token, true)); }
            catch { }
            bool stopped = token.IsCancellationRequested; cancellation.Dispose(); cancellation = null;
            run.Enabled = true; cancel.Enabled = false; progress.Visible = false;
            if (stopped || output == null)
            {
                findings.Clear(); list.Items.Clear(); details.Text = ""; summary.Text = L("No completed scan", "Brak ukończonego skanu");
                status.Text = stopped ? L("Scan cancelled — no result reported.", "Skan anulowany — brak wyniku.") : L("Scan failed or timed out — retry; no result reported.", "Błąd lub przekroczony czas skanu — ponów; brak wyniku.");
                return;
            }
            var d = DashData.Parse(output);
            if (d.Get("check.extended") != "1") { findings.Clear(); list.Items.Clear(); details.Text = ""; summary.Text = L("No completed scan", "Brak ukończonego skanu"); status.Text = L("Incomplete scan — no complete result reported.", "Nieukończony skan — brak pełnego wyniku."); return; }
            SetResults(d); if (completed != null) completed(output);
            status.Text = L("Scan complete; review unavailable checks and evidence before acting.", "Skan zakończony; przed działaniem sprawdź braki i dowody.");
        }
        void SetResults(DashData d)
        {
            findings = DiagnosticEngine.Evaluate(d, d.Get("check.extended") == "1");
            summary.Text = string.Format(L("Passed {0}   Warnings {1}   Critical {2}   Unavailable {3}", "Zaliczone {0}   Ostrzeżenia {1}   Krytyczne {2}   Niedostępne {3}"),
                findings.Count(x => x.State == FindingState.Passed), findings.Count(x => x.State == FindingState.Warning), findings.Count(x => x.State == FindingState.Critical), findings.Count(x => x.State == FindingState.Unavailable));
            list.BeginUpdate(); list.Items.Clear();
            foreach (var f in findings.OrderBy(x => x.State == FindingState.Critical ? 0 : x.State == FindingState.Warning ? 1 : x.State == FindingState.Unavailable ? 2 : 3))
            {
                var item = new ListViewItem(f.Title) { Tag = f, UseItemStyleForSubItems = false };
                item.SubItems.Add(DiagnosticEngine.StateName(f.State)).ForeColor = f.State == FindingState.Critical ? Skin.Red : (f.State == FindingState.Warning ? Skin.Amber : (f.State == FindingState.Passed ? Skin.Ok : Skin.Muted));
                item.ToolTipText = f.Evidence; list.Items.Add(item);
            }
            list.EndUpdate(); if (list.Items.Count > 0) list.Items[0].Selected = true;
            export.Enabled = findings.Count > 0;
        }
        string Describe(DiagnosticFinding f)
        {
            return f.Title + "\r\n" + DiagnosticEngine.StateName(f.State) + "\r\n\r\n" + L("Evidence: ", "Dowody: ") + f.Evidence + "\r\n\r\n" + L("Recommended follow-up: ", "Zalecane kolejne działanie: ") + f.Next;
        }
        void ShowSelected()
        {
            var f = list.SelectedItems.Count == 1 ? list.SelectedItems[0].Tag as DiagnosticFinding : null;
            details.Text = f == null ? "" : Describe(f);
            open.Enabled = cancellation == null && f != null && f.Command != null;
        }
        void Export()
        {
            if (findings.Count == 0 || cancellation != null) return;
            if (MessageBox.Show(this, L("The report can contain device names and system findings. Save it only to an authorized destination.", "Raport może zawierać nazwy urządzeń i wyniki systemowe. Zapisz go wyłącznie w uprawnionym miejscu."), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
            using (var dialog = new SaveFileDialog { Filter = L("Text report (*.txt)|*.txt", "Raport tekstowy (*.txt)|*.txt"), FileName = "Tools-Diagnostics.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dialog.FileName, Text + "\r\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\r\n" + summary.Text + "\r\n\r\n" + string.Join("\r\n\r\n----------------\r\n\r\n", findings.Select(Describe)), new UTF8Encoding(true)); }
                catch (Exception ex) { Skin.Error(this, ex); }
            }
        }
    }
}
