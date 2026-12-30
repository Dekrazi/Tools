TOOLS 7.4.6  -  standalone Windows technician toolbox

  Compact Dashboard quick access, unchanged symptom button sizes; ranked bilingual search, selected-tool details and optional purpose filter (all tools by default); evidence-based console summaries for spooler, device codes and pending reboot with explicit follow-up selection. Removed service session and its diagnostic capture buttons; console copy/export remain. No automatic repairs or persistence.
  PL: Kompaktowe skróty Pulpitu, rozmiary kafelków bez zmian; dwujęzyczne wyszukiwanie według trafności, opis wybranego narzędzia i opcjonalny filtr celu (domyślnie wszystkie). Wnioski konsoli oparte na dowodach dla bufora wydruku, kodów urządzeń i oczekującego restartu, z jawnym wyborem kolejnego narzędzia. Usunięto zlecenie serwisowe i zapis przed/po; kopiowanie i eksport konsoli pozostają. Bez automatycznych napraw i zapisu ustawień.
====================================================
(see README.md for the GitHub description and CHANGELOG.md / CHANGELOG.txt for the history)

BUILD (one time, nothing to install)
  1. Unzip the folder anywhere.
  2. Double-click build.bat  ->  PCRepairToolkit_<version>.exe appears in the same folder, for example PCRepairToolkit_6.3.exe
     (the version number is read from Program.cs; rename the file as you like).
     It uses the C# compiler already inside Windows (.NET Framework 4.x).
  3. If the build prints errors, copy the error lines and open an issue: https://github.com/Dekrazi/Tools/issues
  The result is ONE standalone exe (catalog, icon and manifest are inside it). Copy only that file to other PCs;
  it needs nothing else and leaves nothing behind.

NOTHING IS LEFT ON THE PC
  No settings, no log. It always starts in English with the cyan color; the EN / PL buttons and the Color menu
  (green, magenta, cyan, red, white and full light) change language and color for the current run only. The only files it ever creates
  are the ones you explicitly request (reports, support bundle, selected-data backup) and the two Workstation Setup backups made when you run setup.

USE
  * Two tabs: Tool catalog and Operations console. Dashboard is first in the tree.
    Ctrl+1 Dashboard; Ctrl+2 return to the last catalog category; Ctrl+3 Operations console.
    Dashboard shows read-only hardware, network, restart and Needs attention readings. Readings appear progressively; 45-second limit, partial results retained and labelled. Missing data is n/a.
    CPU core temperature is not inferred from ACPI zones. NVIDIA/SSD readings depend on available interfaces and permissions.
    Dashboard shortcuts select DNS flush, single-adapter restart, spooler, Device Manager and Windows Update.
    Repairs require Run and applicable confirmation. The latency/loss test runs only on demand. The version number is shown left of the Color menu.
  * Run diagnostics: actionable findings first; grouped events and provider reasons; passed, unsupported,
    not verified, not tested and context separately. Read-only; cancellation, follow-up tools and optional report.
    PL: Uruchom diagnostykę: najpierw problemy, grupowanie zdarzeń, przyczyny braków, kolejne testy i raport.
  * Guided troubleshooting: select a symptom on Dashboard, run one suggested test at a time,
    review output, choose the result, and continue. No automatic repairs. PL: Diagnostyka krok po kroku.
  * Catalog: all tools by default, with search. Recent holds the last commands for this session.
  * Selective backup: choose paths, preview size and destination, then explicitly confirm.
    PL: Wybiórcza kopia danych; brak automatycznego kopiowania.
  * Left tree: DIAGNOSTICS, REPAIR, MAINTENANCE, WORKSTATION SETUP and KNOWLEDGE BASE; Setup and Knowledge Base start collapsed.
  * Ctrl+F searches every command by name, code or symptom (slow, no internet, blue screen, will not boot, printer...);
    a "Search results" group gathers all matches in one list. Esc clears. F1 opens "Using Tools".
  * A shield before a command means it needs administrator rights. Caution / High commands show a "how to undo" note.
  * The taskbar button flashes when a command ends while the window is in the background.
  * Ctrl+plus / Ctrl+minus / Ctrl+0 zoom the console and the guides.
  * Enter / double-click runs the selected command; hover a row for the full description and the code.
  * Quick menu: the most used checks and repairs. Recent: the last 10 commands of this session.
  * Console (Ctrl+3): live output with errors in red, Stop, Send reply, Run again (F5), Find (Ctrl+F, F3),
    Copy output, Copy for ticket (PC / user / date header), Save result, Clear.
  * "Restore point first" (toolbar): when ON, a System Restore point is requested before Caution / High-risk commands that
    change the system (read-only and cleanup commands skip it; needs administrator rights).
  * Knowledge base pages: Using Tools, Troubleshooting playbooks (click a step to jump to the command), Hardware bench
    runbook, BIOS keys / Safe Mode / recovery, Windows 11 setup without a Microsoft account, Event IDs, Windows error codes,
    Ports and IP ranges, Tool licences, Intake and hand-over checklist, Hardware reference, POST beeps, Recommended tools,
    Shortcuts, Changelog.

