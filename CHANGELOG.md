# Changelog

All notable changes to **Tools** (formerly PC Repair Toolkit). Newest first. The same history is built into the app (Knowledge Base > Changelog).

## 7.4.6

- Added a true light theme alongside five existing dark accents, with readable status and risk colors, session-only switching, and preserved console text and colors.
- Native Windows title bars now follow the palette where DWM supports caption colors; older Windows keeps the system frame when attributes are unsupported. Standard caption controls and Snap behavior are retained.

**PL:** Dodano pełny jasny motyw obok pięciu ciemnych palet, czytelne oznaczenia ryzyka, zmianę w pamięci sesji i zachowanie tekstu oraz kolorów konsoli. Natywne paski tytułowe są dopasowane do palety tam, gdzie DWM obsługuje kolory; starszy Windows zachowuje ramkę systemową. Standardowe przyciski i obsługa okna pozostają bez zmian.

## 7.4.5

- Refined the selected-tool card with distinct typography, risk and requirements, and a themed header and gutter instead of the native header corner.

- Compact Dashboard quick access, unchanged symptom button sizes; ranked bilingual search, selected-tool details and optional purpose filter (all tools by default); evidence-based console summaries for spooler, device codes and pending reboot with explicit follow-up selection. Removed service session and its diagnostic capture buttons; console copy/export remain. No automatic repairs or persistence.

**PL:** Dopracowano kartę wybranego narzędzia: wyraźna hierarchia tekstu, ryzyko i wymagania oraz separator i nagłówek w kolorach motywu zamiast natywnego narożnika. Kompaktowe skróty Pulpitu, rozmiary kafelków bez zmian; dwujęzyczne wyszukiwanie według trafności, opis wybranego narzędzia i opcjonalny filtr celu (domyślnie wszystkie). Wnioski konsoli oparte na dowodach dla bufora wydruku, kodów urządzeń i oczekującego restartu, z jawnym wyborem kolejnego narzędzia. Usunięto zlecenie serwisowe i zapis przed/po; kopiowanie i eksport konsoli pozostają. Bez automatycznych napraw i zapisu ustawień.

## 7.4.4

- Dashboard: show readings as they arrive, bound collection to 45 seconds, preserve partial results and label incomplete checks; PC overview and hardware inventory are accessible before collection finishes.
- Workstation Setup: separate Windows 10, Windows 11 and preview/restore inside a collapsed group; fixed settings and all scripts unchanged.
- Catalog: remove Performance options and user-facing long-command self-test (transport regression QA retained); move overview/inventory and activation into System Information, separate Windows Update and reorder cleanup tools by measurement before cleanup. Distinct repair scopes retained.

**PL:** Pulpit pokazuje odczyty na bieżąco, limit 45 s, wynik częściowy pozostaje. Przegląd komputera i wykaz sprzętu są dostępne przed zakończeniem odczytów. Oddzielne Windows 10/11 i podgląd/przywracanie; firmowy standard bez zmian. Usunięto Opcje wydajności oraz autotest z katalogu, test QA pozostaje. Aktywacja w Informacjach o systemie, osobna kategoria Windows Update, pomiary przed czyszczeniem.

## 7.4.3

- The catalog shows all tools by default. Removed the Essentials switch and risk filter. Search, risk labels and confirmation prompts remain available.

**PL:** Katalog od razu pokazuje wszystkie narzędzia. Usunięto przełącznik widoku podstawowego i filtr ryzyka. Zachowano wyszukiwanie, oznaczenia ryzyka i potwierdzenia.

## 7.4.2

- **Dashboard:** six distinct theme-colored icons drawn inside the EXE. Graphics driver restart and VRAM are available in Essentials.
- **Reliability:** fix linked hidden system report and popup lifetime; remove session-only Favorites; warn before a new elevated process loses in-memory session data, cancel Dashboard collector on window closure/rebuild.
- **QA:** actual menu and language/theme rebuild regression tests, icon rendering/fit, reference-link route and cancellation; note physical Windows 10 and NVMe coverage separately.

**PL:** Sześć ikon skrótów Pulpitu, także restart grafiki i VRAM w katalogu podstawowym. Naprawa linków do raportu i cyklu życia menu; usunięcie nietrwałych Ulubionych, ostrzeżenie o utracie sesji przy restarcie jako administrator i anulowanie odczytów po zamknięciu. Rozszerzone testy interfejsu i przebudowy języka/motywu.

## 7.4.1

- **Favorites menu crash:** avoid disposing ContextMenuStrip inside its Closed event; reuse the menu and release it after the main window message loop ends. Added repeated open/select/close and owner-close regression tests.

**PL:** Naprawa awarii zamykania Ulubionych: obiekt menu nie jest zwalniany w trakcie zdarzenia Closed; jest używany ponownie i zwalniany po zakończeniu głównej pętli okna. Testy wielokrotnego otwierania, wyboru i zamykania.

## 7.4

- **Guided troubleshooting:** six Dashboard symptom shortcuts, branching tests with explicit technician interpretation and output, no unattended repairs.
- **Catalog and backup:** consolidate four overlapping entries (222 visible commands); essential/all views, risk filter and session-only favorites; selected files/folders, size and free-space preview, explicit COPY confirmation, no overwrite and reparse-point skipping. Network discovery uses actual IPv4 prefix, bounded probes only with explicit SCAN confirmation.
- **Service session:** explicit diagnostic before/after snapshots, notes and operation history in memory; copy the report only on request. No new persistent files or settings. Preserve the fixed company Workstation Setup.
- **Reliability:** fractional NVIDIA GPU temperature, redundant protected DWORD restore writes, and UTF-8 stdin for Unicode paths. Readable disabled buttons in dark themes. Extended safe backup, network mock, guided-path and actual Windows UI test coverage.

