// Session-only, symptom-driven guidance. No tests run until the technician explicitly requests one.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RepairToolkit
{
    public enum GuideOutcome { Expected, Problem, Unverified }

    public sealed class GuideStep
    {
        public readonly string Id, Command, En, Pl, Good, Bad, Unknown, AdviceEn, AdvicePl;
        public GuideStep(string id, string command, string en, string pl, string good, string bad, string unknown, string adviceEn, string advicePl)
        {
            Id = id; Command = command; En = en; Pl = pl; Good = good; Bad = bad; Unknown = unknown;
            AdviceEn = adviceEn; AdvicePl = advicePl;
        }
        public string Prompt { get { return GuideCatalog.L(En, Pl); } }
        public string Advice { get { return GuideCatalog.L(AdviceEn, AdvicePl); } }
        public string Next(GuideOutcome outcome)
        {
            return outcome == GuideOutcome.Expected ? Good : outcome == GuideOutcome.Problem ? Bad : Unknown;
        }
    }

    public sealed class GuidePlan
    {
        public readonly string Id, En, Pl, EndEn, EndPl;
        public readonly GuideStep[] Steps;
        public GuidePlan(string id, string en, string pl, string endEn, string endPl, params GuideStep[] steps)
        { Id = id; En = en; Pl = pl; EndEn = endEn; EndPl = endPl; Steps = steps; }
        public string Name { get { return GuideCatalog.L(En, Pl); } }
        public string Ending { get { return GuideCatalog.L(EndEn, EndPl); } }
        public GuideStep Find(string id) { return Steps.FirstOrDefault(x => x.Id == id); }
    }

    public static class GuideCatalog
    {
        public static string L(string en, string pl) { return Loc.Pl ? pl : en; }
        static GuideStep S(string id, string cmd, string en, string pl, string good, string bad, string unknown, string adviceEn, string advicePl)
        { return new GuideStep(id, cmd, en, pl, good, bad, unknown, adviceEn, advicePl); }

        // Every check is an existing catalog command. These are manual interpretations,
        // never diagnoses inferred solely from an exit code or translated command output.
        public static readonly GuidePlan[] Plans = {
            new GuidePlan("network", "Network", "Sieć",
                "Retest the original connection or application. A single failed ping is not proof of Internet failure (ICMP can be blocked). Do not reset the adapter or change managed network settings without checking their purpose.",
                "Powtórz próbę połączenia lub działania aplikacji. Brak odpowiedzi na ping nie dowodzi awarii Internetu (ICMP może być blokowany). Nie resetuj karty ani ustawień firmowej sieci bez sprawdzenia ich przeznaczenia.",
                S("adapter", "Active adapters", "Is the intended adapter enabled and connected? Ignore unrelated virtual adapters.", "Czy właściwa karta jest włączona i połączona? Pomiń niepowiązane karty wirtualne.",
                    "ip", "device", "device", "Check cable, Wi-Fi association and the intended device/driver first.", "Najpierw sprawdź przewód, połączenie Wi-Fi oraz właściwe urządzenie i sterownik."),
                S("device", "Devices with errors", "Look for a problem on the intended network adapter, not merely an absent/disabled unrelated device.", "Poszukaj błędu właściwej karty sieciowej; nie traktuj niepowiązanego, nieobecnego lub wyłączonego urządzenia jako awarii.",
                    null, null, null, "Inspect Device Manager and the correct vendor driver; if the card is present, check the physical link.", "Sprawdź Menedżer urządzeń i właściwy sterownik producenta; jeśli karta jest obecna, sprawdź fizyczne połączenie."),
                S("ip", "IP / gateway / DNS details", "Does the intended adapter have the expected IP address, gateway and DNS? An IPv4 link-local address is usually not a valid DHCP lease for Internet access.", "Czy właściwa karta ma oczekiwany adres IP, bramę i DNS? Adres lokalny IPv4 zwykle nie jest poprawną dzierżawą DHCP do dostępu do Internetu.",
                    "latency", null, null, "Check the network's DHCP/static addressing and cable/AP before reachability tests.", "Sprawdź DHCP lub adresację statyczną oraz przewód/punkt dostępowy przed badaniem połączenia."),
                S("latency", "Latency and packet loss test (gateway and internet)", "This explicitly sends network probes to the gateway and an Internet IP. Is reachability consistent with the site's policy? Compare the two results.", "Ten jawnie uruchamiany test wysyła zapytania do bramy i adresu IP w Internecie. Czy dostępność odpowiada zasadom sieci? Porównaj oba wyniki.",
                    "dns", null, null, "If the gateway is unreachable, investigate the local link; if only Internet IP is unreachable, check upstream routing or policy.", "Jeśli brama jest niedostępna, sprawdź połączenie lokalne; jeśli tylko adres Internetu, sprawdź trasowanie lub zasady sieci."),
                S("dns", "DNS lookup for a name", "This asks the configured DNS resolver about a name you choose. Does the intended name resolve correctly?", "Ten test pyta skonfigurowany DNS o wybraną nazwę. Czy właściwa nazwa rozwiązuje się poprawnie?",
                    "proxy", null, null, "Check DNS server configuration and the intended hostname before changing anything.", "Sprawdź konfigurację serwera DNS i właściwą nazwę przed wprowadzeniem zmian."),
                S("proxy", "Proxy settings", "Inspect proxy settings for the affected user/application. Is the configuration expected for this network?", "Sprawdź ustawienia proxy użytkownika lub aplikacji. Czy konfiguracja jest oczekiwana dla tej sieci?",
                    null, null, null, "Verify organization policy, VPN, application proxy and the original HTTPS endpoint.", "Sprawdź zasady organizacji, VPN, proxy aplikacji i pierwotny adres HTTPS.")),
            new GuidePlan("printer", "Printer", "Drukarka",
                "Retest the selected printer with a test page only after the technician approves it. A correct port, a working spooler and a clean queue do not by themselves prove a working physical printer.",
                "Powtórz test wybranej drukarki; stronę testową drukuj tylko za zgodą technika. Poprawny port, działający bufor i pusta kolejka nie dowodzą sprawności drukarki.",
                S("installed", "List installed printers", "Check whether the intended printer is installed, not just the default printer.", "Sprawdź, czy właściwa drukarka jest zainstalowana, nie tylko domyślna.",
                    "spooler", "drivers", "drivers", "If the printer is absent, confirm it is connected and that the correct vendor driver is available.", "Jeśli drukarki brak, sprawdź jej połączenie i dostępność poprawnego sterownika producenta."),
                S("spooler", "Print Spooler status", "Is the Print Spooler running as expected?", "Czy bufor wydruku działa zgodnie z oczekiwaniami?",
                    "queue", null, null, "Review logs and service state. Restart Print Spooler only as an explicit repair, not as part of this test.", "Sprawdź dzienniki i stan usługi. Uruchom bufor ponownie tylko jako jawnie wybraną naprawę."),
                S("queue", "List queued print jobs", "For the intended printer, is the queue free of stalled/error jobs? Do not delete another user's jobs.", "Czy kolejka właściwej drukarki nie zawiera zablokowanych lub błędnych zadań? Nie usuwaj wydruków innych użytkowników.",
                    "ports", null, "ports", "Identify the stuck job and printer before using a targeted repair. Retest the original print job.", "Zidentyfikuj zablokowane zadanie i drukarkę przed wybraniem naprawy. Powtórz próbę oryginalnego wydruku."),
                S("ports", "Printer ports (USB, network, IP)", "Does the intended printer use the expected USB, WSD or TCP/IP port? Verify the actual address separately.", "Czy właściwa drukarka używa oczekiwanego portu USB, WSD lub TCP/IP? Sprawdź rzeczywisty adres oddzielnie.",
                    "drivers", null, "drivers", "Check the actual printer address/USB cable and port assignment; do not reset every printer.", "Sprawdź rzeczywisty adres drukarki, przewód USB i przypisanie portu; nie resetuj wszystkich drukarek."),
                S("drivers", "Printer drivers", "Check the driver actually assigned to the intended printer against the device and Windows architecture.", "Porównaj sterownik przypisany właściwej drukarce z urządzeniem i architekturą Windows.",
                    null, null, null, "Use the device manufacturer's correct driver if needed, and confirm the port before reinstalling.", "W razie potrzeby użyj właściwego sterownika producenta i potwierdź port przed ponowną instalacją.")),
            new GuidePlan("slow", "Slow PC", "Wolny komputer",
                "Repeat the original slow operation. Compare measurements under a similar workload; a short idle snapshot cannot rule out intermittent slowdowns.",
                "Powtórz pierwotnie powolną operację. Porównuj pomiary przy podobnym obciążeniu; krótka próbka bezczynności nie wyklucza sporadycznych spowolnień.",
                S("space", "Volumes and free space", "Does the system drive have sufficient space for its workload and updates?", "Czy dysk systemowy ma wystarczająco dużo miejsca dla aktualizacji i obciążenia?",
                    "cpu", "disk", "cpu", "Check what is taking space before deleting files, and check drive health if the system stalls.", "Sprawdź, co zajmuje miejsce przed usuwaniem plików; sprawdź stan dysku, jeśli system się zawiesza."),
                S("disk", "Physical disks and health", "Does Windows report the relevant drive as operational and healthy? This is not a full hardware test.", "Czy Windows raportuje właściwy dysk jako sprawny i działający? Nie jest to pełny test sprzętu.",
                    null, null, null, "If health warnings appear, prioritize a verified backup and vendor diagnostics; do not start intensive repairs.", "Jeśli pojawią się ostrzeżenia, wykonaj zweryfikowaną kopię i diagnostykę producenta; nie zaczynaj intensywnych napraw."),
                S("cpu", "Top 15 by live CPU % (3-second sample)", "While the slowdown occurs, is CPU use reasonable for the expected workload? Compare process names and short samples.", "Czy podczas spowolnienia użycie CPU odpowiada oczekiwanemu obciążeniu? Porównaj nazwy procesów i krótkie próbki.",
                    "memory", "startup", "memory", "Inspect the named process; avoid killing system/services or the user's work blindly.", "Sprawdź wskazany proces; nie zamykaj na ślepo usług systemowych ani pracy użytkownika."),
                S("memory", "Top memory-consuming processes", "Check for memory pressure and unusually large processes during the symptom. High usage alone is not faulty RAM.", "Sprawdź presję pamięci i nietypowo duże procesy podczas objawu. Duże użycie samo w sobie nie oznacza uszkodzenia RAM.",
                    "startup", "startup", "startup", "Check the workload and available memory; do not disable pagefile or close programs blindly.", "Sprawdź obciążenie i dostępną pamięć; nie wyłączaj pliku stronicowania ani programów na ślepo."),
                S("startup", "Startup programs", "Look for unexpected or unnecessary startup items. Do not remove items merely because they appear in this list.", "Poszukaj nieoczekiwanych lub zbędnych elementów autostartu. Nie usuwaj pozycji tylko dlatego, że są na liście.",
                    "reliability", null, "reliability", "Review each suspect item and its purpose before disabling it.", "Sprawdź przeznaczenie podejrzanego elementu przed jego wyłączeniem."),
                S("reliability", "Reliability index (last 14 days)", "Were there errors or failures at the time the slowdown began? This is historical context, not proof of a cause.", "Czy błędy lub awarie zbiegały się z początkiem spowolnienia? To kontekst historyczny, nie dowód przyczyny.",
                    null, null, null, "Inspect the relevant events and compare their timestamps with the user's symptoms.", "Sprawdź odpowiednie zdarzenia i porównaj ich czas z objawami.")),
            new GuidePlan("updates", "Windows Update", "Windows Update",
                "Use the specific Windows Update error and component evidence to decide a repair. Retest after any explicitly approved changes; never assume a repair succeeded without checking.",
                "Dobierz naprawę do konkretnego błędu Windows Update i stanu komponentów. Powtórz test po jawnie zatwierdzonych zmianach; nie zakładaj powodzenia bez sprawdzenia.",
                S("reboot", "Check for a pending reboot", "Is no restart pending for the affected Windows installation?", "Czy instalacja Windows nie oczekuje na ponowne uruchomienie?",
                    "installed", null, "installed", "Save work and plan a restart with the user, then retest Update before running other repairs.", "Zapisz pracę i zaplanuj restart z użytkownikiem, następnie sprawdź aktualizacje przed dalszymi naprawami."),
                S("installed", "Installed updates (last 30)", "Check installed update dates and KB numbers against the reported update failure; absence is not proof of a missing update.", "Porównaj daty i numery KB z informacją o niepowodzeniu aktualizacji; brak na liście nie dowodzi braku poprawki.",
                    "dism", "dism", "dism", "Record the relevant KB/error code and the timing of the failure.", "Zanotuj właściwy numer KB, kod błędu i czas niepowodzenia."),
                S("dism", "DISM \u2014 check component store", "Does DISM report no component-store corruption? This checks state; does not execute RestoreHealth.", "Czy DISM nie zgłasza uszkodzenia magazynu składników? Sprawdza stan; nie uruchamia RestoreHealth.",
                    "sfc", null, "events", "Inspect the servicing error and select the appropriate DISM repair only after confirming the source and user approval.", "Sprawdź błąd serwisowania i dobierz naprawę DISM dopiero po potwierdzeniu źródła i zgody użytkownika."),
                S("sfc", "SFC \u2014 verify system files (no repair)", "Is verification of protected system files free of reported violations? This can take time.", "Czy weryfikacja chronionych plików systemu nie zgłasza naruszeń? Test może potrwać.",
                    "events", null, "events", "Review the verification result and logs; run repair only when separately requested.", "Sprawdź wynik i dzienniki; naprawę uruchamiaj tylko na osobne polecenie."),
                S("events", "Last 20 system errors", "Look for servicing/Windows Update errors at the actual failure time; unrelated system errors are not a diagnosis.", "Poszukaj błędów serwisowania i Windows Update w czasie niepowodzenia; niepowiązane błędy nie są diagnozą.",
                    null, null, null, "Use the relevant provider, event ID and error code to plan the next test or repair.", "Wybierz kolejny test lub naprawę na podstawie właściwego źródła, ID zdarzenia i kodu błędu.")),
            new GuidePlan("crashes", "Crashes", "Awarie",
                "Collect the crash time and symptoms, then reproduce only under safe conditions. No stress or memory test is run automatically; event correlations are clues, not proven causes.",
                "Zanotuj czas awarii i objawy, następnie odtwarzaj problem tylko w bezpiecznych warunkach. Test obciążeniowy ani RAM nie jest uruchamiany automatycznie; zbieżność zdarzeń to wskazówka, nie dowód.",
                S("crash", "Last crash summary (stop code and minidumps)", "Was a relevant bugcheck or dump recorded for this incident? A sudden power loss may leave no dump.", "Czy zapisano kod STOP lub zrzut dla tego zdarzenia? Nagłe odcięcie zasilania może nie pozostawić zrzutu.",
                    "whea", "whea", "whea", "Record the stop code, timestamp and dump availability; do not guess a driver from the event alone.", "Zanotuj kod STOP, czas i dostępność zrzutu; nie zgaduj sterownika na podstawie samego zdarzenia."),
                S("whea", "Hardware errors (WHEA, last 20)", "Is the relevant time free of repeated WHEA errors? An empty log does not establish hardware health.", "Czy w odpowiednim czasie nie występowały powtarzalne błędy WHEA? Pusty dziennik nie potwierdza sprawności sprzętu.",
                    "disk", null, "disk", "Inspect event details and isolate CPU/RAM/PCIe or power/cooling under a supervised bench procedure.", "Sprawdź szczegóły zdarzenia i wykluczaj CPU/RAM/PCIe oraz zasilanie/chłodzenie według nadzorowanej procedury."),
                S("disk", "Physical disks and health", "Does Windows report the affected drives as operational and healthy? Provider coverage may be incomplete.", "Czy Windows raportuje właściwe dyski jako sprawne i działające? Zakres danych dostawcy może być niepełny.",
                    "events", null, "events", "Prioritize a verified backup and drive diagnostics before stressing a possibly failing drive.", "Najpierw zweryfikowana kopia i diagnostyka dysku; nie obciążaj nośnika mogącego ulegać awarii."),
                S("events", "Errors and warnings in the last N hours", "Review the provider and event ID around the crash time; distinguish consequence (unexpected restart) from evidence of a cause.", "Sprawdź źródło i ID zdarzenia w czasie awarii; odróżnij skutek (nieoczekiwany restart) od dowodu przyczyny.",
                    null, null, null, "Compare relevant events and plan supervised RAM/load checks only if symptoms justify them.", "Porównaj właściwe zdarzenia i zaplanuj nadzorowane testy RAM lub obciążenia tylko gdy uzasadniają to objawy.")),
            new GuidePlan("storage", "Storage / USB", "Dyski / USB",
                "If data may be at risk, stop and back it up before chkdsk repairs or formatting. A device or volume visible in Windows does not prove its filesystem or physical media is healthy.",
                "Jeśli dane mogą być zagrożone, przerwij pracę i wykonaj kopię przed naprawą chkdsk lub formatowaniem. Widoczność urządzenia lub woluminu nie dowodzi sprawności systemu plików ani nośnika.",
                S("layout", "Disk and partition layout", "Is the expected disk detected, with the expected partition layout? Do not initialize a drive that contains data.", "Czy wykryto oczekiwany dysk z poprawnym układem partycji? Nie inicjalizuj dysku zawierającego dane.",
                    "physical", "usb", "usb", "Check USB/enclosure, cable, another trusted port, and disk inventory without formatting or initialization.", "Sprawdź USB, obudowę, przewód, inny zaufany port i wykaz dysków bez formatowania lub inicjalizacji."),
                S("usb", "USB devices and their status", "Check whether the expected USB storage device is present and whether Windows reports a device error.", "Sprawdź, czy właściwy nośnik USB jest obecny i czy Windows zgłasza błąd urządzenia.",
                    null, null, null, "Try a known-good cable/port and inspect the device in Disk Management. Preserve data first.", "Sprawdź sprawdzony przewód/port i urządzenie w Zarządzaniu dyskami. Najpierw zabezpiecz dane."),
                S("physical", "Physical disks and health", "Check the intended drive's Windows-reported health and operational status.", "Sprawdź raportowany przez Windows stan zdrowia i działania właściwego dysku.",
                    "smart", null, "smart", "Health warnings require protecting data before running repairs or lengthy scans.", "Ostrzeżenie o stanie dysku wymaga zabezpieczenia danych przed naprawami albo długim skanowaniem."),
                S("smart", "SMART counters (temperature, wear, power-on hours, errors)", "Check the intended disk's available counters; unknown, unsupported and zero where invalid are not healthy.", "Sprawdź dostępne liczniki właściwego dysku; brak danych, brak obsługi i nieprawidłowe zero nie oznaczają sprawności.",
                    "volumes", null, "volumes", "If a counter indicates failure, prioritize backup and compatible vendor diagnostics; USB bridges may hide counters.", "Jeżeli licznik wskazuje awarię, najpierw kopia i zgodna diagnostyka producenta; mostek USB może ukrywać liczniki."),
                S("volumes", "Volumes and free space", "Is the expected volume mounted with the correct filesystem and sufficient free space? No filesystem repair is started.", "Czy oczekiwany wolumin jest zamontowany i ma poprawny system plików oraz dość wolnego miejsca? Naprawa nie jest uruchamiana.",
                    "scan", null, null, "Do not format an unreadable volume; check the filesystem/partition state and data backup first.", "Nie formatuj nieczytelnego woluminu; najpierw sprawdź system plików, partycje i zabezpieczenie danych."),
                S("scan", "Errors and warnings in the last N hours", "Look for relevant disk, USB, controller or filesystem errors at the time the drive misbehaved. Do not equate errors on another drive with this disk.", "Poszukaj właściwych błędów dysku, USB, kontrolera lub systemu plików z czasu wystąpienia problemu. Nie przypisuj błędów innego nośnika do tego dysku.",
                    null, null, null, "If errors are reported, protect data and separately select a filesystem-specific check for the affected volume. The catalog's online NTFS scan targets the Windows system drive only.", "Jeżeli zgłoszono błędy, zabezpiecz dane i oddzielnie dobierz kontrolę systemu plików właściwego woluminu. Test online NTFS z katalogu dotyczy tylko dysku systemowego Windows."))
        };

        public static GuidePlan Find(string id) { return Plans.FirstOrDefault(p => p.Id == id); }
        public static string OutcomeName(GuideOutcome outcome)
        {
            return outcome == GuideOutcome.Expected ? L("Expected", "Zgodne z oczekiwaniem") :
                   outcome == GuideOutcome.Problem ? L("Problem observed", "Zauważono problem") : L("Not verified", "Niezweryfikowane");
        }

        public static bool Runnable(Entry e)
        {
            return e != null && !e.CopyOnly && !e.Launch && (e.Shell == "PowerShell" || e.Shell == "PowerShell (admin)" || e.Shell == "CMD" || e.Shell == "CMD (admin)" || e.Shell == "CMD / PowerShell" || e.Shell == "CMD / PowerShell (admin)") &&
                (e.Risk == "safe" || e.Risk == "info");
        }

        // CI validates identities, safe command metadata, graph termination and answer branches.
        public static int SelfTest()
        {
            var commands = Catalog.Load().SelectMany(c => c.Entries).ToList();
            var ids = new HashSet<string>();
            foreach (GuidePlan p in Plans)
            {
                if (!ids.Add(p.Id) || p.Steps.Length < 3 || !p.Steps.Any(s => s.Good != s.Bad)) return 1;
                if (p.Steps.Select(s => s.Id).Distinct().Count() != p.Steps.Length) return 2;
                foreach (GuideStep s in p.Steps)
                {
                    if (!commands.Any(e => e.Title == s.Command && Runnable(e))) return 3;
                    foreach (GuideOutcome o in Enum.GetValues(typeof(GuideOutcome)))
                    {
                        string next = s.Next(o);
                        if (next != null && p.Find(next) == null) return 4;
                    }
                }
                if (!Terminates(p, p.Steps[0].Id, new HashSet<string>())) return 5;
                var session = new GuideSession(p);
                if (session.Advance(GuideOutcome.Expected)) return 6; // no result exists
                if (!session.Advance(GuideOutcome.Unverified) || session.Decisions.Count != 1) return 7;
                if (!session.Back() || session.Current != p.Steps[0] || session.Decisions.Count != 0) return 8;
                session.Result = new GuideRunResult("", "test", true);
                if (!session.Advance(GuideOutcome.Expected) || session.Decisions[0].Outcome != GuideOutcome.Expected) return 9;
                session.Reset();
                if (session.Current != p.Steps[0] || session.Result != null || session.Decisions.Count != 0) return 10;
            }
            return 0;
        }
        static bool Terminates(GuidePlan p, string id, HashSet<string> path)
        {
            if (id == null) return true;
            if (!path.Add(id)) return false;
            GuideStep s = p.Find(id);
            if (s == null) return false;
            foreach (GuideOutcome o in Enum.GetValues(typeof(GuideOutcome)))
                if (!Terminates(p, s.Next(o), new HashSet<string>(path))) return false;
            return true;
        }
    }

    public sealed class GuideRunResult
    {
        public readonly string Rtf, Status;
        public readonly Theme Palette;
        public readonly bool Completed;
        public GuideRunResult(string rtf, string status, bool completed, Theme palette = null) { Rtf = rtf; Status = status; Completed = completed; Palette = palette ?? Skin.Current; }
    }

    public sealed class GuideDecision
    {
        public readonly GuideStep Step;
        public readonly GuideOutcome Outcome;
        public GuideDecision(GuideStep step, GuideOutcome outcome) { Step = step; Outcome = outcome; }
    }

    public sealed class GuideSession
    {
        public readonly GuidePlan Plan;
        public readonly List<GuideDecision> Decisions = new List<GuideDecision>();
        public GuideStep Current { get; private set; }
        public GuideRunResult Result;
        public GuideSession(GuidePlan plan) { Plan = plan; Reset(); }
        public bool Advance(GuideOutcome result)
        {
            if (Current == null || (result != GuideOutcome.Unverified && (Result == null || !Result.Completed))) return false;
            Decisions.Add(new GuideDecision(Current, result));
            Current = Plan.Find(Current.Next(result));
            Result = null;
            return true;
        }
        public bool Back()
        {
            if (Decisions.Count == 0) return false;
            Current = Decisions[Decisions.Count - 1].Step;
            Decisions.RemoveAt(Decisions.Count - 1);
            Result = null;
            return true;
        }
        public void Reset() { Current = Plan.Steps[0]; Result = null; Decisions.Clear(); }
        public string Summary(Func<string,string> name)
        {
            var b = new StringBuilder();
            b.AppendLine(GuideCatalog.L("Manual observations (session only)", "Ręczne obserwacje (tylko ta sesja)"));
            foreach (GuideDecision d in Decisions)
            {
                b.AppendLine("\r\n" + name(d.Step.Command) + "\r\n" + GuideCatalog.OutcomeName(d.Outcome));
                if (d.Outcome != GuideOutcome.Expected) b.AppendLine(d.Step.Advice);
            }
            if (Current != null)
                b.AppendLine("\r\n" + GuideCatalog.L("Next check: ", "Kolejny test: ") + name(Current.Command));
            else
                b.AppendLine("\r\n" + Plan.Ending);
            return b.ToString();
        }
    }

    public sealed class GuidedDiagnosticDialog : Form
    {
        public readonly GuideSession Session;
        readonly Func<string, Entry> lookup;
        readonly Func<string, Task<GuideRunResult>> runner;
        readonly Action showConsole;
        readonly Label stepTitle, prompt, state;
        readonly RichTextBox output;
        readonly TextBox history;
        readonly Button run, expected, problem, unknown, console, back, reset, close;
        bool running;
        static string L(string en, string pl) { return GuideCatalog.L(en, pl); }

        public GuidedDiagnosticDialog(GuideSession session, Func<string, Entry> lookup, Func<string, Task<GuideRunResult>> runner, Action showConsole)
        {
            Session = session; this.lookup = lookup; this.runner = runner; this.showConsole = showConsole;
            Text = L("Guided troubleshooting", "Diagnostyka krok po kroku") + " - " + Session.Plan.Name;
            ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96f, 96f); AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(940, 680); MinimumSize = new Size(660, 540);
            BackColor = Skin.Bg; ForeColor = Skin.Text;
            Skin.ThemeCaption(this);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(14), BackColor = Skin.Bg, Margin = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(layout);
            var heading = Skin.Label(Session.Plan.Name, 19, true);
            stepTitle = Skin.Label("", 13, true);
            stepTitle.ForeColor = Skin.Accent;
            prompt = Skin.Label("", 10);
            prompt.TextAlign = ContentAlignment.TopLeft;
            state = Skin.Label("", 9);
            state.ForeColor = Skin.Muted;
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(stepTitle, 0, 1);
            layout.Controls.Add(prompt, 0, 2);
            layout.Controls.Add(state, 0, 3);

            var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            columns.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            columns.Controls.Add(Skin.Label(L("Console output", "Wynik konsoli"), 9, true), 0, 0);
            columns.Controls.Add(Skin.Label(L("Session observations", "Obserwacje w sesji"), 9, true), 1, 0);
            output = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, WordWrap = false, ScrollBars = RichTextBoxScrollBars.Both,
                BackColor = Skin.ConsoleBg, ForeColor = Skin.Text, Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.None, DetectUrls = false };
            history = Skin.TextBox(true); history.WordWrap = true; history.ScrollBars = ScrollBars.Vertical;
            Skin.DarkScroll(output); Skin.DarkScroll(history);
            columns.Controls.Add(output, 0, 1);
            columns.Controls.Add(history, 1, 1);
            layout.Controls.Add(columns, 0, 4);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, Padding = new Padding(0, 8, 0, 0), BackColor = Skin.Bg };
            run = Skin.Button(L("Run this check", "Uruchom test"), true);
            expected = Skin.Button(L("Expected", "Zgodne z oczekiwaniem"));
            problem = Skin.Button(L("Problem observed", "Zauważono problem"));
            unknown = Skin.Button(L("Not verified / skip", "Niezweryfikowane / pomiń"));
            actions.Controls.AddRange(new Control[] { run, expected, problem, unknown });
            layout.Controls.Add(actions, 0, 5);
            var lower = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, BackColor = Skin.Bg };
            console = Skin.Button(L("Open operations console", "Otwórz konsolę"));
            back = Skin.Button(L("Previous step", "Poprzedni krok"));
            reset = Skin.Button(L("Start over", "Zacznij od nowa"));
            var copy = Skin.Button(L("Copy observations", "Kopiuj obserwacje"));
            close = Skin.Button(L("Close", "Zamknij"));
            lower.Controls.AddRange(new Control[] { console, back, reset, copy, close });
            layout.Controls.Add(lower, 0, 6);
            run.Click += async (s,e) => await RunStep();
            expected.Click += (s,e) => Advance(GuideOutcome.Expected);
            problem.Click += (s,e) => Advance(GuideOutcome.Problem);
            unknown.Click += (s,e) => Advance(GuideOutcome.Unverified);
            console.Click += (s,e) => { if (!running && showConsole != null) { Hide(); showConsole(); } };
            back.Click += (s,e) => { if (!running && Session.Back()) UpdatePage(); };
            reset.Click += (s,e) => { if (!running) { Session.Reset(); UpdatePage(); } };
            copy.Click += (s,e) => Skin.SetClipboard(this, Session.Summary(NameFor));
            close.Click += (s,e) => Close();
            FormClosing += (s,e) => { if (running && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
            UpdatePage();
        }

        string NameFor(string title) { Entry e = lookup(title); return e == null ? title : e.Name; }
        void Advance(GuideOutcome outcome)
        {
            if (!running && Session.Advance(outcome)) UpdatePage();
        }
        void UpdatePage()
        {
            GuideStep step = Session.Current;
            history.Text = Session.Summary(NameFor);
            output.Clear();
            if (step == null)
            {
                stepTitle.Text = L("Path completed", "Ścieżka zakończona");
                prompt.Text = Session.Plan.Ending;
                state.Text = L("These are manual observations, not a confirmed diagnosis.", "To ręczne obserwacje, nie potwierdzona diagnoza.");
                output.Text = L("No automatic repair was performed. Use the observations to choose the next action.", "Nie wykonano automatycznej naprawy. Wybierz kolejne działanie na podstawie obserwacji.");
            }
            else
            {
                stepTitle.Text = L("Step ", "Krok ") + (Session.Decisions.Count + 1) + "  -  " + NameFor(step.Command);
                prompt.Text = step.Prompt;
                if (Session.Result != null)
                {
                    state.Text = Session.Result.Status + "\r\n" + (Session.Result.Completed
                        ? L("Review the actual result, then choose an observation.", "Sprawdź rzeczywisty wynik i wybierz obserwację.")
                        : L("Test not completed. Retry or mark not verified.", "Test nieukończony. Ponów lub oznacz jako niezweryfikowany."));
                    try { output.Rtf = ExecutionPanel.RecolorConsoleRtf(Session.Result.Rtf, Session.Result.Palette, Skin.Current); } catch { output.Text = Session.Result.Status; }
                    output.BackColor = Skin.ConsoleBg;
                    output.SelectionStart = 0; output.ScrollToCaret();
                }
                else
                {
                    Entry entry = lookup(step.Command);
                    state.Text = !GuideCatalog.Runnable(entry) ? L("This check is not available in the catalog.", "Ten test jest niedostępny w katalogu.")
                        : entry.Admin ? L("Requires administrator approval. No test runs until requested.", "Wymaga zgody administratora. Test uruchamia się tylko na polecenie.")
                        : L("No test runs until requested. Choose Not verified if you cannot check.", "Test uruchamia się tylko na polecenie. Wybierz Niezweryfikowane, jeśli nie możesz sprawdzić.");
                    output.Text = L("Run this check to see its console output. Choose an observation based on the output, not merely an exit code.", "Uruchom test, aby zobaczyć jego wynik. Wybierz obserwację na podstawie wyniku, nie tylko kodu zakończenia.");
                }
            }
            run.Enabled = !running && step != null && GuideCatalog.Runnable(lookup(step.Command));
            run.Text = Session.Result == null ? L("Run this check", "Uruchom test") : L("Run again", "Uruchom ponownie");
            expected.Enabled = problem.Enabled = !running && step != null && Session.Result != null && Session.Result.Completed;
            unknown.Enabled = !running && step != null;
            console.Enabled = !running && Session.Result != null && showConsole != null;
            back.Enabled = !running && Session.Decisions.Count > 0;
            reset.Enabled = !running && (Session.Decisions.Count > 0 || Session.Result != null);
            close.Enabled = !running;
        }
        async Task RunStep()
        {
            GuideStep step = Session.Current;
            if (running || step == null || !GuideCatalog.Runnable(lookup(step.Command))) return;
            running = true;
            Session.Result = null;
            UpdatePage();
            Hide(); // console remains interactive for Stop, prompts and UAC
            try
            {
                Session.Result = await runner(step.Command);
                if (Session.Result == null) Session.Result = new GuideRunResult("", L("Check did not start.", "Test nie wystartował."), false);
            }
            catch (Exception ex) { Session.Result = new GuideRunResult("", L("Check could not be completed: ", "Test nie został ukończony: ") + ex.Message, false); }
            finally
            {
                running = false;
                if (!IsDisposed && Owner != null && !Owner.IsDisposed)
                {
                    UpdatePage();
                    Show();
                    Activate();
                }
            }
        }
    }
}

