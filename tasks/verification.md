# Verification — Tools 7.1 source revision

## Static automated checks (executed)
See `static_validation.txt` for the actual results. All 36 category IDs and 226 command titles (including 2 hidden commands) from the WIP baseline are retained. The XML parses; EN/PL command metadata is complete; 65 distinct embedded references and all warning destinations resolve. Required command ordering and UI-source contracts pass. C# and modified PowerShell delimiters are lexically balanced. Resource inputs and 7.1.0.0 assembly metadata are present. These are structural checks, not compilation or PowerShell semantic validation.

## Windows-only checks (original source delivery; see CI results below)
This Linux environment contains no .NET Framework compiler, compatible Mono compiler, Windows PowerShell, WinForms runtime, or Windows installation. The .exe was therefore **not built during the original Linux source delivery**. `tasks/verify_windows.ps1` is an optional read-only verification script (apart from temporary build files), designed to parse executable catalog entries, compile with warnings as errors, and confirm the embedded catalog via CLI listing. It does not execute diagnostic/repair commands. Run it on Windows before calling this release ready. Build the actual portable .exe with `build.bat`.

| Manual Windows test | Status |
|---|---|
| Windows 10 and 11; standard/admin; run exe standalone | Not run |
| Startup Dashboard, click navigation incl. same node from console, search/no results/Esc, reference jumps and hidden report shortcut | Not run |
| Ctrl+1/2/3, group expand/collapse, fast hover/selection, flicker, list descriptions on hover, resizing/high DPI | Not run |
| EN/PL in cyan, green, magenta, red, white; cache/rebuild; long network/device values | Not run |
| CPU/GPU/disk telemetry on NVIDIA, AMD, Intel, unavailable sensors; SMART with and without permissions; device warnings | Not run |
| Active/inactive/IPv4/IPv6/VPN adapters, internet status, manual ping and cancellation, blocked ICMP | Not run |
| Existing operations console, Copy, Save, restore points, UAC, cancel and risky command confirmation | Not run |

## Decisions / limits
- Retained legacy Ctrl+1 Dashboard, Ctrl+2 last catalog category, Ctrl+3 console despite having only two tabs.
- CPU core temperature is **unavailable** with current native collection; separate ACPI thermal zones may be readable. Windows counters and hardware/driver interfaces can be absent, even elevated.
- GPU and physical disk activity are the busiest engine/disk snapshot; CPU/GPU device status is Windows-reported, not confirmation of hardware health. NVIDIA temperature is maximum reported by NVIDIA utility. SSD wear/temperature are only displayed if provided by the storage reliability provider.
- Network selection prefers active IPv4 default route, then IPv6; both address families are shown. The latency test sends only four probes per destination, on demand, and blocked ICMP is not proof of no internet.
- Dashboard data is in memory only; language switch re-collects to localize warning text, theme changes reuse fresh readings. No driver downloads, installation or new app dependencies.
- Preview images are illustrative, rendered from source layout and example data. They are not actual WinForms screenshots.

## References informing implementation
- Native tree double buffering: https://learn.microsoft.com/en-us/windows/win32/controls/tree-view-control-window-extended-styles
- Tree extended-style API: https://learn.microsoft.com/en-us/windows/win32/controls/tvm-setextendedstyle
- Windows GPU engine aggregation: https://devblogs.microsoft.com/directx/gpus-in-the-task-manager/
- Storage reliability provider: https://learn.microsoft.com/en-us/powershell/module/storage/get-storagereliabilitycounter
- Physical disk health: https://learn.microsoft.com/en-us/powershell/module/storage/get-physicaldisk
- Storage property definitions: https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-storagereliabilitycounter
- Network configuration/routes: https://learn.microsoft.com/en-us/powershell/module/nettcpip/get-netipconfiguration and https://learn.microsoft.com/en-us/powershell/module/nettcpip/get-netroute
- Windows connectivity profile: https://learn.microsoft.com/en-us/powershell/module/netconnection/get-netconnectionprofile