**PL:** Sześć skrótów objawów na Pulpicie, diagnostyka krok po kroku według obserwacji technika, bez automatycznych napraw. Uproszczony katalog (222 widoczne polecenia), widok podstawowy i pełny, filtr ryzyka, ulubione tylko w sesji, wybiórcza kopia danych z podglądem i potwierdzeniem COPY, bez nadpisywania. Skan sieci według rzeczywistego prefiksu i tylko po potwierdzeniu SCAN. Zlecenie serwisowe, notatki przed/po i historia w pamięci; kopiowanie raportu na żądanie. Firmowy standard konfiguracji stanowiska bez zmian. Poprawki temperatur NVIDIA, przywracania wartości rejestru i odpowiedzi konsoli UTF-8; czytelne nieaktywne przyciski i rozszerzone bezpieczne testy.

## 7.3.1

- **Workstation Setup step 2 safety:** reject unknown/wrong account or OS; stop before changing settings if the first backup cannot be validated and saved. Keep original backup intact, validate restore input and report failed writes/removals/verification rather than reporting success. Restart Explorer only for the current session.
- **Diagnostics accuracy:** distinguish disabled/non-present devices from actual errors, reject invalid disk temperature/wear values, report provider query failures distinctly.
- **QA:** safe in-memory Win10/Win11 setup/restore tests in both languages; real Windows CI collector coverage, allowlisted read-only commands, actual WinForms controls and console cancellation. Test on Windows Server 2022 and 2025 without performing repairs. Actual Windows client/hardware and UAC tests remain separate.

**PL:** Bezpieczeństwo kroku 2: odmowa przy nieznanym lub niewłaściwym użytkowniku/systemie, przerwanie przed zmianami przy błędzie kopii, zachowanie pierwszej kopii, kontrola danych przywracania oraz jawne błędy zapisu, usuwania i weryfikacji. Restart Eksploratora tylko w bieżącej sesji. Diagnostyka odróżnia wyłączone/niepodłączone urządzenia od błędów, odrzuca błędne odczyty dysków i zgłasza nieudane zapytania. Testy symulowane Win10/11 PL/EN oraz bezpieczne testy rzeczywistego interfejsu i odczytów w CI. Fizyczny sprzęt i UAC nadal wymagają osobnych testów.

## 7.3

- **Diagnostic Intelligence redesign**: starts with actionable findings; separate passed, unsupported/unverified, not-tested and context results. Groups local event records by source/ID (and safe application/service metadata), shows timestamps and nearby-restart evidence instead of inferring component faults from totals. Adds provider failure reasons and links to specific follow-up checks; a passing disk or device check no longer recommends a repair.
- **Dark-theme text**: explicit readable grid/menu text rather than inherited black fonts; measured contrast across all five themes.
- **Dashboard**: quick links for DNS flush, restarting one selected adapter, spooler restart, Device Manager and Windows Update; repairs require Run and applicable confirmation. Native sensor availability and elevation wording clarified.
- **Verification**: source/catalog order, bilingual metadata, executable compilation, synthetic diagnostic and color tests, long-command transport and read-only collector integration on the Windows CI VM. Real-system Windows 10/11 UI, physical sensors and actual repairs remain manual test gates.

**PL:** Przebudowa diagnostyki: najpierw wyniki wymagające działania; osobno kontrole zaliczone, niezweryfikowane, nieobsługiwane, nieprzeprowadzone i kontekst. Grupowanie zdarzeń według źródła i ID, bezpieczne szczegóły aplikacji/usługi, daty i zdarzenia w pobliżu restartu, przyczyny braku danych oraz konkretne następne testy. Poprawiona czytelność ciemnego interfejsu we wszystkich pięciu motywach; na Pulpicie skróty do DNS, restartu jednej karty sieciowej, bufora wydruku, Menedżera urządzeń i Windows Update. Naprawy wymagają uruchomienia i odpowiedniego potwierdzenia. Weryfikacja rzeczywistego sprzętu i interfejsu Windows 10/11 pozostaje ręczna.

## 7.2

- **Diagnostic Intelligence**: user-started, read-only scan using shared Dashboard findings; structured states, evidence and next tool, explicit unavailable telemetry, cancellation and optional text report. Additional local event, update and security checks; no automatic repairs or network probes.
- **Rendering**: list background below last command is repainted without covering headers and rows.
- **QA**: synthetic diagnostic rules, actual long-command transport probe in EN/PL and version/resource checks in Windows CI. Physical-hardware and UI verification remain manual.

**PL:** Inteligentna diagnostyka: jawnie uruchamiany skan tylko do odczytu, wspólne wyniki z Pulpitem, dowody, zalecane narzędzia, oznaczenie braków, anulowanie i opcjonalny raport. Brak automatycznych napraw i sond sieciowych. Poprawka tła listy poniżej poleceń. Rozszerzone testy reguł i transportu długich poleceń EN/PL; rzeczywisty sprzęt i interfejs wymagają testów ręcznych.

## 7.1

### Added / completed

