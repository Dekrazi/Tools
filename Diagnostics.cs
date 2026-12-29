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
    // Stable identifiers and provider provenance; no diagnosis from localized error prose.
    public enum FindingState { Passed, Information, Warning, Critical, Unavailable, Unsupported, NotTested }
    public sealed class DiagnosticFinding
    {
        public string Id, Title, Evidence, Next, Command;
        public FindingState State;
    }

    public static class DiagnosticEngine
    {
        public static string L(string en, string pl) { return Loc.Pl ? pl : en; }
        public static bool Actionable(DiagnosticFinding f) { return f.State == FindingState.Warning || f.State == FindingState.Critical; }
        public static bool Unverified(DiagnosticFinding f) { return f.State == FindingState.Unavailable || f.State == FindingState.Unsupported || f.State == FindingState.NotTested; }
        public static string StateName(FindingState state)
        {
            switch (state)
            {
                case FindingState.Passed: return L("Passed (limited check)", "Zaliczono (zakres kontroli)");
                case FindingState.Information: return L("Context", "Informacja");
                case FindingState.Warning: return L("Investigate", "Sprawdź");
                case FindingState.Critical: return L("Urgent", "Pilne");
                case FindingState.Unsupported: return L("Unsupported / N/A", "Brak obsługi / N/D");
                case FindingState.NotTested: return L("Not tested", "Nie testowano");
                default: return L("Could not verify", "Nie zweryfikowano");
            }
        }

        const string Disk = "Physical disks and health", Smart = "SMART counters (temperature, wear, power-on hours, errors)", Volumes = "Volumes and free space";
        const string Shutdown = "Crashes and unexpected shutdowns (IDs 41, 1001, 6008)", Whea = "Hardware errors (WHEA, last 20)", Gpu = "GPU and driver details";
        const string Devices = "Devices with errors", Network = "IP / gateway / DNS details", Reboot = "Check for a pending reboot";
        const string Sys = "Last 20 system errors", App = "Last 20 application errors", Crash = "Last crash summary (stop code and minidumps)";

        static DiagnosticFinding F(string id, FindingState state, string title, string evidence, string next, string command)
        {
            return new DiagnosticFinding { Id = id, State = state, Title = title, Evidence = evidence, Next = next, Command = command };
        }
        static bool Available(string v) { return !string.IsNullOrWhiteSpace(v) && !v.Equals("Unknown", StringComparison.OrdinalIgnoreCase) && !v.Equals("n/a", StringComparison.OrdinalIgnoreCase); }
        static bool Number(double v) { return !double.IsNaN(v) && v >= 0; }
        static bool Is(string x, string y) { return string.Equals(x, y, StringComparison.OrdinalIgnoreCase); }
        static string Why(DashData d, string id)
        {
            string reason = d.Get("reason." + id);
            string[] parts = reason.Split('|');
            string code = parts[0];
            string text = code == "access" ? L("Access denied. Retry as administrator.", "Odmowa dostępu. Ponów jako administrator.") :
                code == "unsupported" ? L("The required provider or property is not supported on this hardware/Windows configuration.", "Wymagany dostawca lub właściwość nie jest obsługiwana na tej konfiguracji sprzętu/Windows.") :
                code == "empty" ? L("The provider returned no applicable data.", "Dostawca nie zwrócił odpowiednich danych.") :
                code == "notapplicable" ? L("This check is not applicable to this hardware.", "Ta kontrola nie dotyczy tego sprzętu.") :
                code == "failed" ? L("The Windows query failed.", "Zapytanie Windows nie powiodło się.") :
                L("No verified reading was obtained. The cause was not reported.", "Nie uzyskano zweryfikowanego odczytu. Nie zgłoszono przyczyny.");
            if (parts.Length > 1 && parts[1].Length > 0) text += " [" + parts[1] + "]";
            return text;
        }
        static DiagnosticFinding Missing(DashData d, string id, string title, string next, string cmd)
        {
            string reason = d.Get("reason." + id);
            var state = reason.StartsWith("unsupported", StringComparison.Ordinal) || reason.StartsWith("notapplicable", StringComparison.Ordinal) ? FindingState.Unsupported : FindingState.Unavailable;
            return F(id, state, title, Why(d, id), next, cmd);
        }

        static string NextFor(string command)
        {
            switch (command)
            {
                case Disk:
                case Smart:
                    return L("Back up important data first if disk errors or degradation are present; verify the affected drive in SMART details or manufacturer diagnostics before load tests or repairs.", "Jeśli występują błędy lub pogorszenie stanu dysku, najpierw wykonaj kopię danych; sprawdź wskazany dysk w szczegółach SMART lub narzędziu producenta przed testami obciążeniowymi lub naprawą.");
                case Volumes:
                    return L("Review free space and large folders on the affected volume before removing any files.", "Sprawdź wolne miejsce i duże foldery wskazanego woluminu przed usuwaniem plików.");
                case Shutdown:
                    return L("Check Reliability Monitor and stop-code/minidump records around the restart. Event 41 identifies an unclean shutdown, not a faulty PSU, RAM or other part.", "Sprawdź Monitor niezawodności oraz kody zatrzymania/minizrzuty w pobliżu restartu. Zdarzenie 41 oznacza niepoprawne wyłączenie, a nie uszkodzenie zasilacza, RAM ani innej części.");
                case Whea:
                    return L("Inspect the WHEA record's error type, severity and affected hardware. Correlate with the symptom; choose a controlled CPU/RAM/PCIe test only after identifying the source.", "Sprawdź typ błędu WHEA, poziom i wskazany sprzęt. Porównaj z objawem; wybierz test CPU/RAM/PCIe dopiero po ustaleniu źródła.");
                case Devices:
                    return L("Open Device Manager, inspect the device and exact error code, and verify the manufacturer's correct driver. Do not remove drivers blindly.", "Otwórz Menedżer urządzeń, sprawdź urządzenie i dokładny kod błędu oraz właściwy sterownik producenta. Nie usuwaj sterowników w ciemno.");
                case Network:
                    return L("Inspect link, IP, default route and DNS. Then run the manual gateway/internet latency test and DNS lookup if connectivity is expected.", "Sprawdź połączenie, IP, trasę domyślną i DNS. Jeśli połączenie jest oczekiwane, uruchom ręczny test bramy/internetu i zapytanie DNS.");
                case Reboot:
                    return L("Review the pending-restart reason, save work and arrange a safe restart.", "Sprawdź powód oczekującego restartu, zapisz pracę i zaplanuj bezpieczny restart.");
                case Gpu:
                    return L("Check driver version, cooling and display recovery details; if symptoms persist, choose a controlled GPU test.", "Sprawdź wersję sterownika, chłodzenie i szczegóły odzyskania ekranu; jeśli objaw się powtarza, wybierz kontrolowany test GPU.");
                case "Battery wear":
                    return L("Compare design and full-charge capacity; test runtime on battery before recommending replacement.", "Porównaj pojemność projektową i pełne naładowanie; sprawdź czas pracy na baterii przed zaleceniem wymiany.");
                case "ACPI thermal zone (not CPU core temperature)":
                    return L("Check cooling and a supported hardware sensor. ACPI zone temperature is not CPU core temperature.", "Sprawdź chłodzenie i obsługiwany czujnik sprzętowy. Temperatura strefy ACPI nie jest temperaturą rdzenia CPU.");
                default:
                    return L("Review the associated tool and compare with the reported symptom before changing anything.", "Sprawdź powiązane narzędzie i porównaj z objawem przed wprowadzeniem zmian.");
            }
        }

        static void Count(List<DiagnosticFinding> list, DashData d, string key, string title, string cmd)
        {
            double n = d.Num(key);
            if (!Number(n)) list.Add(Missing(d, key, title, NextFor(cmd), cmd));
            else if (n == 0) list.Add(F(key, FindingState.Passed, title, L("No matching events/devices in the queried data.", "Brak pasujących zdarzeń/urządzeń w odczytanych danych."), "", null));
            else if (!list.Any(x => x.Command == cmd && Actionable(x)))
                list.Add(F(key, FindingState.Warning, title, L("Matching records: ", "Pasujące wpisy: ") + n.ToString(CultureInfo.CurrentCulture), NextFor(cmd), cmd));
        }

        // Provider/id/count, newest timestamp, oldest timestamp and optional safe event metadata.
        // Never forward entire EventData or formatted messages (which may contain private paths or values).
        sealed class EventGroup
        {
            public string Key, Provider, Id, First, Last, Detail;
            public int Count;
        }
        static List<EventGroup> Groups(DashData d, string key)
        {
            var groups = new List<EventGroup>();
            foreach (var pair in d.Values.Where(x => x.Key.StartsWith("event." + key + ".", StringComparison.Ordinal)))
            {
                var a = pair.Value.Split('|');
                int n;
                if (a.Length != 7 || !int.TryParse(a[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1) continue;
                groups.Add(new EventGroup { Key = pair.Key, Provider = a[0], Id = a[1], Count = n, Last = a[3], First = a[4], Detail = a[5] + (a[6].Length == 0 ? "" : " " + a[6]) });
            }
            return groups.OrderByDescending(g => g.Count).ThenByDescending(g => g.Last).ToList();
        }
        static string EventText(EventGroup g)
        {
            return g.Provider + " / ID " + g.Id + " • " + g.Count + L(" event(s)", " zdarzeń") +
                "\n" + L("First / last in sample: ", "Pierwsze / ostatnie w próbce: ") + g.First + " / " + g.Last +
                (g.Detail.Trim().Length != 0 ? "\n" + g.Detail : "");
        }
        static string GroupEvidence(DashData d, string category)
        {
            var g = Groups(d, category);
            string evidence = string.Join("\n\n", g.Select(EventText));
            if (g.Count > 0) evidence += "\n" + L("Showing up to eight largest provider/event groups.", "Pokazano do ośmiu największych grup źródła/zdarzenia.");
            if (d.Get("sample." + category) == "1") evidence += "\n" + L("Limited to the newest 1,000 records; counts are minimums.", "Próbka obejmuje 1000 najnowszych wpisów; liczby są wartościami minimalnymi.");
            return evidence.Trim();
        }

        static void EventCheck(List<DiagnosticFinding> list, DashData d, string key, string category, string title, string cmd)
        {
            double n = d.Num(key);
            if (!Number(n)) { list.Add(Missing(d, key, title, NextFor(cmd), cmd)); return; }
            if (n == 0) { list.Add(F(key, FindingState.Passed, title, L("No matching records in the last 30 days of queried logs/providers.", "Brak pasujących wpisów z ostatnich 30 dni w sprawdzonych dziennikach/dostawcach."), "", null)); return; }
            string evidence = GroupEvidence(d, category);
            string prefix = L("Matching records: ", "Pasujące wpisy: ") + n.ToString(CultureInfo.CurrentCulture);
            list.Add(F(key, FindingState.Warning, title, prefix + (evidence.Length == 0 ? "" : "\n\n" + evidence), NextFor(cmd), cmd));
        }

        static void GeneralErrors(List<DiagnosticFinding> list, DashData d, string key, string category, bool application)
        {
            string title = application ? L("Application crashes", "Awarie aplikacji") : L("System error history", "Historia błędów systemu");
            string cmd = application ? App : Sys;
            double n = d.Num(key);
            if (!Number(n)) { list.Add(Missing(d, key, title, L("Open Event Viewer and inspect the relevant log.", "Otwórz Podgląd zdarzeń i sprawdź odpowiedni dziennik."), cmd)); return; }
            if (n == 0) { list.Add(F(key, FindingState.Passed, title, L("No matching records in available logs.", "Brak pasujących wpisów w dostępnych dziennikach."), "", null)); return; }
            var g = Groups(d, category);
            var related = g.Where(x => x.Provider != "disk" && x.Provider != "Microsoft-Windows-WHEA-Logger" && x.Provider != "Display" && x.Provider != "Microsoft-Windows-WER-SystemErrorReporting").Take(6).ToList();
            foreach (var e in related)
            {
                bool repeated = e.Count >= 3;
                string test = application
                    ? L("Check the faulting application/module in Reliability Monitor, then reproduce the reported symptom and verify app updates/dependencies.", "Sprawdź aplikację/moduł ulegający awarii w Monitorze niezawodności, odtwórz zgłoszony objaw i sprawdź aktualizacje/zależności programu.")
                    : L("Open the exact provider/event ID in Event Viewer. Compare timestamps with the symptom; inspect the affected component before repairing anything.", "Otwórz dokładne źródło i identyfikator w Podglądzie zdarzeń. Porównaj czas z objawem; sprawdź wskazany składnik przed naprawą.");
                string follow = application ? "Reliability Monitor" : Sys;
                if (Is(e.Provider, "Service Control Manager"))
                {
                    follow = "Services console";
                    test = L("Check the named service, its startup type, dependencies and error details. A stopped trigger-start service can be normal; do not restart all services.", "Sprawdź wskazaną usługę, typ uruchomienia, zależności i szczegóły błędu. Zatrzymana usługa uruchamiana wyzwalaczem może być normalna; nie restartuj wszystkich usług.");
                }
                else if (Is(e.Provider, "Microsoft-Windows-WindowsUpdateClient"))
                {
                    follow = "Open Windows Update";
                    test = L("Review update history and the failure code. If Windows servicing is affected, run DISM check component store before a repair.", "Sprawdź historię aktualizacji i kod błędu. Jeśli problem dotyczy serwisowania Windows, sprawdź magazyn składników DISM przed naprawą.");
                }
                else if (Is(e.Provider, "Ntfs") || Is(e.Provider, "Microsoft-Windows-Ntfs"))
                {
                    follow = "Online NTFS scan";
                    test = L("Identify the volume and back up data if errors are suspected; then use a read-only/online filesystem scan, not an automatic fix.", "Ustal wolumin i wykonaj kopię danych przy podejrzeniu błędów; następnie użyj skanowania systemu plików online, a nie automatycznej naprawy.");
                }
                string title2 = (repeated ? L("Recurring: ", "Powtarza się: ") : L("Recorded: ", "Zarejestrowano: ")) + e.Provider + " / ID " + e.Id + " (" + e.Count + ")";
                list.Add(F(e.Key, repeated || application ? FindingState.Warning : FindingState.Information, title2, EventText(e), test, follow));
            }
            string evidence = L("Matching records: ", "Pasujące wpisy: ") + n + "\n" + GroupEvidence(d, category);
            list.Add(F(key, FindingState.Information, title, evidence, L("Counts alone do not establish a fault. Review the event groups above.", "Same liczby nie potwierdzają awarii. Przejrzyj powyższe grupy zdarzeń."), cmd));
        }

        static void Setting(List<DiagnosticFinding> list, DashData d, string key, string title, string command)
        {
            string v = d.Get(key);
            if (v != "0" && v != "1") { list.Add(Missing(d, key, title, L("Review the setting manually.", "Sprawdź ustawienie ręcznie."), command)); return; }
            var state = v == "1" ? FindingState.Passed : FindingState.Warning;
            string evidence = v == "1" ? L("Windows reports enabled.", "Windows zgłasza włączenie.") : L("Windows reports disabled. This may be intentional or managed; verify the actual policy.", "Windows zgłasza wyłączenie. Może być celowe lub zarządzane; zweryfikuj zasady.");
            if (v == "0" && (key == "check.defender" || key == "check.realtime"))
            {
                double count = d.Num("check.antivirus.registered");
                if (Number(count)) evidence += "\n" + L("Registered Security Center antivirus products: ", "Antywirusy zarejestrowane w Centrum zabezpieczeń: ") + count;
            }
            list.Add(F(key, state, title, evidence, v == "1" ? "" : L("Verify security policy/other active protection. Do not modify settings automatically.", "Zweryfikuj zasady zabezpieczeń/inną aktywną ochronę. Nie zmieniaj ustawień automatycznie."), v == "1" ? null : command));
        }

        public static List<DiagnosticFinding> Evaluate(DashData d, bool extended)
        {
            var list = new List<DiagnosticFinding>();
            if (d == null) { list.Add(F("scan", FindingState.Unavailable, L("Diagnostic scan", "Skan diagnostyczny"), L("Scan returned no data.", "Skan nie zwrócił danych."), L("Retry the read-only scan.", "Ponów skan tylko do odczytu."), null)); return list; }
            int occurrence = 0;
            foreach (var w in d.Warnings)
            {
                if (w.Length < 3 || string.IsNullOrWhiteSpace(w[1])) continue;
                string cmd = w[2];
                // In the full view, structured event, volume, reboot and network rules replace their generic summaries.
                if (extended && (cmd == Shutdown || cmd == Whea || cmd == Volumes || cmd == Reboot || cmd == Network)) continue;
                FindingState state = w[0] == "red" ? FindingState.Critical : (w[0] == "amber" ? FindingState.Warning : FindingState.Information);
                if (cmd == Shutdown || cmd == "ACPI thermal zone (not CPU core temperature)" || cmd == "Battery wear") state = FindingState.Warning;
                list.Add(F("collector:" + cmd + ":" + (++occurrence), state, w[1], w[1], NextFor(cmd), cmd));
            }
            Count(list, d, "check.devices", L("Device Manager errors (excluding disabled/non-present)", "Błędy Menedżera urządzeń (bez wyłączonych/niepodłączonych)"), Devices);
            if (extended && (d.Num("check.devices.disabled") > 0 || d.Num("check.devices.disconnected") > 0))
                list.Add(F("check.devices.context", FindingState.Information, L("Disabled or non-present devices", "Wyłączone lub niepodłączone urządzenia"),
                    L("Code 22 (disabled): ", "Kod 22 (wyłączone): ") + d.Get("check.devices.disabled") +
                    L("; code 45 (not present): ", "; kod 45 (niepodłączone): ") + d.Get("check.devices.disconnected") +
                    L(". These can be intentional; verify only if a device is expected to work.", ". Mogą być celowe; sprawdź tylko urządzenia, które powinny działać."),
                    "", null));
            if (!extended)
            {
                Count(list, d, "check.shutdowns", L("Unexpected shutdowns (30 days)", "Nieoczekiwane wyłączenia (30 dni)"), Shutdown);
                Count(list, d, "check.whea", L("WHEA records (30 days)", "Wpisy WHEA (30 dni)"), Whea);
                return list;
            }

            // Event groups identify sources and IDs, not inferred component failures.
            EventCheck(list, d, "check.shutdowns", "shutdown", L("Unexpected shutdowns (30 days)", "Nieoczekiwane wyłączenia (30 dni)"), Shutdown);
            EventCheck(list, d, "check.whea", "whea", L("Hardware error events (WHEA)", "Zdarzenia błędów sprzętowych (WHEA)"), Whea);
            EventCheck(list, d, "check.diskerrors", "disk", L("Storage I/O error events", "Zdarzenia błędów wejścia/wyjścia dysków"), Disk);
            EventCheck(list, d, "check.display", "display", L("Display recovery events", "Zdarzenia odzyskania ekranu"), Gpu);
            EventCheck(list, d, "check.bugcheck", "bugcheck", L("Windows stop-code events", "Zdarzenia kodów zatrzymania Windows"), Crash);
            GeneralErrors(list, d, "check.systemerrors", "system", false);
            GeneralErrors(list, d, "check.appcrash", "app", true);
            foreach (var key in new[] { "whea", "display", "bugcheck" })
            {
                if (d.Num("near." + key) > 0)
                    list.Add(F("correlation." + key, FindingState.Warning, L("Events near an unexpected restart: ", "Zdarzenia blisko nieoczekiwanego restartu: ") + key,
                        L("Matching events within 10 minutes of up to 30 newest logged shutdowns/restarts: ", "Pasujące zdarzenia w ciągu 10 minut od maksymalnie 30 najnowszych zarejestrowanych wyłączeń/restartów: ") + d.Num("near." + key) +
                        L(". Logs can be written after reboot; timing is not proof of cause.", ". Wpisy mogą powstać po restarcie; czas nie dowodzi przyczyny."),
                        key == "whea" ? NextFor(Whea) : (key == "display" ? NextFor(Gpu) : L("Inspect stop codes and minidumps before testing components.", "Sprawdź kody zatrzymania i minizrzuty przed testami części.")),
                        key == "whea" ? Whea : (key == "display" ? Gpu : Crash)));
            }

            // Health flags are limited provider checks. Healthy disks never get a backup/repair recommendation.
            if (d.Disks.Count == 0) list.Add(Missing(d, "disk.inventory", L("Physical disk health", "Stan dysków fizycznych"), L("Inspect disk inventory and manufacturer diagnostics.", "Sprawdź wykaz dysków i diagnostykę producenta."), Disk));
            int disk = 0;
            foreach (var k in d.Disks)
            {
                ++disk; if (k.Length < 4) continue;
                string id = "disk:" + disk;
                if (Is(k[3], "Healthy")) list.Add(F(id + ":status", FindingState.Passed, L("Disk-reported health: ", "Stan zgłaszany przez dysk: ") + k[0], L("Storage provider reports Healthy; no surface or stress test was performed.", "Dostawca zgłasza Healthy; nie wykonano testu powierzchni ani obciążenia."), "", null));
                else if (!Is(k[3], "Warning") && !Is(k[3], "Unhealthy")) list.Add(F(id + ":status", FindingState.Unavailable, L("Disk-reported health: ", "Stan zgłaszany przez dysk: ") + k[0], Why(d, "disk.inventory"), L("Check SMART details or the manufacturer's read-only diagnostics.", "Sprawdź szczegóły SMART lub diagnostykę tylko do odczytu producenta."), Smart));
                else if (!list.Any(x => x.Command == Disk && x.Evidence.IndexOf(k[0], StringComparison.OrdinalIgnoreCase) >= 0))
                    list.Add(F(id + ":status", Is(k[3], "Unhealthy") ? FindingState.Critical : FindingState.Warning, L("Disk health alert: ", "Ostrzeżenie o stanie dysku: ") + k[0], k[3], NextFor(Disk), Disk));
                double temperature = k.Length > 4 ? DashData.ToNum(k[4]) : double.NaN, wearPct = k.Length > 5 ? DashData.ToNum(k[5]) : double.NaN;
                bool temp = Number(temperature) && temperature > 0 && temperature <= 120;
                bool wear = Number(wearPct) && wearPct <= 100;
                string readings = (temp ? L("Temperature: ", "Temperatura: ") + k[4] + " C. " : "") + (wear ? L("Wear: ", "Zużycie: ") + k[5] + "%. " : "");
                bool ssd = k[2].IndexOf("SSD", StringComparison.OrdinalIgnoreCase) >= 0 || k[2].IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!temp || (ssd && !wear))
                    list.Add(F(id + ":sensors", d.Get("reason." + id + ".telemetry").StartsWith("unsupported", StringComparison.Ordinal) ? FindingState.Unsupported : FindingState.Unavailable,
                        L("Missing disk telemetry: ", "Brak telemetrii dysku: ") + k[0],
                        readings + Why(d, id + ".telemetry") + " " + L("Temperature/wear are not proof of overall health.", "Temperatura/zużycie nie dowodzą ogólnej sprawności."),
                        L("Use the SMART counters tool with admin rights if access was denied; otherwise use a supported manufacturer diagnostic.", "Użyj narzędzia liczników SMART jako administrator, jeśli odmówiono dostępu; w innym przypadku użyj obsługiwanej diagnostyki producenta."), Smart));
                else if (readings.Length > 0) list.Add(F(id + ":sensors", FindingState.Information, L("Disk telemetry: ", "Telemetria dysku: ") + k[0], readings, "", null));
            }
            if (!Number(d.Num("check.smart"))) list.Add(Missing(d, "check.smart", L("Legacy SMART failure prediction", "Starsza predykcja awarii SMART"), L("This WMI prediction interface may not cover NVMe/RAID/USB drives. Check per-drive SMART in a compatible tool.", "Starszy interfejs WMI może nie obsługiwać dysków NVMe/RAID/USB. Sprawdź SMART poszczególnych dysków obsługiwanym narzędziem."), "SMART details"));
            else if (d.Num("check.smart") > 0 && !list.Any(x => x.Command == Smart && x.State == FindingState.Critical))
                list.Add(F("check.smart", FindingState.Critical, L("SMART predicts failure", "SMART przewiduje awarię"), L("Failure prediction from a storage provider.", "Dostawca pamięci masowej zgłosił przewidywaną awarię."), NextFor(Smart), Smart));
            else if (d.Num("check.smart") == 0) list.Add(F("check.smart", FindingState.Information, L("Legacy SMART prediction", "Starsza predykcja SMART"), L("No failure predicted for provider-covered drives: ", "Brak przewidywanej awarii dla dysków obsłużonych przez dostawcę: ") + d.Get("check.smart.providers") + L(". Coverage can be incomplete.", ". Pokrycie może być niepełne."), "", null));
            if (d.Volumes.Count == 0) list.Add(Missing(d, "volumes", L("Volume free space", "Wolne miejsce na woluminach"), NextFor(Volumes), Volumes));
            foreach (var v in d.Volumes)
            {
                if (v.Length < 4) continue;
                double total = DashData.ToNum(v[2]), free = DashData.ToNum(v[3]);
                if (!Number(free) || !(total > 0) || free > total) { list.Add(Missing(d, "volumes", L("Free space: ", "Wolne miejsce: ") + v[0], NextFor(Volumes), Volumes)); continue; }
                double pct = free / total * 100;
                FindingState state = pct < 5 ? FindingState.Critical : pct < 10 ? FindingState.Warning : FindingState.Passed;
                list.Add(F("volume:" + v[0], state, L("Free space: ", "Wolne miejsce: ") + v[0],
                    string.Format(CultureInfo.CurrentCulture, "{0:0.#} / {1:0.#} GB ({2:0.#}%)", free, total, pct), state == FindingState.Passed ? "" : NextFor(Volumes), state == FindingState.Passed ? null : Volumes));
                if (!Available(d.Get("dirty." + v[0]))) list.Add(Missing(d, "dirty." + v[0], L("Volume dirty bit: ", "Znacznik dirty woluminu: ") + v[0], L("Verify filesystem type and state in the storage tools if symptoms suggest corruption.", "Sprawdź typ i stan systemu plików w narzędziach dyskowych, jeśli objawy wskazują uszkodzenie."), Disk));
            }
            foreach (var pair in d.Values.Where(x => x.Key.StartsWith("dirty.", StringComparison.Ordinal)))
            {
                string vol = pair.Key.Substring(6);
                if (pair.Value != "0" && pair.Value != "1") continue;
                bool dirty = pair.Value == "1";
                list.Add(F("filesystem:" + vol, dirty ? FindingState.Warning : FindingState.Passed, L("Volume dirty bit: ", "Znacznik dirty woluminu: ") + vol,
                    dirty ? L("Windows reports the volume is dirty; check why before repairing.", "Windows zgłasza znacznik dirty; sprawdź przyczynę przed naprawą.") : L("Clear dirty bit; this is not a filesystem integrity scan.", "Znacznik dirty jest wyłączony; to nie skan integralności systemu plików."),
                    dirty ? L("Back up important data and start the online NTFS scan if appropriate for the affected filesystem.", "Wykonaj kopię ważnych danych i uruchom skan NTFS online, jeśli właściwy dla danego systemu plików.") : "", dirty ? (Is(d.Get("filesystem." + vol), "NTFS") ? "Online NTFS scan" : Disk) : null));
            }

            // Readings not equivalent to stress tests are context or explicitly marked not tested.
            if (Available(d.Get("cpu.health"))) list.Add(F("cpu.status", Is(d.Get("cpu.health"), "OK") ? FindingState.Passed : FindingState.Warning, L("CPU device status", "Stan urządzenia CPU"), d.Get("cpu.health") + L(" (Windows device status only; no load test performed).", " (tylko stan urządzenia w Windows; nie wykonano testu obciążenia)."), Is(d.Get("cpu.health"), "OK") ? "" : L("Inspect CPU inventory and system errors.", "Sprawdź wykaz CPU i błędy systemu."), Is(d.Get("cpu.health"), "OK") ? null : "Full CPU information"));
            else list.Add(Missing(d, "cpu.health", L("CPU device status", "Stan urządzenia CPU"), L("Inspect CPU inventory.", "Sprawdź wykaz CPU."), "Full CPU information"));
            if (Available(d.Get("gpu.health"))) list.Add(F("gpu.status", Is(d.Get("gpu.health"), "OK") ? FindingState.Passed : FindingState.Warning, L("GPU device status", "Stan urządzenia GPU"), d.Get("gpu.health") + L(" (Windows device status only; no load test performed).", " (tylko stan urządzenia w Windows; nie wykonano testu obciążenia)."), Is(d.Get("gpu.health"), "OK") ? "" : NextFor(Gpu), Is(d.Get("gpu.health"), "OK") ? null : Gpu));
            else list.Add(Missing(d, "gpu.health", L("GPU device status", "Stan urządzenia GPU"), NextFor(Gpu), Gpu));
            list.Add(F("cpu.temp", FindingState.Unsupported, L("CPU core temperature", "Temperatura rdzeni CPU"),
                L("Windows does not expose a universal CPU core sensor to this scan.", "Windows nie udostępnia uniwersalnego czujnika rdzeni CPU dla tego skanu.") +
                (Available(d.Get("acpi.temp")) ? L(" Separate ACPI zone reading: ", " Osobny odczyt strefy ACPI: ") + d.Get("acpi.temp") + " C." : ""),
                L("Use a supported sensor utility; do not interpret ACPI as CPU core temperature.", "Użyj obsługiwanego narzędzia czujników; nie interpretuj ACPI jako temperatury rdzeni CPU."), "ACPI thermal zone (not CPU core temperature)"));
            if (Available(d.Get("gpu.temp"))) list.Add(F("gpu.temp", FindingState.Information, L("NVIDIA GPU temperature", "Temperatura GPU NVIDIA"), d.Get("gpu.temp") + " C", "", null));
            else list.Add(Missing(d, "gpu.temp", L("GPU temperature", "Temperatura GPU"), L("Check GPU driver/sensor support. The built-in reading only supports NVIDIA nvidia-smi.", "Sprawdź obsługę sterownika/czujnika GPU. Wbudowany odczyt obsługuje tylko NVIDIA nvidia-smi."), Gpu));
            string context = d.Get("cpu.load");
            if (Available(context) || Available(d.Get("ram.total"))) list.Add(F("hardware.context", FindingState.Information, L("Hardware context", "Informacje o sprzęcie"),
                L("CPU snapshot: ", "Chwilowe obciążenie CPU: ") + (Available(context) ? context + "%" : "n/a") + L("; RAM detected: ", "; Wykryty RAM: ") + d.Get("ram.total") + " GB (" + d.Get("ram.modules") + " " + L("modules", "moduły") + ")", "", null));

            double errors = d.Num("check.memory.badpages");
            if (Number(errors) && errors > 0) list.Add(F("memory.test", FindingState.Critical, L("Memory diagnostic reported bad pages", "Diagnostyka pamięci zgłasza błędne strony"), L("Bad pages in the most recent recorded test: ", "Błędne strony w ostatnim zapisanym teście: ") + errors, L("Save work; confirm using a supervised bootable memory test, then isolate modules/slots.", "Zapisz pracę; potwierdź nadzorowanym testem rozruchowym pamięci, następnie izoluj moduły/gniazda."), "Bootable memory test"));
            else if (d.Get("check.memory.result") == "pass") list.Add(F("memory.test", FindingState.Passed, L("Previous memory diagnostic", "Poprzednia diagnostyka pamięci"), L("Most recent recorded test explicitly reported Pass: ", "Ostatni zapisany test wyraźnie zgłasza Pass: ") + d.Get("check.memory.time") + L(". Not a current stress test.", ". To nie bieżący test obciążenia."), "", null));
            else if (d.Get("check.memory.result") == "fail") list.Add(F("memory.test", FindingState.Warning, L("Previous memory diagnostic failed", "Poprzednia diagnostyka pamięci nie powiodła się"), d.Get("check.memory.time"), L("Inspect the recorded result; then schedule a supervised bootable memory test.", "Sprawdź zapisany wynik; następnie zaplanuj nadzorowany test rozruchowy."), "Bootable memory test"));
            else list.Add(F("memory.test", FindingState.NotTested, L("RAM stability", "Stabilność RAM"), L("No explicit passing/failing memory test result confirmed by this scan.", "Skan nie potwierdził jawnego wyniku testu pamięci.") + (Number(d.Num("check.memoryrecords")) ? " (" + d.Num("check.memoryrecords") + L(" records)", " wpisów)") : "\n" + Why(d, "check.memoryrecords")), L("If the symptom suggests RAM, save work and schedule a supervised memory test; this may restart Windows.", "Jeśli objaw sugeruje RAM, zapisz pracę i zaplanuj nadzorowany test pamięci; może restartować Windows."), "Windows Memory Diagnostic"));
            list.Add(F("hardware.load", FindingState.NotTested, L("CPU / GPU load stability", "Stabilność CPU / GPU pod obciążeniem"), L("No CPU or GPU stress test was performed during this quick scan.", "Podczas tego szybkiego skanu nie wykonano testu obciążenia CPU ani GPU."), L("If instability occurs under load, first verify cooling and choose a supervised workload appropriate to the symptoms.", "Jeśli problemy występują pod obciążeniem, najpierw sprawdź chłodzenie i wybierz nadzorowane obciążenie odpowiednie do objawów."), null));
            list.Add(F("integrity", FindingState.NotTested, L("Windows system-file/component integrity", "Integralność plików/składników Windows"), L("No integrity scan was executed automatically.", "Nie uruchomiono automatycznie skanowania integralności."), L("For servicing or corruption symptoms, start with DISM check component store. It may create Windows log entries; no repair is initiated.", "Przy objawach serwisowania lub uszkodzeń rozpocznij od kontroli magazynu składników DISM. Może zapisać wpisy dziennika Windows; nie inicjuje naprawy."), "DISM — check component store"));

            list.Add(F("integrity.files", FindingState.NotTested, L("Protected Windows system files", "Chronione pliki systemowe Windows"),
                L("No system-file verification was run automatically.", "Nie wykonano automatycznej weryfikacji plików systemowych."),
                L("Run SFC verify system files (no repair) if corruption is suspected. It can take time and Windows may update its CBS log.", "Przy podejrzeniu uszkodzenia uruchom SFC — sprawdź pliki systemowe (bez naprawy). Może potrwać i uzupełnić dziennik CBS."),
                "SFC — verify system files (no repair)"));

            string rb = d.Get("reboot");
            if (rb == "0") list.Add(F("reboot", FindingState.Passed, L("Pending restart", "Oczekujący restart"), L("No restart indicated by queried registry keys.", "Odczytane klucze rejestru nie wskazują restartu."), "", null));
            else if (rb == "1") list.Add(F("reboot", FindingState.Warning, L("Restart pending", "Oczekuje restart"), d.Get("reboot.why"), NextFor(Reboot), Reboot));
            else list.Add(Missing(d, "reboot", L("Pending restart", "Oczekujący restart"), NextFor(Reboot), Reboot));

            string net = d.Get("net.status"), internet = d.Get("net.internet");
            if (Is(net, "Disconnected")) list.Add(F("network", FindingState.Warning, L("No active network link", "Brak aktywnego połączenia sieciowego"), L("Windows reports disconnected; this may be intentional.", "Windows zgłasza rozłączenie; może być celowe."), NextFor(Network), Network));
            else if (!Available(net)) list.Add(Missing(d, "network", L("Network configuration", "Konfiguracja sieci"), NextFor(Network), Network));
            else
            {
                string ipv4 = d.Get("net.ipv4"), ipv6 = d.Get("net.ipv6"), gateway = d.Get("net.gateway"), dns = d.Get("net.dns");
                bool apipa = ipv4.Length > 0 && ipv4.Split(',').All(x => x.Trim().StartsWith("169.254.", StringComparison.Ordinal));
                bool connected = Is(internet, "Internet"), noRoute = !Available(gateway), noDns = !Available(dns);
                string ne = L("Link: ", "Połączenie: ") + net + "; IPv4: " + ipv4 + "; IPv6: " + ipv6 + "; " + L("gateway: ", "brama: ") + gateway + "; DNS: " + dns + ".";
                if (!connected && (apipa || noRoute || noDns || Available(internet)))
                    list.Add(F("network", FindingState.Warning, apipa && !Available(ipv6) ? L("IPv4 link-local address — check DHCP", "Lokalny adres IPv4 — sprawdź DHCP") : L("Network configuration needs review", "Konfiguracja sieci wymaga sprawdzenia"), ne + " " + L("An offline/local-only network may be intentional.", "Sieć offline/lokalna może być celowa."), NextFor(Network), Network));
                else list.Add(F("network", connected ? FindingState.Passed : FindingState.Information, L("Network configuration", "Konfiguracja sieci"), ne + " " + L("Windows connectivity status: ", "Stan łączności Windows: ") + internet, "", null));
            }
            list.Add(F("network.probe", FindingState.NotTested, L("Gateway / internet / DNS reachability", "Łączność z bramą / internetem / DNS"), L("No network traffic was generated by the scan.", "Skan nie generował ruchu sieciowego."), L("Run the manual gateway and internet test; then perform DNS lookup if a name fails.", "Uruchom ręczny test bramy i internetu; następnie zapytanie DNS, jeśli nazwa nie działa."), "Latency and packet loss test (gateway and internet)"));
            Setting(list, d, "check.defender", L("Microsoft Defender antivirus", "Antywirus Microsoft Defender"), "Microsoft Defender status");
            Setting(list, d, "check.realtime", L("Defender real-time protection", "Ochrona Defender w czasie rzeczywistym"), "Microsoft Defender status");
            double off = d.Num("check.firewall.off"), profiles = d.Num("check.firewall.total");
            if (Number(off) && profiles > 0 && off <= profiles)
                list.Add(F("check.firewall", off > 0 ? FindingState.Warning : FindingState.Passed, L("Windows Firewall profiles", "Profile Zapory Windows"), L("Disabled profiles: ", "Wyłączone profile: ") + off + " / " + profiles, off > 0 ? L("Review active policy and actual network profile; do not reset firewall automatically.", "Sprawdź aktywne zasady i profil sieci; nie resetuj zapory automatycznie.") : "", off > 0 ? "Firewall status" : null));
            else list.Add(Missing(d, "check.firewall", L("Windows Firewall profiles", "Profile Zapory Windows"), L("Review active policy.", "Sprawdź aktywne zasady."), "Firewall status"));
            Setting(list, d, "check.secureboot", "Secure Boot", "Boot mode (UEFI or Legacy) and Secure Boot");
            if (Available(d.Get("check.hotfix"))) list.Add(F("check.hotfix", FindingState.Information, L("Latest locally reported hotfix date", "Data ostatniej lokalnie zgłoszonej poprawki"), d.Get("check.hotfix") + L(". Missing updates were not checked.", ". Nie sprawdzano brakujących aktualizacji."), L("Check the update history manually if relevant.", "Sprawdź historię aktualizacji ręcznie, jeśli dotyczy."), "Installed updates (last 30)"));
            return list;
        }

        public static int SelfTest()
        {
            try
            {
                var d = DashData.Parse("check.shutdowns\t1\ncheck.whea\t0\ncheck.devices\t0\ncheck.diskerrors\t0\ncheck.display\t0\ncheck.bugcheck\t0\ncheck.systemerrors\t209\nevent.system.1\tService Control Manager|7000|100|2026-12-26 17:00|2026-12-10 09:00||\ncheck.appcrash\t1\nevent.app.1\tApplication Error|1000|1|2026-12-26 17:00|2026-12-26 17:00|app.exe|\ndisk\tExample SSD|512|SSD NVMe|Healthy||\nreason.disk:1.telemetry\taccess|PermissionDenied\nvol\tC:||475.7|311.5\nreason.check.smart\tunsupported|InvalidClass\nreason.gpu.temp\tnotapplicable\ncheck.memoryrecords\t0\nwarn\tred|Unexpected shutdown|Crashes and unexpected shutdowns (IDs 41, 1001, 6008)\n");
                var f = Evaluate(d, true);
                if (f.Any(x => x.State == FindingState.Critical) ||
                    !f.Any(x => x.Id == "check.smart" && x.State == FindingState.Unsupported) ||
                    !f.Any(x => x.Id == "disk:1:status" && x.State == FindingState.Passed && x.Next == "") ||
                    !f.Any(x => x.Id == "disk:1:sensors" && x.State == FindingState.Unavailable && x.Evidence.Contains("PermissionDenied")) ||
                    !f.Any(x => x.Id == "memory.test" && x.State == FindingState.NotTested) ||
                    !f.Any(x => x.Id == "event.system.1" && x.State == FindingState.Warning && x.Command == "Services console") ||
                    !f.Any(x => x.Id == "event.app.1" && x.State == FindingState.Warning) ||
                    f.Any(x => x.Id.StartsWith("correlation.", StringComparison.Ordinal))) return 1;
                d.Values["check.smart"] = "1"; d.Values["check.diskerrors"] = "2"; d.Values["check.whea"] = "1"; d.Values["near.whea"] = "1"; d.Values["check.memory.badpages"] = "2";
                f = Evaluate(d, true);
                if (!f.Any(x => x.Id == "check.smart" && x.State == FindingState.Critical) || !f.Any(x => x.Id == "correlation.whea") || !f.Any(x => x.Id == "memory.test" && x.State == FindingState.Critical)) return 2;
                if (Evaluate(null, true).Any(x => x.State == FindingState.Passed)) return 3;
                var edge = DashData.Parse("check.devices\t0\ncheck.devices.disabled\t2\ncheck.devices.disconnected\t3\nvol\tC:||100|3\ndisk\tExample SSD|512|SSD NVMe|Healthy|999|101\nnet.status\tUp\nnet.ipv4\t169.254.10.3\nnet.internet\tLocalNetwork\ncheck.defender\t\nreason.check.defender\taccess|PermissionDenied\n");
                var ef = Evaluate(edge, true);
                if (!ef.Any(x => x.Id == "check.devices.context" && x.State == FindingState.Information)
                    || !ef.Any(x => x.Id == "volume:C:" && x.State == FindingState.Critical)
                    || !ef.Any(x => x.Id == "disk:1:sensors" && x.State == FindingState.Unavailable && !x.Evidence.Contains("999") && !x.Evidence.Contains("101"))
                    || !ef.Any(x => x.Id == "network" && x.State == FindingState.Warning)
                    || !ef.Any(x => x.Id == "check.defender" && x.State == FindingState.Unavailable)) return 7;

                var titles = new HashSet<string>(Catalog.Load().SelectMany(c => c.Entries).Select(e => e.Title));
                if (f.Any(x => x.Command != null && !titles.Contains(x.Command))) return 4;
                // Both bilingual workstation scripts must fit the actual Windows launcher without running them.
                foreach (var e in Catalog.Load().SelectMany(c => c.Entries).Where(x => x.Title.Contains("2. User settings") || x.Title == "Dashboard data"))
                    foreach (bool pl in new[] { false, true }) { Loc.Pl = pl; if (CommandRunner.ScriptArguments(CommandRunner.Wrap((e.Title == "Dashboard data" ? "$global:ToolsDiagnosticScan = $true;\r\n" : "") + e.Code)).Length > 31020) return 5; }
                // The inherited long-command self-test is non-destructive; exercise real PowerShell quoting in both languages.
                var probe = new Entry { Title = "QA long command", Shell = "PowerShell", Risk = "safe",
                    Code = "#" + new string('x', 14500) + "\r\nWrite-Output 'OK - Zażółć gęślą jaźń'" };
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
        readonly Button run, cancel, open, export, useBefore, useAfter;
        DateTime? scanStamp;
        readonly ProgressBar progress;
        readonly ComboBox filter;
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
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(12), BackColor = Skin.Bg };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            summary = Skin.Label(L("Read-only scan • evidence, not a component diagnosis", "Skan tylko do odczytu • dowody, nie diagnoza części"), 12, true);
            status = Skin.Label(CommandRunner.IsAdmin() ? L("Administrator privileges", "Uprawnienia administratora") : L("Standard user — some checks may be unavailable", "Zwykły użytkownik — część kontroli może być niedostępna"), 9);
            filter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, BackColor = Skin.Panel, ForeColor = Skin.Text, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat };
            filter.Items.AddRange(new object[] { L("Needs attention (actionable findings)", "Wymaga uwagi (wyniki do sprawdzenia)"), L("Checks passed", "Zaliczone kontrole"), L("Not verified / unsupported", "Niezweryfikowane / nieobsługiwane"), L("Context and evidence", "Kontekst i dowody"), L("All findings", "Wszystkie wyniki") });
            filter.SelectedIndex = 0;
            filter.Enabled = false;
            filter.SelectedIndexChanged += (s,e) => Populate();
            list = Skin.Grid(L("Finding", "Wynik"), L("State", "Stan")); list.ShowItemToolTips = true; list.Columns[0].Width = 480; list.Columns[1].Width = 210;
            list.Resize += (s, e) => { int w = Math.Max(100, list.ClientSize.Width - 20); list.Columns[0].Width = (int)(w * .68); list.Columns[1].Width = w - list.Columns[0].Width; };
            list.SelectedIndexChanged += (s, e) => ShowSelected();
            details = Skin.TextBox(true); details.WordWrap = true; details.ScrollBars = ScrollBars.Vertical;
            progress = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, Visible = false, MarqueeAnimationSpeed = 35 };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Skin.Bg, WrapContents = false, AutoScroll = true };
            run = Skin.Button(L("Run diagnostics", "Uruchom diagnostykę"), true);
            cancel = Skin.Button(L("Cancel scan", "Anuluj skan")); cancel.Enabled = false;
            open = Skin.Button(L("Open follow-up tool", "Otwórz kolejne narzędzie")); open.Enabled = false;
            export = Skin.Button(L("Export report", "Eksportuj raport")); export.Enabled = false;
            useBefore = Skin.Button(L("Use as before", "Zapisz jako przed")); useBefore.Enabled = false;
            useAfter = Skin.Button(L("Use as after", "Zapisz jako po")); useAfter.Enabled = false;
            run.Click += (s, e) => Scan(); cancel.Click += (s, e) => { if (cancellation != null) cancellation.Cancel(); };
            open.Click += (s, e) => { if (list.SelectedItems.Count == 1) { SelectedCommand = ((DiagnosticFinding)list.SelectedItems[0].Tag).Command; if (SelectedCommand != null) Close(); } };
            export.Click += (s, e) => Export();
            useBefore.Click += (s,e) => CaptureSessionScan(true);
            useAfter.Click += (s,e) => CaptureSessionScan(false);
            buttons.Controls.AddRange(new Control[] { run, cancel, open, export, useBefore, useAfter });
            layout.Controls.Add(summary,0,0); layout.Controls.Add(status,0,1); layout.Controls.Add(filter,0,2); layout.Controls.Add(list,0,3); layout.Controls.Add(details,0,4); layout.Controls.Add(progress,0,5); layout.Controls.Add(buttons,0,6);
            Controls.Add(layout);
            if (cached != null && cached.Get("check.extended") == "1") SetResults(cached);
            Shown += (s,e) => Scan();
            FormClosing += (s,e) => { if (cancellation != null) { cancellation.Cancel(); e.Cancel = true; } };
        }
        async void Scan()
        {
            if (entry == null || cancellation != null) return;
            cancellation = new CancellationTokenSource(); var token = cancellation.Token;
            scanStamp = null;
            run.Enabled = open.Enabled = export.Enabled = filter.Enabled = useBefore.Enabled = useAfter.Enabled = false; cancel.Enabled = true; progress.Visible = true;
            status.Text = L("Collecting read-only evidence (no repairs or network probes)…", "Zbieranie danych tylko do odczytu (bez napraw i sond sieciowych)…");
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
            scanStamp = DateTime.Now;
            SetResults(d); if (completed != null) completed(output);
            status.Text = CommandRunner.IsAdmin() ? L("Scan complete (administrator). Choose a result to inspect evidence and the next step.", "Skan zakończony (administrator). Wybierz wynik, aby sprawdzić dowody i kolejne działanie.") : L("Scan complete (standard user). Some provider checks require administrator rights.", "Skan zakończony (zwykły użytkownik). Część zapytań wymaga uprawnień administratora.");
        }
        static int Rank(DiagnosticFinding f)
        {
            return f.State == FindingState.Critical ? 0 : f.State == FindingState.Warning ? 1 :
                f.State == FindingState.Passed ? 2 : DiagnosticEngine.Unverified(f) ? 3 : 4;
        }
        void SetResults(DashData d)
        {
            findings = DiagnosticEngine.Evaluate(d, d.Get("check.extended") == "1");
            summary.Text = string.Format(L("Urgent {0}   Investigate {1}   Passed {2}   Not verified {3}   Context {4}", "Pilne {0}   Sprawdź {1}   Zaliczone {2}   Niezweryfikowane {3}   Kontekst {4}"),
                findings.Count(x => x.State == FindingState.Critical), findings.Count(x => x.State == FindingState.Warning),
                findings.Count(x => x.State == FindingState.Passed), findings.Count(DiagnosticEngine.Unverified), findings.Count(x => x.State == FindingState.Information));
            filter.Enabled = true;
            filter.SelectedIndex = 0;
            Populate();
            export.Enabled = findings.Count > 0;
            useBefore.Enabled = useAfter.Enabled = findings.Count > 0 && scanStamp.HasValue;
        }
        void Populate()
        {
            if (list == null || findings == null) return;
            IEnumerable<DiagnosticFinding> shown = findings;
            switch (filter.SelectedIndex)
            {
                case 0: shown = findings.Where(DiagnosticEngine.Actionable); break;
                case 1: shown = findings.Where(x => x.State == FindingState.Passed); break;
                case 2: shown = findings.Where(DiagnosticEngine.Unverified); break;
                case 3: shown = findings.Where(x => x.State == FindingState.Information); break;
            }
            list.BeginUpdate(); list.Items.Clear();
            foreach (var f in shown.OrderBy(Rank))
            {
                var item = new ListViewItem(f.Title) { Tag = f, UseItemStyleForSubItems = false, ForeColor = Skin.Text, BackColor = Skin.Panel };
                var state = item.SubItems.Add(DiagnosticEngine.StateName(f.State));
                state.ForeColor = f.State == FindingState.Critical ? Skin.Red : (f.State == FindingState.Warning ? Skin.Amber : (f.State == FindingState.Passed ? Skin.Ok : Skin.Muted));
                state.BackColor = Skin.Panel;
                item.ToolTipText = f.Evidence; list.Items.Add(item);
            }
            list.EndUpdate();
            if (list.Items.Count > 0) list.Items[0].Selected = true;
            else ShowSelected();
        }
        string Describe(DiagnosticFinding f)
        {
            return f.Title + "\r\n" + DiagnosticEngine.StateName(f.State) +
                (string.IsNullOrWhiteSpace(f.Next) ? "" : "\r\n\r\n" + L("Recommended follow-up: ", "Zalecane kolejne działanie: ") + f.Next) +
                "\r\n\r\n" + L("Evidence: ", "Dowody: ") + f.Evidence;
        }
        void ShowSelected()
        {
            var f = list.SelectedItems.Count == 1 ? list.SelectedItems[0].Tag as DiagnosticFinding : null;
            details.Text = f != null ? Describe(f) : cancellation == null && filter.SelectedIndex == 0 && findings.Count > 0 && !findings.Any(DiagnosticEngine.Actionable)
                ? L("No actionable issues were found in completed checks. This is not a hardware health guarantee. Review Not verified / unsupported for remaining checks.", "Nie znaleziono problemów wymagających działania w wykonanych kontrolach. Nie gwarantuje to sprawności sprzętu. Sprawdź Niezweryfikowane / nieobsługiwane.")
                : "";
            open.Enabled = cancellation == null && f != null && f.Command != null;
        }
        // Explicit snapshot for the in-memory service ticket. No customer files are written.
        void CaptureSessionScan(bool before)
        {
            if (findings.Count == 0 || cancellation != null || !scanStamp.HasValue) return;
            var lines = new List<string> {
                L("Diagnostic scan ", "Skan diagnostyczny ") + scanStamp.Value.ToString("yyyy-MM-dd HH:mm"),
                summary.Text,
                L("Actionable findings:", "Wyniki wymagające uwagi:")
            };
            var actionable = findings.Where(DiagnosticEngine.Actionable).OrderBy(Rank).ToList();
            if (actionable.Count == 0) lines.Add(L("None found in completed checks (not a health guarantee).", "Brak w wykonanych kontrolach (nie gwarantuje sprawności)."));
            else foreach (var f in actionable) lines.Add(" - " + f.Title + " [" + DiagnosticEngine.StateName(f.State) + "]");
            var unverified = findings.Where(DiagnosticEngine.Unverified).ToList();
            if (unverified.Count > 0)
            {
                lines.Add(L("Not verified / unsupported:", "Niezweryfikowane / nieobsługiwane:"));
                foreach (var f in unverified.Take(12)) lines.Add(" - " + f.Title + " [" + DiagnosticEngine.StateName(f.State) + "]");
                if (unverified.Count > 12) lines.Add(L("Additional unverified checks: ", "Pozostałe niezweryfikowane kontrole: ") + (unverified.Count - 12));
            }
            string summaryText = string.Join("\r\n", lines);
            if (before)
            {
                Audit.Before = (string.IsNullOrWhiteSpace(Audit.Before) ? "" : Audit.Before.TrimEnd() + "\r\n\r\n") + summaryText;
                useBefore.Enabled = false;
            }
            else
            {
                Audit.After = (string.IsNullOrWhiteSpace(Audit.After) ? "" : Audit.After.TrimEnd() + "\r\n\r\n") + summaryText;
                useAfter.Enabled = false;
            }
            status.Text = before ? L("Added to service session: Before (memory only).", "Dodano do sesji serwisowej: Przed (tylko pamięć).") :
                L("Added to service session: After (memory only).", "Dodano do sesji serwisowej: Po (tylko pamięć).");
        }

        void Export()
        {
            if (findings.Count == 0 || cancellation != null) return;
            if (MessageBox.Show(this, L("The report can contain device names, network addresses and event metadata. Save it only to an authorized destination.", "Raport może zawierać nazwy urządzeń, adresy sieciowe i metadane zdarzeń. Zapisz go wyłącznie w uprawnionym miejscu."), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
            using (var dialog = new SaveFileDialog { Filter = L("Text report (*.txt)|*.txt", "Raport tekstowy (*.txt)|*.txt"), FileName = "Tools-Diagnostics.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dialog.FileName, Text + "\r\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\r\n" + summary.Text + "\r\n\r\n" + string.Join("\r\n\r\n----------------\r\n\r\n", findings.OrderBy(Rank).Select(Describe)), new UTF8Encoding(true)); }
                catch (Exception ex) { Skin.Error(this, ex); }
            }
        }
    }
}