## Repository CI migration
- Repeatable local static verification: `python3 tasks/verify_static.py` (passed; optional `--baseline-zip` also passed against original WIP).
- `app.manifest` now matches assembly version. The GitHub Actions Windows workflow performs the safe checks and uploads an executable only after success. This is not a release or a substitute for the manual checklist above.
- Windows CI run [51927964056](https://github.com/Dekrazi/Tools/actions/runs/51927964056) passed on Windows Server 2022: 189 executable scripts parsed by Windows PowerShell 5.1; C# compiled with warnings as errors, assembly 7.1.0.0; exact CLI list (189 entries, order and flags) matched; executable uploaded as artifact. GUI, Windows 10/11, physical telemetry, UAC, actual diagnostic execution and repair tests remain unrun.

## 7.3 development verification plan

- Real extended diagnostic collector now runs in the isolated Windows CI VM, passes structured results to the engine, and prints no raw event/device/network data. This does not verify physical sensors or all providers.
- Synthetic rules include a healthy disk, missing SMART, denied telemetry, recurring events, app crash, historical memory failures and separate not-tested states. Headless palette test checks five themes and inherited black text fallback (4.5:1 minimum).
- Additional opt-in catalog actions: one selected adapter restart (caution, explicit validated index, elevation), SFC verify-only (no repair; Windows logs may change when requested). Neither is executed in CI.
- Manual Windows 10/11, languages, themes, high DPI, UI interaction, UAC, actual hardware and workstation operations remain outstanding. No release without explicit approval.

# Tools 7.4 local candidate QA (2026-12-27)
Source structure and bilingual catalog checks: zero failures. 187 runnable PowerShell scripts parsed; compiled with warnings as errors; assembly/manifest 7.4.0.0. Local Windows 11 extended collector EN/PL and 14 allowlisted read-only CLI tests passed. Four mocked Workstation Setup combinations, 11 data-backup/network fixture tests, six guided paths, 10 actual WinForms scenarios across five themes and EN/PL passed. The UI exercised actual Unicode stdin and a selected-file copy of disposable fixture data, not customer data; no writes before explicit COPY. Diagnostic snapshots cannot use a stale cached scan as a fresh result.
Local verified EXE SHA-256: 6944085C463016581B2ED33870DFC9B3BBA204A15F8200F1F1F2DAF3F1C73015.
Actual Win11 step 2/restore, NVIDIA and SATA readings tested earlier on this machine; included fixes retained. Real Windows 10 client, physical NVMe and all other hardware/repair scenarios remain separate. No public release authorized.
- First GitHub Windows Server test exposed redirected-input encoding differences. Added explicit UTF-8 stream decoding and BOM regression; full local verification passed again. Retest CI on both runners.

# Tools 7.4.1 - Favorites menu regression (2026-12-27)
- Reproduced the exact ObjectDisposedException in .NET Framework WinForms: disposing ContextMenuStrip synchronously inside Closed leads to handle access during ToolStripDropDown.SetVisibleCore/ReparentToDropDownOwnerWindow.
- Reuse the Favorites menu, replace its items only when closed, and release the menu after the main window message loop ends.
- Actual regression tests open/close populated and empty menus repeatedly, select an item, and close the parent with the menu open. All 10 live WinForms scenarios (PL/EN and five palettes) and full local Windows QA passed. Actual standalone EXE normal startup and closure exit code 0.
- No changes to tools, company setup, storage requirements or existing command output. Local verified EXE 7.4.1.0 SHA-256 29EC5A032C8A28445EA52DFE4C31975F502B692F1C7DEE9C7467AD238AEDEE31. CI on the patch branch to follow.
# Tools 7.4.2 - pre-master QA (2026-12-27)
- Dashboard symptom buttons use six distinct embedded vector icons, no external assets. Graphics driver restart/VRAM visible in Essentials.
- Removed transient Favorites by user request; Recent stays session-only. Reused Recent/theme menus and released popups after the message loop; corrected hidden report navigation; warning before elevated restart discards memory-only notes; cancels slow Dashboard collector when the form closes/rebuilds.
- Full local Windows 11 QA passed (37 static checks, 187 script/CLI entries, 11 backup/network fixtures, 14 read-only invocations, guide and diagnostic selftests). Actual WinForms 10 scenarios and extra language/theme rebuild: icon alpha/distinctness/bounds, menu open/close/reuse, hidden report fixture, basic/full/search, session notes, cancellation and parent close. Actual standalone start/close exit 0.
- Local candidate EXE 7.4.2.0 SHA-256 8E39789C70DCE0AE3C6D35E7D75E1A9D2AE4E5827C842F3FDDDADB9047CC7CA0. No automatic repair or live network sweep. User explicitly authorized master integration after QA; only fast-forward after branch CI. Release tag not authorized. Real Windows 10 client and physical NVMe remain separate checks.

## 7.4.5 candidate
- Bilingual ranked search, adaptive selected-tool details, default-all purpose filter, compact quick access and read-only result summaries; removed unused service session. Static checks passed; Windows CI remains required.
- New tests use only synthetic command output (no real service restart), check unsupported/ambiguous/failing results and follow-up navigation, all themes/languages and narrower layout. Real Windows 10 / physical NVMe and actual 100–150% monitor DPI checks remain unverified.