- Dashboard in the navigation tree above START; only Tool catalog and Operations console tabs remain. Existing Ctrl+1/2/3 actions are retained.
- Read-only hardware health readings, explicit unavailable values, elevation link where appropriate, and actionable Needs attention. ACPI thermal zones are not CPU core temperatures; NVIDIA GPU temperature and storage reliability data depend on available interfaces.
- Network adapter, link, IPv4/IPv6, gateway, DNS and Windows-reported connectivity; manual latency/packet loss check. No automatic ping on refresh.
- Driver details and search links first in CPU, Motherboard & BIOS and GPU; Event Viewer first in Event Logs; Device Manager and Devices with errors first in Drivers & Devices. No driver downloads.
- Compact single-line command list with hover descriptions, risk pills, category icons and buffered navigation drawing, preserving themes and existing tools.

### Verification status

- Source revision prepared for Windows 10/11 .NET Framework. See tasks/todo.md and the verification report. Compiler and actual Windows testing are required before release; preview images are illustrative, not live screenshots.

## 7.0

### Added

- **Dashboard**, the new first tab: Windows (version, build, installation date, uptime), processor with live load, memory with usage bar, storage with free-space bars and disk health, pending restart with reasons, and hardware warnings (failing disk health, low free space, devices with errors, battery wear, unexpected shutdowns and WHEA errors in the last 30 days, long uptime). Each warning opens the command that helps; a shortcuts card opens the most useful commands. It only reads data, collected in the background through the hidden "Dashboard data" command, and is reused when the language or color is changed.
- The version number next to the Color menu.
- Workstation Setup step 6 in both sets: Google Chrome and Microsoft Edge show the bookmarks bar always, show the home button and use www.google.com as the homepage, written as "recommended" browser policies (defaults a user can still change) and saved to `machine.json` so *Restore machine settings* undoes them. Programs and Features is now step 7.

### Changed

- New look: one neutral dark base for all themes with only the accent color changing; two-line command rows (name and description) with accent bar, hover and risk dots; pills for risk, shell and administrator rights; a filled main button and quieter secondary ones; calmer tree with muted counts and 28 px rows; grouped top bar with separators; tab hover; dark scrollbars on Windows 10 and later.
- Tabs are Ctrl+1 Dashboard, Ctrl+2 Tool catalog, Ctrl+3 Operations console. The Dashboard stays in front at startup; picking a category switches to the catalog.
- Disk & Storage: "Back up Desktop and Documents" is now "Back up Users, Program Files and Program Files (x86)" (robocopy into a dated folder on the chosen drive or path; administrator rights; profile registry hives skipped; refuses a destination inside the copied folders).

### Checked

- The source now compiles with a real C# compiler (Mono mcs, C# 5 language level, the same references as `build.bat`) with no errors or warnings, and the interface was rendered and inspected in English and Polish with several themes. All 186 PowerShell scripts parse with the real PowerShell parser; the browser step and the dashboard script were run against simulated registry and hardware data.

## 6.3

### Changed

- Workstation Setup is now two separate sets, first for Windows 11 and then for Windows 10, each with the same six steps. A set run on the wrong Windows version stops with a message and changes nothing. Preview setup says which set fits the PC.
- Windows Update (step 3) no longer clicks inside the Settings window. It turns on the options and asks Windows to scan, download and install in the background through every trigger that exists on the PC (DetectNow, the Update Orchestrator scan task, UsoClient, wuauclt) and lists which were sent; step 4 opens Windows Update so you can check for more updates yourself.
- `build.bat` names the exe with the version number read from `Program.cs`, for example `PCRepairToolkit_6.3.exe`.

### Added

- Windows 10 set: News and interests policy and user setting off, Cortana and People buttons hidden; all backups cover the settings of both sets, so Restore works for either.

### Fixed

- Clear Windows Update download cache, Windows Update reset and Clear the print queue used `net stop` / `net start`, which failed with "could not be stopped" and exit code 2 while Windows Update was busy. The services are now stopped with a wait of up to 30 seconds; if they do not stop, nothing is deleted and the output says so; `Start-Service` replaces `net start`, so the exit code is no longer 2.
- Step 4 (install optional updates) got stuck and clicked the top-left corner of the Settings window. The UI automation for Windows Update was removed.
- The closing line of the Windows Update trigger no longer claims that Windows is working when no trigger could be sent.

### Checked

- Every PowerShell script (183) was parsed with the real PowerShell parser: no syntax errors and no misspelled commands.
- Behaviour tests with simulated services, registry and Windows versions: the service commands in the stopped and in the stuck case, version gating of all setup commands, the Windows 11 and Windows 10 user sets end to end, and the Windows Update trigger with and without available triggers.

## 6.2

### Fixed

- Workstation Setup steps 1 and 2 (and Preview) did nothing in 6.1: they finished in under half a second with exit code 0 and no output. The compress-and-unpack loader introduced in 6.1 for long commands was the only new element for those commands and was probably blocked by security software (not confirmed). It is removed. Long commands are now sent as plain quoted text (`-Command`) with no encoding or compression; the quoting was verified by a round-trip test against the Windows argument rules for every long command and for ten difficult strings. The longest command line is about 20,300 of 32,767 characters.
- The highlighted item in the Quick menu (and in the Color, Recent and console menus) hid its text. All menus now use the colors of the current theme.
- Step 1: the System Protection size falls back to creating the storage association when resizing fails, and Network discovery also starts the SSDP Discovery service.

### Added

- Start > "Self-test: long command (changes nothing)" checks safely that long commands run on the PC.
- A long command that ends at once without any output now explains that security software probably blocked it and where to look.

## 6.1

### Fixed

