# Tools

[Releases](https://github.com/Dekrazi/Tools/releases) · [Install](#install) · [Build from source](#build-from-source) · [Highlights](#highlights) · [Use](#use) · [Categories](#categories) · [Workstation Setup](#workstation-setup) · [Command line](#command-line) · [Contributing](#contributing) · [Changelog](CHANGELOG.md) · [License](#license)

A single-file **Windows technician toolbox**: 222 ready-to-run diagnostic, repair, maintenance and setup commands in 19 categories, a built-in knowledge base, and a console that shows the output. It is written in C# (WinForms), built with the compiler that ships with Windows, and the result is **one standalone `.exe`** - no installer, no runtime to install, nothing left behind on the PC.

The interface is available in **English and Polish** (titles, descriptions, tooltips, knowledge base). Command output stays English, except for the overview/inventory and Workstation Setup commands, which follow the app language.

![Tools 7.1 - illustrative dashboard preview](docs/previews/Tools_7.1_Dashboard_preview.png)

[Catalog preview](docs/previews/Tools_7.1_Catalog_preview.png) · [Historical Windows screenshot (6.0)](docs/screenshot.jpg)

> Version 7.1 previews use illustrative sample data and are not live Windows screenshots.

## Highlights

- **222 commands**, each with a risk level, an admin flag, a description and the exact code that will run. The catalog shows all tools by default. Search by name or keyword. The current session Recent list helps repeat commands. Read it, copy it, or run it.
- **Everything runs in one console** with live output, errors in red, *Stop*, *Send reply* (for Y/N prompts), *Run again* (F5), *Find* (Ctrl+F / F3), *Copy for ticket* and *Save result*.
- **UAC done safely** - the app starts as a normal user; commands that need administrator rights are run by a small elevated helper over a named pipe that accepts **only the embedded catalog entries** (category + title + one validated parameter). *Restart as administrator* removes the prompts.
- **Restore point first** switch - asks Windows for a System Restore point before commands that change the system.
- **Dashboard** - opens first in the tree. Windows, CPU/GPU utilization and reported status, disk activity and reliability, memory, free space, network status and actionable Needs attention items. Read-only; readings appear during collection, timeout is bounded to 45 seconds with partial results clearly labelled, and unavailable readings are marked n/a. PC overview and hardware inventory shortcuts are available immediately. ACPI is a thermal-zone reading, not CPU core temperature. NVIDIA temperature requires its utility; storage temperature and wear depend on permissions and hardware. Manual latency/loss test is available from the network card. Dashboard shortcuts select DNS flush, single-adapter restart, spooler restart, Device Manager and Windows Update without automatically running repairs.
- **Diagnostic Intelligence (7.3)** — click Run diagnostics on Dashboard. Actionable findings first, separate passed/unsupported/not-tested/context results, grouped event evidence and specific next checks. Cancellation and optional TXT report. No automatic repair. / PL: Uruchom diagnostykę: najpierw problemy, oddzielne zaliczone kontrole i braki danych, grupowanie zdarzeń, kolejne testy, anulowanie i opcjonalny raport.
- **Guided troubleshooting (7.4)** — choose a symptom on Dashboard, run an explicit suggested test, read the output, record the result and continue. Network, printer, performance, Windows Update, crashes and storage. No automatic repairs or background probes. / PL: Wybierz objaw na Pulpicie, uruchom test, oceń wynik i przejdź dalej; brak automatycznych napraw.
- **Selective data backup (7.4)** — choose specific paths, review size and destination, then explicitly confirm copying. No blanket Program Files copy. / PL: Wybiórcza kopia danych z podglądem rozmiaru i potwierdzeniem.
- **Hardware inventory** - the key hardware in one short list: motherboard, processor, memory, graphics and storage.
- **Themes (7.4.6)** — full light mode plus five dark palettes, native caption colors where DWM supports them, and session-only switching without files. Console history stays readable. / PL: Jasny i pięć ciemnych motywów, natywne paski tytułowe tam, gdzie obsługuje je DWM, zmiana bez zapisu plików.
- **Quick access (7.4.5)** — compact Dashboard shortcuts select Device Manager, Windows Update, DNS flush and graphics driver restart; no extra-large tiles or automatic repair.
- **Visible tool details (7.4.5)** — description, action, risk, admin and undo guidance; optional purpose filter, all tools by default. Console summaries use recognized read-only command evidence only, with follow-up tools selected rather than executed. / PL: Widoczny opis i dowody z konsoli, kolejne narzędzia wybierane jawnie.
- **Search understands symptoms** - type *slow*, *no internet*, *blue screen*, *will not boot* or *printer* and get the commands that help (English and Polish keywords).
- **Undo hints** - Caution and High commands say how to undo them, in the confirmation, in the selected-command toolbar and its tooltip, and at the top of the console.
- **Finished alert** - the taskbar button flashes when a long command (SFC, DISM, chkdsk) ends while you are in another window.
- **Workstation Setup** - a numbered, repeatable procedure for preparing every new PC the same way, as two separate sets (Windows 11 and Windows 10), with backup and restore (see below).
- **Knowledge base** with clickable troubleshooting playbooks, event IDs, error codes, BIOS/boot keys, hardware bench runbook, ports and IP ranges, tool licences, Windows 11 setup without a Microsoft account, an intake and hand-over checklist, and a changelog. The group starts collapsed; click its header to open it.
- **Command-line mode** for unattended use: `Tools.exe --run "Ping a host" --param 8.8.8.8 --out result.txt`.
- **Six color themes** (five dark palettes: cyan by default, green, magenta, red, white; plus a full light palette) and a language switch; nothing is stored between runs.
- **The app itself never downloads anything.** The only web links are search links and official vendor pages that *you* open (commands you run may of course use the network, for example ping or Windows Update).

## Install

There is no installer.

1. Open [Releases](https://github.com/Dekrazi/Tools/releases) and download `PCRepairToolkit_<version>.exe` (or the zip) from the latest release.
2. Copy the exe anywhere (a USB stick is ideal) and double-click it. You can rename it freely.
3. Windows 10 or 11 with .NET Framework 4.x (already part of Windows) is all it needs.

The exe is not code-signed, so Windows SmartScreen or an antivirus may warn about a program that can run administrator commands. If you prefer not to trust a download, [build it yourself](#build-from-source) - every command is readable in `Catalog.xml`.

## Development

See [Codex development setup](docs/codex.md), [engineering rules](AGENTS.md), and [verification status](tasks/verification.md). The 7.4.6 source continues to require device/OS-specific validation; existing 7.1 preview images are historical.

## Build from source

Requirements: Windows 10 or 11 (Workstation Setup has a separate set for each). The .NET Framework 4.x compiler (`csc.exe`) is part of Windows, so nothing has to be installed.

1. Download or clone this repository.
2. Double-click **`build.bat`**.
3. **`PCRepairToolkit_<version>.exe`** appears in the same folder, for example `PCRepairToolkit_6.3.exe` (the version number, including a nonzero patch, is read from `Program.cs`). It is self-contained: the catalog, icon and manifest are inside.

For a separate Windows-only verification (syntax parsing, compile with warnings as errors, and embedded catalog CLI listing), run `powershell -NoProfile -File tasks/verify_windows.ps1` from the extracted source directory. The script runs designated read-only diagnostic commands, actual WinForms controls with synthetic data, mock-only Workstation Setup/restore and the extended collector on the Windows test machine; it never runs repair commands or external network probes.

If the build prints errors, they are plain C# compiler messages - please [open an issue](https://github.com/Dekrazi/Tools/issues) with the output.

## Use

| Key | Action |
|---|---|
| Ctrl+F | Search every command (results are gathered in one list); on the console tab, search the output |
| Enter / double-click | Run the selected command |
| F5 | Run the last command again |
| F3 | Next match in the console output |
| Ctrl+1 / Ctrl+2 / Ctrl+3 | Open Dashboard (tree), return to Tool catalog category, open Operations console |
| Ctrl+C (in the list) | Copy the command text (bilingual commands are copied with their small `Tr` helper, so they also run in a plain PowerShell window) |
| F1 | Open the *Using Tools* page |
| Ctrl+plus / Ctrl+minus / Ctrl+0 | Zoom the console and the guides (Ctrl+mouse wheel works too) |
| Esc | Clear the search |

The Tool catalog and Operations console are the only tabs. Click Dashboard to view the dashboard. Select a row for its description, risk and requirements; hover for command code. Search ranks names and symptoms and keeps navigation available; Esc clears it. Click a group header (Diagnostics, Repair, Maintenance, Workstation Setup, Knowledge Base) to collapse or expand it. A shield before a command name means it needs administrator rights.

Risk levels: **Low** only reads, **Info** is informational, **Caution** changes settings or deletes data, **High** can break things. Caution and High ask for confirmation.

## Categories

| Group | Category | Commands | What it covers |
|---|---|---:|---|
| Diagnostics | System Information | 15 | PC overview, hardware inventory, activation, Windows, uptime, software and reports. |
| Diagnostics | CPU & Temperatures | 6 | Processor details, load and the temperature sensors Windows exposes natively. |
| Diagnostics | Motherboard & BIOS | 12 | Board model and revision, CPU socket, memory and expansion slots, chipset drivers, BIOS, boot mode, Secure Boot, TPM and virtualization. |
| Diagnostics | Disk & Storage | 12 | Inspect physical disks, volumes, free space and filesystem health. Back up important data before repairs. |
| Diagnostics | Memory (RAM) | 6 | Inspect memory modules and utilization; test only when the user can tolerate a restart or downtime. |
| Diagnostics | GPU & Display | 6 | Check graphics hardware, display mode and driver symptoms before reinstalling drivers. |
| Diagnostics | Battery & Power | 11 | Battery health, power plans and sleep/wake diagnostics for laptops and desktops. |
| Diagnostics | Event Logs | 10 | Quick queries for errors, warnings and crashes. For browsing and filtering open Event Viewer (first entry). |
| Repair | Quick Fixes | 10 | One-click fixes for common annoyances: Explorer, icons, audio, search, Store apps and Outlook. |
| Repair | Network Diagnostics | 25 | Test connectivity layer by layer. Avoid network resets until simpler checks identify a likely local stack problem. |
| Repair | Domain & Policy | 8 | Domain / Entra ID join, Group Policy, secure channel and time sync: the usual suspects when a company PC cannot log in or does not get its policies. |
| Repair | Windows Repair | 14 | Integrity checks, repairs, recovery, Store and restore points. |
| Repair | Windows Update | 5 | Update history, restart, targeted cache reset and full reset. |
| Repair | Boot & Startup | 15 | Start with diagnostics and Windows recovery. Boot repair commands are environment-specific and should not be run blindly. |
| Repair | Drivers & Devices | 8 | Identify device errors and export drivers before major changes. Do not install generic driver packs on managed computers. |
| Repair | Printers & Print Spooler | 14 | Check the selected printer, correct port and driver before reinstalling. Printing commands may require elevation. |
| Maintenance | Security & Malware | 18 | Check status before scanning. On company devices, follow endpoint protection policy and do not disable security controls to troubleshoot. |
| Maintenance | Cleanup & Performance | 8 | Prefer built-in cleanup and measurement over “debloat” scripts or blanket performance tweaks. |
| Workstation Setup | Preview and restore | 3 | Preview or restore the fixed settings. |
| Workstation Setup | Windows 11 setup | 7 | Numbered company-standard Windows 11 steps. |
| Workstation Setup | Windows 10 setup | 7 | Numbered company-standard Windows 10 steps. |

Knowledge base pages:

- **Using Tools** — Keys, buttons, risk levels and the command line in one page.
- **Troubleshooting playbooks** — Symptom by symptom: which commands to run, in order. Click a name to jump to the command.
- **Hardware bench runbook** — No power, no picture, freezes and restarts: the bench procedure in short, condensed from the PC Hardware Troubleshooting Runbook.
- **Intake and hand-over checklist** — What to do when a PC arrives, while you work, and when you give it back - so nothing is lost and nothing is forgotten.
- **BIOS keys, Safe Mode and recovery** — Which key opens the BIOS or boot menu, and how to reach recovery and Safe Mode.
- **Windows 11 setup without a Microsoft account** — OOBE\BYPASSNRO, start ms-cxh:localonly and other ways to create a local account during setup, with the caveats.
- **Event ID cheat sheet** — The event IDs worth knowing in the System, Application and Security logs.
- **Windows error codes** — Update and servicing codes, general error codes and more blue screen stop codes, with the usual cause.
- **Ports and IP ranges** — Common TCP / UDP ports, private and special IP ranges and subnet masks.
- **Tool licences (commercial use)** — Which recommended tools are free for commercial use. Checked in November 2026; licences change.
- **Hardware Reference** — Compatibility and connector reminders. The motherboard manual and exact product specifications take precedence.
- **POST Beeps & Debug LEDs** — Use beep codes and board diagnostic LEDs as clues, not universal diagnoses.
- **Recommended Tools** — Download from official project/vendor sites; avoid repackaged installers and generic driver-pack sites.
- **Shortcuts** — Run commands and keyboard shortcuts.
- **Changelog** — What changed in each version of Tools. The running version is shown at the top.

## Workstation Setup

Prepares a new PC the same way every time (Maintenance group, last category). It has **two separate sets**: the Windows 11 set comes first, then the Windows 10 set. Each set has the same seven steps; run the set that matches the PC, in order. *Preview setup* tells you which set fits and shows the current state of every setting; a set that is run on the wrong Windows version stops with a message and changes nothing. Output follows the app language.

| Step | Both Windows versions | Windows 11 only | Windows 10 only |
|---|---|---|---|
| **1. Machine settings (admin)** | High Performance power plan (named for the Windows language; display off 15 min on AC / 10 min on battery, sleep never on AC / after 1 hour on battery); System Protection on with 5% disk space; no automatic restart after a crash, event logged; Fast Startup off; Network discovery and File and printer sharing on | Search and Widgets taskbar policies; "change brightness based on content" off | News and interests policy off |
| **2. User settings (signed-in user)** | Dark mode, built-in wallpaper, File Explorer opens to This PC, taskbar Search box and Task View hidden, Start menu without recent items, Explorer restarts | Widgets hidden, Compact view, Start *All apps* as a list | News and interests off; Cortana and People buttons hidden |
| **3. Windows Update (admin)** | Turns on the Microsoft-products, latest-updates and optional-updates options, then asks Windows to scan, download and install **in the background** (DetectNow, the Update Orchestrator scan task, UsoClient, wuauclt - whichever exist). Nothing is clicked and no restart is forced | | |
| **4. Open Windows Update** | Opens Settings > Windows Update (the classic page where Settings is missing) so you can check for more updates yourself | | |
| **5. App download searches** | chrome, Adobe Reader, the graphics driver for the detected GPU, 7-Zip (nothing is downloaded) | | |
| **6. Browsers (admin)** | Chrome and Edge: bookmarks (favorites) bar always shown, home button shown, homepage www.google.com. Set as "recommended" policies, so they are defaults the user can still change (the settings page then says "managed by your organization"); *Restore machine settings* undoes them | | |
| **7. Programs and Features** | Opens the classic Control Panel list of installed programs | | |

*Restore user settings* and *Restore machine settings* put the first saved values back; they work for either set, because every setup command saves the same complete backup. The fixed company Workstation Setup remains unchanged. The two backup files (`%LOCALAPPDATA%\ToolsSetupBackup\user.json` and `%ProgramData%\ToolsSetupBackup\machine.json`) are the only files the app creates on its own.

> If steps 1 and 2 print nothing, check Windows Security protection history or your antivirus log. Security software may have blocked the command; the long-command transport regression remains in automated QA.

> What Windows does after step 3 is up to Windows: it decides when to download and install, and some builds ignore some triggers. The output lists exactly which triggers were sent. Windows 7 and 8.1 are not supported by the app's commands.

## Command line

```
Tools.exe --run "Command title" [--param value] [--out file] [--lang pl]
Tools.exe --list [--out file]
```

The title is the English command title. Output goes to `--out` or to stdout when redirected. Exit code is the command's own code, or **2** unknown/ambiguous title, **3** needs a window, **4** bad `--param`, **5** needs administrator (start from an elevated prompt; there is no UAC prompt in this mode).

## Contributing

Issues and pull requests are welcome. Ground rules: everything user-visible needs **English and Polish** text; the app must stay a **single exe that writes nothing to the PC** unless the user triggers it; recommended tools must be **freeware that is allowed for commercial use** (say so on the licence page).

Commands live in `Catalog.xml` (embedded in the exe) - adding one needs no C#:

```xml
<command title="Ping a host" titlePl="Ping hosta" risk="safe" shell="PowerShell" admin="false" quick="cmd"
         param="HOST_NAME" paramLabel="Host name or IP address:" paramLabelPl="Nazwa hosta lub adres IP:">
  <description>Sends four pings.</description>
  <descriptionPl>Wysyła cztery pingi.</descriptionPl>
  <code>ping -n 4 "HOST_NAME"</code>
</command>
```

- `risk`: `safe`, `info`, `caution` or `danger`. Caution and danger ask for confirmation.
- `admin="true"` runs it through the elevated helper. `launch="true"` opens a GUI tool. `copyonly="true"` only copies the text. `norp="true"` skips the restore point.
- `param` is a placeholder that must appear exactly once, inside double quotes; the value is validated before it is used.
- Messages a command prints can be bilingual with the helper the app defines for every command: `Tr 'English text' 'Polski tekst'`.
- Reference pages are categories with `<reference>` blocks (English) and `<reference lang="pl">` blocks (Polish) of the same shape; `[[Command title]]` makes a clickable link.

After editing, run `build.bat` and check that the Polish text appears when you switch to PL.

## Design notes

- Commands are plain PowerShell stored in `Catalog.xml` and embedded in the exe - every command can be read before it runs.
- User input is only ever placed inside a double-quoted PowerShell string after rejecting quotes, backticks and control characters (a `$` is escaped).
- The elevated helper refuses anything that is not an embedded admin command.
- Nothing is written by the application unless a technician explicitly requests an export, selected-data backup, support bundle, or workstation settings operation. The two Workstation Setup backup files are created only when the technician runs the setup; they are needed for restore. Session notes, themes and history remain in memory. Windows commands can have their own documented effects.

| File | Purpose |
|---|---|
| `Program.cs` | main window, navigation, search, themes, toolbar |
| `Workspace.cs` | colors/themes, controls, the console |
| `Runner.cs` | PowerShell runner, UAC helper, GUI launcher, command-line mode |
| `Model.cs` | catalog model and XML loader |
| `Loc.cs` | English/Polish interface strings |
| `Navigation.cs` | tab bar |
| `Dashboard.cs` | the Dashboard tree view (cards, thin scrollbar, data parser) |
| `Catalog.xml` | every command, knowledge-base page and translation (embedded in the exe) |
| `app.manifest`, `app.ico`, `build.bat` | manifest, icon, build script |

## Status and disclaimer

The code was developed with AI assistance. The PowerShell commands are syntax-checked, but not every command has been tested on every Windows build or edition. **Try new commands on a spare PC first**, especially the Caution/High ones and the Workstation Setup steps. Use at your own risk; see the licence.

The *Recommended Tools* and *Tool licences* pages only link to the vendors' own sites; no third-party software is bundled. Licences change - check them before relying on them in a company.

## License

[MIT](LICENSE) - free to use, copy, modify and distribute, including commercially, as long as the copyright notice is kept. The software is provided "as is", without warranty of any kind.
