# Verification — Tools 7.2 development candidate

Baseline: codex-7.1 commit 101d78a0875f795ddab9fd7619c07230cfb7e99c. The exact baseline was cloned before changes; its static verifier passed all checks with the original WIP source as a comparison. The previous Windows CI verified 7.1 build, parser and CLI catalog; it did not test physical hardware or GUI.

## Audit / corrections
- Reused existing read-only dashboard collector, existing catalog command titles, C# 5 WinForms and PowerShell engine. All 36 category IDs and all 226 command titles retained; 65 reference links verified. Both language variants retained.
- Dashboard scan previously ignored hidden process exit status and could yield incomplete results; now handles nonzero exit, timeout and cancellation as failed/unavailable. Extended data is explicitly requested only, no automatic repair or network probes.
- Rules count only queried records, distinguishing unavailable from no match. Event 41 is not a diagnosis. Storage warning suggests backup before further tests; WHEA, disk and GPU correlations are observations, not component conclusions. Defender status does not establish absence of other AV; Secure Boot may be inaccessible.
- List empty area repaint only below last row or header; visual regression is still unverified.
- Workstation step 2 scripts are preserved (7.1 already contains the plain-text long-command fix). Both are checked for length in EN/PL and the harmless long-command probe exercises actual Windows PowerShell quoting. The settings-changing commands themselves are not run by CI.
- Source/manifest 7.2.0.0, changelogs, README and compilation inputs updated. CI compiles with warnings treated as errors and checks embedded catalog.
- No new third-party dependencies, telemetry, mandatory network access, persistent settings, or automatic file creation. TXT export requires explicit selection and privacy notice.

## Verification to run
- Static (Linux): `python3 tasks/verify_static.py --baseline-zip WIP_source_7.1.zip`.
- Windows CI: `tasks/verify_windows.ps1` — PowerShell AST, compilation, embedded catalog, diagnostic synthetic rules, workstation argument lengths and long-command probe in both languages.
- Windows 10 and 11 physical test PC: UI themes and DPI, empty list, EN/PL, Dashboard refresh, explicit diagnostic scan and cancel, links to catalog, report export, standard/admin and sensor/driver variants, no unintended file writes. Real customer system tests, actual Workstation Setup mutations and repairs are intentionally unverified.
- No release/tag/master merge until explicit release approval.

## References
- Microsoft Event 41: https://learn.microsoft.com/en-us/troubleshoot/windows-client/performance/event-id-41-restart
- Microsoft Get-WinEvent: https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.diagnostics/get-winevent
- Storage reliability provider: https://learn.microsoft.com/en-us/powershell/module/storage/get-storagereliabilitycounter