- Workstation Setup steps 1 and 2 failed with "the file name or extension is too long". Windows limits a command line to 32,767 characters and the bilingual scripts exceeded it. A script whose encoded size is over about 24,000 characters is now gzip-compressed and started through a tiny loader that unpacks it in memory - nothing is written to disk. The longest command line is now about 20,000 characters, and a script that could still not fit shows a clear message instead of the Windows error.
- Copy command: bilingual commands are copied together with the small `Tr` helper, so they also run when pasted into a plain PowerShell window.
- A white block at the right end of the list header is gone, and the category tree rows are more compact so all groups fit without scrolling at the default window size.

### Changed

- Start here > Hardware inventory is now a short list: motherboard (and the computer model on branded PCs), processor, memory, graphics and storage; virtual graphics adapters are left out.
- Search also matches symptoms (slow, no internet, blue screen, will not boot, printer, battery, virus, USB...) through English and Polish keywords on the commands that help with each symptom.

### Added

- Undo hints for all 45 Caution and High commands, shown in the confirmation dialog, in the list (tooltip and detail line) and at the top of the console.
- Finished alert: the taskbar button flashes when a command ends while the window is in the background; the Operations console tab shows a dot while a command runs.
- A shield mark before commands that need administrator rights; F1 opens Using Tools; Ctrl+plus, Ctrl+minus and Ctrl+0 zoom the console and the guides.
- New commands: Hardware errors (WHEA), Boot time history, Reliability index, Outdated programs (winget, list only), Local administrators, Failed sign-ins, Microsoft Teams: clear cache, USB devices and their status.
- Knowledge Base: playbooks Slow startup, Freezes and hardware errors, USB device not recognized, Outlook or Teams problems; a new Intake and hand-over checklist page.
- README: screenshot.

## 6.0

### New

- Start here: "Hardware inventory (what this PC has)" lists every component in one place: computer, motherboard and BIOS, CPU, each RAM module and slot, graphics (with video memory and driver), disks and volumes, network adapters, displays, audio, battery, Bluetooth and camera.
- Workstation Setup: new step "Fast Startup off" in the machine settings (restored by Restore machine settings); step 6 now opens Programs and Features from the Control Panel (appwiz.cpl) instead of the Settings page.
- Recommended Tools and Tool licences: BlueScreenView (NirSoft) added, with a note about antivirus false positives on NirSoft tools; the blue-screen playbook points to it.
- Command line: `--lang pl` prints the Polish messages of the bilingual commands.

### Changed

- Workstation Setup moved to the end of the Maintenance group; the Start group now holds only "Start here".
- The output of Preview setup, steps 1-6, both Restore commands, PC overview and Hardware inventory follows the app language: the app passes its language to every command (including the elevated helper) as `$ToolsLang`, and commands print bilingual messages with `Tr 'English' 'Polski'`. Other commands print raw system data, which stays English.
- The Knowledge Base group starts collapsed; click any group header to expand or collapse it, and the arrow keys now skip over headers.

### Removed

- The "Official support and driver sites" Knowledge Base page (a web search finds them faster).

### Fixed

- The status-bar texts at the bottom right were cut off in Polish: the labels are now sized to their real text.
- The arrow keys could not move past a group header in the category tree.

### Open source

- Personal names and the name of a private script were removed from the files and the changelog.
- Added an MIT LICENSE, a .gitignore and a GitHub README with navigation links, install and contributing sections.

## 5.9

### Workstation Setup

- Machine settings (admin): the **High Performance** plan is created when missing, named for the Windows language ("Wysoka wydajność" / "High performance") with the standard description (no more "Created by Tools"), tuned for performance, and set to display off 15 min on AC / 10 min on battery and sleep never on AC / after 1 hour on battery.
- Machine settings (admin): System Protection turned on with up to 5% disk space for restore points; Startup and Recovery set to no automatic restart and an event written to the system log; "Change brightness based on content" turned off (Windows 11 22H2+, only where the display supports it); Network discovery and File and printer sharing turned on (Domain and Private profiles, language-independent rule groups).
- User settings: Start menu without recent items (recently added apps and recently opened items) and with All apps shown as a list.
- Step 3 is now "Windows Update: turn on options and check for updates": turns on "Receive updates for other Microsoft products", "Get the latest updates as soon as they are available" and automatic optional updates, opens Settings > Windows Update and clicks Check for updates (UsoClient as a fallback). Windows does the downloading and installing in its own window.
- New step 4 "Windows Update: install optional updates": opens Advanced options > Optional updates, expands the groups, ticks every update and clicks Download & install (English and Polish labels).
- App searches: Chrome is searched as just "chrome"; steps renumbered (5 searches, 6 Installed apps).
- Restore machine settings now also restores the display/sleep timeouts on battery and switches the firewall rules it enabled off again. System Protection size and the created power plan are not undone.
- Setup steps print details under each [ OK ] / [FAIL] line.

### Start group and PC overview

- New first group "Start" with "Start here" (PC overview on one screen: computer, user, domain, Windows, uptime, CPU, RAM, disk space, IP, admin status, pending restart, battery).

### Knowledge Base (10 new pages, English and Polish)

- Using Tools; Troubleshooting playbooks (symptom by symptom, **clickable steps that jump to the command**); Hardware bench runbook (condensed from the PC Hardware Troubleshooting Runbook); BIOS keys, Safe Mode and recovery; Windows 11 setup without a Microsoft account (OOBE\BYPASSNRO, start ms-cxh:localonly, registry value, other ways, with the build-dependence caveat); Event ID cheat sheet; Windows error codes (update, general, more stop codes); Ports and IP ranges; Tool licences (commercial use).