WORKSTATION SETUP (Maintenance group, last category; output follows the app language)
  Two separate sets: first for Windows 11, then for Windows 10. Each has the same seven steps; run the set that matches
  the PC, in order. "Preview setup" says which set fits. A set run on the wrong Windows version stops and changes nothing.
    1. Machine settings (admin)  - High Performance plan (named for the Windows language; display 15 min AC / 10 min battery,
                                   sleep never AC / 1 h battery); System Protection on with 5%; no automatic restart after
                                   a crash + event logged; Fast Startup off; Network discovery and File and printer sharing on.
                                   Windows 11 only: Search and Widgets policies, brightness-by-content off.
                                   Windows 10 only: News and interests policy off.
    2. User settings             - dark mode, wallpaper, Explorer opens This PC, Search box and Task View hidden, Start menu
                                   without recent items. Windows 11 only: Widgets hidden, Compact view, All apps as a list.
                                   Windows 10 only: News and interests off, Cortana and People buttons hidden.
                                   Runs for the SIGNED-IN user and refuses unknown/other accounts or Windows Server.
                                   If the first backup cannot be validated and saved, no settings are changed.
    3. Windows Update (admin)    - turns on the update options, then asks Windows to scan, download and install in the
                                   BACKGROUND (DetectNow, Update Orchestrator task, UsoClient, wuauclt - whichever exist).
                                   Nothing is clicked; Windows decides when it downloads and installs.
    4. Open Windows Update       - opens Settings > Windows Update so you can check for more updates yourself.
    5. App download searches     - chrome, Adobe Reader, the graphics driver of the detected GPU, 7-Zip.
    6. Browsers (admin)          - Chrome and Edge: bookmarks bar always shown, home button shown, homepage www.google.com
                                   (as "recommended" policies: defaults the user can still change; Restore undoes them).
    7. Programs and Features     - opens the classic Control Panel list of installed programs.
  Restore user settings / Restore machine settings (admin) put the first saved values back (they work for either set).
  Backups: %LOCALAPPDATA%\ToolsSetupBackup\user.json and %ProgramData%\ToolsSetupBackup\machine.json.
  If steps 1 and 2 print nothing, check Windows Security protection history or the antivirus log.

DASHBOARD / SYSTEM INFORMATION
  "PC overview" (one screen) and "Hardware inventory" (a short list: motherboard, processor, memory, graphics, storage).

COMMAND LINE (no window)
  Tools.exe --run "Command title" [--param value] [--out file] [--lang pl]
  Tools.exe --list [--out file]
  The title is the English command title (a unique part of it is enough). Output goes to --out, or to stdout when
  redirected. Exit code = the command's own code; 2 unknown / ambiguous title, 3 needs a window, 4 bad --param,
  5 needs administrator (start from an elevated prompt; no UAC prompt in this mode).

SECURITY NOTES
  * The elevated helper accepts only a category id + title of an embedded admin command (plus one validated parameter,
    max 260 characters, no quotes / backtick / control characters; a $ is escaped).
  * SmartScreen / antivirus may warn about a self-built program that can run admin commands. Building it yourself from this
    source is the safe route: every command is in Catalog.xml.
  * "Show saved Wi-Fi password" and "Show BitLocker recovery passwords" reveal secrets - use only on your own or authorised PCs.

FILES
  Program.cs     main window, navigation, search, toolbar, themes menu
  Workspace.cs   colors / themes, controls, the console
  Runner.cs      PowerShell runner, UAC helper, GUI launcher, command-line mode
  Model.cs       catalog model + XML loader      Loc.cs  EN / PL interface strings      Navigation.cs  tab bar      Dashboard.cs  the Dashboard tree view
  Catalog.xml    all commands, pages and translations (embedded in the exe)
  app.manifest, app.ico, build.bat

LICENSE
  MIT - see LICENSE. Project page: https://github.com/Dekrazi/Tools (releases: https://github.com/Dekrazi/Tools/releases)