### Interface

- Cyan is the default color (the Color menu still switches; nothing is stored).
- Group headers (Start, Diagnostics, Repair, Maintenance, Knowledge Base) are drawn as accent bands with a left bar and a divider; categories are indented and the selected one has an accent mark.
- Searching shows a "Search results" group first: every matching command from all categories in one list with the category in the last column.
- One "Quick" menu with two sections (system info; repair and network) replaces "Quick PowerShell" and "Quick CMD" (everything ran in PowerShell anyway).
- Tooltips on Run, Copy command and Recent.

### Recommended Tools

- Links added for MemTest86, OCCT, Prime95 and 3DMark; Cinebench added (free from Maxon; commercial-use terms not verified).

### Bugs found and fixed

- Taskbar Widgets reported success although the registry write was denied: the read of the missing value returned 0 and the errors were not terminating. All setup writes and reads now use -ErrorAction Stop; the Widgets step falls back to reg.exe and then to the Settings page, and reports which method worked.
- The UI-automation helpers of steps 3 and 4 used the Windows automation types before loading them (found in review; would have failed on first use).
- Step details were printed above the [ OK ] line, which made them look like they belonged to the previous step.
- The "Show saved Wi-Fi password" description named an entry that does not exist.
- Re-checked: bracket and quote balance of every PowerShell snippet, single double-quoted placeholder per prompt, C# 5 syntax, English/Polish parity of every page (same blocks, same links), and that every [[link]] points to a real command.

### Notes

- Build with `build.bat` and report any compiler message. Try the Workstation Setup steps (especially 3 and 4, which click the Settings window) on a spare PC first.

## 5.8

### New: Workstation Setup (Maintenance group; replaces the earlier standalone setup script and its launchers)

- Preview setup (no changes): the plan plus the current state of every setting; no admin needed, writes nothing.
- 1. Machine settings (admin)      - one chained run: backup, Search + Widgets policies, High Performance plan (created if missing), display 10 min / no sleep on AC, Microsoft Update + optional updates, Microsoft Update service registration. Numbered [ OK ] / [FAIL] lines and a closing summary.
- 2. User settings (signed-in user) - one chained run: backup, dark mode, wallpaper, Explorer This PC + Compact view, Search / Task View / Widgets hidden (registry, reg.exe, then the Settings-page fallback), clean Explorer restart, read-back verification.
- 3. Install Windows and Microsoft updates (admin) - separate on purpose (long, may need a restart).
- 4. Open app download searches    - Chrome, Adobe Reader, graphics driver for the DETECTED GPU (NVIDIA / AMD / Intel, none for Basic Display; one tab per vendor on hybrid laptops), 7-Zip.
- 5. Open Installed apps           - plain window opener, kept separate so no other window covers it.
- Restore user settings / Restore machine settings (admin).
- Backups: user.json in %LOCALAPPDATA%\ToolsSetupBackup, machine.json in %ProgramData%\ToolsSetupBackup (first backup is kept on re-runs). These are the only files the section creates; the old setup.log is replaced by the console + Save result.
- "Restore point first" applies to steps 1 and 3 (the user step and the restores are excluded).

### Bugs found in the original script, fixed in the port

- Preview demanded administrator rights (the admin check ran before the preview block) and created the backup folder and log although it "changes nothing". The new preview needs no admin and writes nothing.
- Display / sleep timeouts were parsed from the English text "Current AC Power Setting Index", so on Polish Windows they were never backed up and could not be restored. They are now read from the hex values, independent of the language.
- The Widgets fallback searched for the Polish word with a literal "z with dot"; a .ps1 saved without a BOM breaks that character in Windows PowerShell 5.1. The character is now built from its code point.
- Explorer was restarted from the elevated process with a fixed 2-second wait, which could leave a second, elevated Explorer. The port waits for Windows to respawn the shell and starts Explorer only if it did not come back. The same fix is applied to Quick Fixes: Restart Windows Explorer and Rebuild icon and thumbnail cache.
- The final report vanished when the script relaunched itself elevated in a window that closed at the end. Output now stays in the console.
- Restore wrote the old wallpaper path but never redrew it. Restore now refreshes the wallpaper.
- The "Errors" counter was always 0 (nothing logged errors); failed steps are now counted and set the exit code.
- Failed updates were retried on every one of the 3 passes; they are now skipped after the first failure.
- Backups were mixed (user and machine in one file under one profile); they are now separate, and the user step refuses to run when the app runs as a different account than the signed-in user.
- Variable $matches shadowed PowerShell's automatic variable; renamed.
- Not ported: the cleanup of a Task View policy created by an older version of the script (only relevant on PCs prepared with that old version).

### New: colors

- Top bar > Color: green, magenta, cyan, red, white. Backgrounds, selection, buttons, tabs and borders follow the theme; success (green), caution (amber), error / danger (red) and info colors stay fixed so their meaning never changes.
- Changing color (or language) rebuilds the window but now keeps the console text, the last command (Run again / F5), the active tab and the selected category. The color resets to green at the next start (nothing is stored on the PC).
- Minimum window width is now 1200 px (the top bar has one more button); smaller screens are still handled.

### Still true

- One standalone exe; nothing is written to the PC except files you explicitly create and the two setup backups.

## 5.7

### New: Motherboard & BIOS (the BIOS / UEFI category, renamed and extended; sits after CPU & Temperatures)

- Motherboard details (moved here from System Information): manufacturer, model, version, serial, chassis type.
- CPU socket, Memory slots (slots / used / free, maximum capacity, per-slot module, DDR type), Expansion slots (PCIe usage).
- Chipset and platform drivers: vendor system drivers with version and date + a clickable search link "board model + chipset driver download" (manufacturer stripped, like the BIOS and GPU links).
- Onboard devices and their drivers: network, audio, Bluetooth, storage, USB (Microsoft generic drivers hidden).
- Virtualization status: firmware setting, SLAT, hypervisor running (with a note about the False-while-Hyper-V-runs quirk).
- Restart into UEFI setup (shutdown /r /fw, 10 seconds, confirmation first).
- Kept: BIOS version info (with search link), Boot mode and Secure Boot, TPM status.
- 11 commands, all with Polish titles and descriptions. 193 commands in 22 categories in total.

### Bug Fixes (found in the review of 5.6)

- Console buttons: eight buttons in one row overflowed at the smallest window size (a scrollbar covered them). They are now in two rows (reply row and action row).
- Prompts rejected paths containing $ (admin shares such as \\pc\c$). A $ is now allowed and is escaped before it is placed in the PowerShell string, so it can never start a variable or sub-expression. Other restrictions are unchanged.
- "Restore point first" created a restore point even for commands that only read or clean up (show Wi-Fi password, BitLocker keys, Defender scan, Temp cleanup, spooler / Explorer / audio restarts, backups, disk checks, ...). Those 23 commands are now excluded; system-changing ones (network resets, firewall reset, SFC/DISM repairs, Windows Update reset, DLL / app re-registration, power plans, ...) still get one. The elevated helper enforces the same rule.
- Removed a dead start-up log call.
- Re-checked: brackets / quotes of every PowerShell snippet, single double-quoted prompt placeholders, C# 5 syntax, EN / PL coverage (strings, titles, descriptions, reference pages).

### Still true

- One standalone exe; nothing is written to the PC except files you explicitly create.

## 5.6

### New categories

- Quick Fixes: restart Explorer, rebuild icon + thumbnail cache, restart audio services, restart / rebuild Windows Search, re-register Microsoft Store, re-register all apps (Start menu fix), Outlook reset navigation pane / safe mode.
- Domain & Policy: domain + Entra ID join status, applied Group Policies, Group Policy HTML report, forced refresh, secure channel check, time sync, domain controller, current user and groups.
- Changelog (Knowledge Base): the history of every version, EN + PL, built into the exe; the running version is read from the exe and shown at the top.

### New commands

- Security: BitLocker status, key protector IDs, recovery passwords (deliberate, with confirmation), expiring / expired certificates.
- Windows Repair: Full Windows repair (SFC, DISM, SFC) in one go; Windows Update reset (all steps) replaces the three manual steps; Create restore point, List restore points; Activation expiry, product key from BIOS, Office activation status.
- Network: Ping / Trace route / DNS lookup / TCP port test now ask for the host (prefilled with the old targets); Proxy settings, VPN connections, Mapped drives and SMB connections, Test a network path (UNC), Find devices on the local network.
- Events: Find events by ID (7 days), Errors and warnings in the last N hours, Last crash summary (stop code + minidumps).
- CPU: Top 15 by live CPU % (3-second sample).  Battery: Battery wear %, What is blocking sleep.
- System Information: Save a support bundle to a folder (system report, systeminfo, ipconfig, errors, updates, dxdiag, msinfo32).
- Disk: Back up Desktop and Documents to a chosen folder (robocopy).
APP
- Console: errors (stderr) in red; Run again (button + F5); Find in output (Ctrl+F, F3); Copy for ticket (header with PC, user, date).
- Toolbar: "Restore point first" switch (asks Windows for a restore point before every Caution / High-risk command; skipped with a visible note when the command would run without admin rights) and a "Recent" list of the last 10 commands.
- Command-line mode: Tools.exe --run "title" [--param v] [--out file] and --list, no window, exit codes documented in README.
- Every command has a Polish description (rows, tooltip, confirmation dialog, search); the command output stays English.
- Prompt defaults can use %DESKTOP% (the real Desktop folder). Folder / path prompts accept up to 260 characters.
- Standalone: still one exe built by build.bat; it needs no other file and writes nothing to the PC (except files you explicitly create, such as the support bundle or a report).

### Small fixes

- "ACPI thermal zone" no longer recommends HWiNFO64 (not free for commercial use); "List power plans" notes that the active plan is starred.
- Windows Update reset no longer ends with a red exit code because one service was already running.

### Not changed / skipped on purpose

- No custom-catalog file (the exe stays self-contained), no remote execution, no local user / password management, nothing that downloads software.

## 5.5

### Requested changes

- Recommended Tools: FurMark now carries a license line ("NOT free for commercial use - companies need the paid Geeks3D PRO Pack license") in English and Polish. Added MediCat USB (medicatusb.com; its description warns that it bundles third-party tools with their own licenses) and Sysinternals Live (live.sysinternals.com, run the tools straight from the web).
- System Information: removed "Quick system summary", "CPU details" (the Quick PowerShell menu now uses "Full CPU information" from CPU & Temperatures) and "Full system report" (the top-bar button still works; the command lives in a hidden category).
- Starts in English (5.3/5.4 followed the Windows language and started in Polish on a Polish PC).
- Printers: "List installed printers" and "Default printer" now print a clickable search link "printer model + driver download". The model is taken from the driver name (the printer name when the driver is generic), \\server\ prefixes and "(Copy 1)" / "PCL 6" suffixes are removed, duplicates are merged, PDF / XPS / OneNote / fax printers are skipped.

### Duplicates removed or merged

- Same tool twice: msinfo32 (BIOS + Drivers -> one "System Information (GUI)" in System Information), Device Manager (GPU copy removed, Drivers keeps it).
- Covered by another entry: "Recent system events" (Event Logs), "Identify motherboard model and revision" (Motherboard information), "Check Secure Boot state" (Boot mode and Secure Boot), "Find devices with problems" (Devices with errors), "Third-party driver store (pnputil)" (Third-party drivers), "Registry Run keys" x2 (Startup programs), "Open Task Manager (Startup apps tab)" (Startup applications), "Active power plan" (List power plans marks it), "WinSAT CPU only" / "WinSAT memory only" (WinSAT full benchmark), "Physical disks" (merged into "Physical disks and health", which now also shows the bus type).
- Moved to where they belong: "Startup programs" -> Boot & Startup, "List power plans" -> Battery & Power.
- 165 -> 148 visible commands. Kept on purpose: the individual DISM steps, the separate TCP/IP and Winsock resets next to the combined reset, and both IP views (ipconfig /all and Get-NetIPConfiguration).

### Bug fixes

- The status bar still said "History and event log updated" after every command although those tabs are gone; now "Operation finished".
- Category counts in the left tree used a different filter than the list when searching in Polish.
- Removed 52 unused interface strings left over from the removed tabs.
- Category descriptions of System Information and BIOS / UEFI no longer promise removed items.
- Review of all source files and every PowerShell snippet (brackets/quotes balance, C# 5 syntax only): no further problems found.

### Not changed

- Recommended Tools has no top-10 cut (your list of additions replaces that idea).
- Licenses: HWiNFO64, WizTree, OCCT and Recuva are also free for personal use only; only FurMark got the note you asked for.

## 5.4

- Pinned category removed completely (it did not survive a restart, and the tool stores nothing on the PC). Removed the Pin button, the right-click Pin item, the star marker, the pinned="true" catalog attribute and all related strings. The left tree is back to the 19 normal categories.
- BIOS version info: the search link is now "model name + BIOS download" (was "BIOS update"). Any manufacturer text at the start of the model name (e.g. "HP EliteDesk ..." or "ASUSTeK ...") is stripped before searching.
- GPU and driver details: after the adapter details it now prints a clickable search link per real adapter, "GPU name + driver download". Virtual adapters (Microsoft Basic Display, Remote Display, Hyper-V, ...) are skipped. Shown in both languages' UI; command output stays English.

### Not changed

- Recommended Tools still has the full list; cutting it to a top 10 is waiting for your answer about work PCs.

## 5.3

### Requested changes

- Window title is now "Tools" (also the message-box captions and the file description). New "T" icon (dark tile, green letter) in the title bar, taskbar and on the exe (app.ico, built in).
- BIOS / UEFI compacted: "BIOS version and release date" and "Open a web search for a newer BIOS" removed; "BIOS version + link..." renamed "BIOS version info" / "Informacje o wersji BIOS". It shows manufacturer, version, release date and the search link (model name only).
- System Information: "Windows version" removed (OS and computer details has it).
- New Pinned group at the top of the left tree. Pin / Unpin with the star button, the right-click menu, pinned rows show a star. Pins last until the app is closed (also across the EN/PL switch). Permanent pins are baked in with pinned="true" in Catalog.xml.
- Nothing is stored on the PC any more: no language file, no log. Polish Windows starts in Polish, others in English; EN/PL switches for the current run.
- "Find large folders" is now a built-in command: asks for a folder (default: system drive) and lists the 15 largest sub-folders with sizes. No more link.
- SMART details, Bootable memory test, GPU driver clean reinstall and Boot repair reference no longer open web pages; they print short guidance text in the console.
- Defender quick/full scan check that Defender is on before scanning. If another antivirus has taken over (error 0x800106ba) they say so, name the registered antivirus and finish with exit code 1. Defender status also shows the running mode and registered antivirus.
- "Open Windows Security" opens the real app (windowsdefender:). Windows Update, Troubleshooters, Recovery settings, Startup applications, Printer settings and Network reset are now plain "Open" actions: no console, no misleading "No output" message, and they work while another command runs.
- "Startup impact" is now "Startup programs" / "Programy startowe": Name, Enabled (from Task Manager's approval keys), Scope (Current user / All users / Other user) and Command; Local Service / Network Service leftovers (the OneDriveSetup lines) are hidden with a note. The duplicate "Startup command inventory" in Security was removed.
- Recommended Tools: FurMark added to stress testing; HWMonitor, WizTree, Recuva and DDU added.
- "Shortcuts & Tools" is now "Shortcuts" / "Skróty" (Win+R commands and keyboard shortcuts only).
- All of the above in both languages.

### Bug fixes

- Errors in the console showed raw "#< CLIXML <Objs ...>" text. PowerShell's error envelope is now decoded to the message plus "Error ID: ...", without the "At line / + ~~~" noise.
- Folder prompt accepts paths up to 260 characters (was 64) and ending in a backslash (C:\).
- Session pins no longer duplicate commands in the Quick menus.

### Known limits

- Command code, descriptions and guidance text are English only.
- Keeping the exe name PCRepairToolkit.exe; rename the file freely.

## 5.2

### Requested changes

- BIOS web search (both the link in "BIOS version + link..." and "Open a web search for a newer BIOS") now uses only the model name (PC Model / board Product), without the manufacturer.
- Tabs "03 Windows event log", "04 App history" and "05 Notes" removed. Only "01 Tool catalog" and "02 Operations console" remain (Ctrl+1 / Ctrl+2). The Event Logs category on the left is the way to read events; its description now points to the Event Viewer entry.
- Notes and tips removed everywhere (button, page and the tip blocks of command categories). Pure reference pages (Hardware, POST beeps, Recommended tools, Shortcuts) stay.
- Catalog tab: bottom detail pane removed. A slim toolbar now holds Run / Copy command / Open page plus a one-line summary of the selected entry. The full description and the command are in the row tooltip. Right-click a row for Run / Copy command; Ctrl+C copies the command, Enter runs.
- "Open user Temp folder" and "Open Windows Temp folder" replaced by "Clear user Temp folder" and "Clear Windows Temp folder" (confirmation first, reports MB freed, Windows one asks for admin). The Disk category had identical delete commands, so those two were removed.
- "PC Assembly & Repair Checklist" category removed (19 categories, 169 commands).
- Everything done in both languages (EN + PL titles, categories, UI strings).

### Bug fixes / cleanup

- Command output is no longer written to disk. Before, the last 12000 characters of every command's output were logged, which included Wi-Fi passwords from "Show saved Wi-Fi password". The log is now a plain one-line-per-event text file (%LOCALAPPDATA%\PCRepairToolkit\Logs, kept 30 days, no output, no viewer).
- Searching text that appears only in a category's Polish description showed "no commands match"; the filter now matches EN and PL consistently.
- Searching no longer matches hidden tip text in command categories.
- Event Logs category text no longer refers to the removed tab.
- Hardware Reference, POST Beeps and Recommended Tools had no Polish version (PL mode showed English). They are now fully translated.
- NativeEvents.cs (event reader) removed from the build because nothing uses it any more.
- Removed unused dialogs/strings/history code.

## 5.1

### Base

- Kept the tabbed 5.0 look/architecture (catalog, console, event log, history, notes).
- Compared against the standalone v5 (single-file) edition and ported what 5.0 was missing.

### Bug fixes

- GUI tools (winver, msinfo32, Device Manager, Disk Management, dxdiag, msconfig, Task Manager, Resource Monitor, Event Viewer, Services, System Restore, Reliability Monitor, mdsched, wsreset, cleanmgr, sigverif, Power Options, ...) were run through the PowerShell console pipe, which waits until the window is closed. The console stayed "Running", Run was disabled and the app could not be closed. They now open normally (new launch="true" catalog attribute, 24 entries) and keep working while another command runs.
- Notepad / Explorer entries (hosts file, boot log, SFC log, Temp folders) now use Start-Process, so they no longer block the console. The boot log entry explains how to enable logging if the file is missing.
- Hardcoded C: / C:\Windows replaced by %SystemDrive% / %SystemRoot% (CHKDSK, fsutil, WinSAT, Windows Update reset, temp cleanup). Titles no longer say "C:".
- Wi-Fi profile prompt rejected common names (e.g. names with an apostrophe or brackets). New validation allows them and only blocks characters that could break out of the quoted PowerShell string (" ` $ control chars, curly quotes, trailing backslash). Elevated helper uses the same check.
- Elevated helper now also refuses launch-only and copy-only entries.
- Run button was disabled for ALL entries while a command ran; now only for entries that need the console.
- Event log reader opened publisher metadata once per event (very slow on 2000 rows); now cached per source and released at the end. Events without a message template now show their raw event data.
- Event time parsing no longer throws on odd timestamps.
- Event status line said "last 1 days"; now shows the chosen range ("24 hours", "7 days", ...).
- Clicking a group header ("DIAGNOSTICS", ...) in the left tree no longer drops the selection.
- Window grew on every EN/PL switch on scaled displays; bounds are now restored after DPI scaling and clamped to the screen (min size lowered so it fits 1080p at 150%).
- Defender status no longer asks for UAC (Get-MpComputerStatus works as a normal user).
- Battery report / status, Wi-Fi, adapter and VRAM commands print a clear message instead of an error on PCs without that hardware (desktop, no Wi-Fi, no network).
- Empty "No output" results and failed commands now explain themselves.
- Old history logs are deleted after 30 days.
- app.manifest lists all supported Windows versions and is DPI aware.

### Ported from the standalone edition

- Clickable links in the console (BIOS "find a newer one" search link).
- New BIOS commands: version + search link, open web search for a newer BIOS, boot mode (UEFI/Legacy) + Secure Boot.
- Friendlier TPM and Secure Boot checks.
- Quick system summary (Quick PowerShell menu), readable uptime.
- Full system report: each section is wrapped (one failing section no longer spoils the rest) + Printers section.
- Printers: default printer, drivers, ports, spooler status, clear queue + restart, auto-start spooler, test page, Devices and Printers, troubleshooting notes (EN/PL).
- WinSAT full benchmark prints a readable score table.
- Pending-reboot check counts queued file renames.
- Elapsed timer in the console state line while a command runs.
- Enter key runs the selected command.
- Extra hotkeys: Ctrl+1..5 switch tabs.
- Run commands table gained control printers / printmanagement.msc.

### Ui polish

- High-DPI support, double-buffered grids (no flicker), notes/reference pages show bold labels ("Key: value", "Label - text"), long tree entries get ellipsis.
- Windows Terminal missing -> clear message.

### Known limits

- Command code, descriptions and reference tables are English only (titles/UI/notes are translated).

## 5.0

- Base: tabbed catalog with risk levels, console with a UAC helper over a named pipe, native event-log reader, English and Polish.
