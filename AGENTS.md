# PC Repair Toolkit — engineering rules

## Workflow
- Read existing code, `tasks/todo.md`, and `tasks/lessons.md` before related work. Plan multi-step tasks in `tasks/todo.md` with affected files, behavior, risks, checkable steps and verification. Obtain approval before substantial features or architectural changes; an explicit build request for an agreed scope counts. Small isolated fixes can proceed.
- Keep the checklist current; revise the plan if evidence invalidates it. Record decisions, deviations, tests and limitations. Use independent subagents for scoped research, testing or review where available; verify their findings.
- Keep changes narrow, preserve existing functionality and command identifiers, and fix root causes. No framework migration, rewrite, new dependencies or speculative fixes without a documented technical need and approval.
- Work on a development branch; do not merge to master, tag, or publish a release without explicit approval.

## Architecture and product
- This is a portable Windows technician toolbox. Preserve C# WinForms, the Windows .NET Framework compiler, embedded `Catalog.xml`, and existing PowerShell execution engine. Keep UI, model, execution and storage responsibilities separate; respect project conventions.
- Deliver one standalone exe for Windows 10/11. No installer, background services, required network access, cloud service dependencies, telemetry or persistence on customer machines. New optional storage requires approval and documentation. Do not write files unless explicitly triggered by the technician.
- Prioritize diagnostics, troubleshooting, repair, inventory, guided service procedures and service documentation. Keep recommendations freeware permitted for commercial use apart from agreed exceptions (FurMark, MediCat USB and Cinebench).
- Every command needs accurate English and Polish titles, descriptions, administrator and risk metadata. Preserve identifiers and references. Check the embedded catalog after changes. Explain effects, confirmation requirements and undo options.
- Preserve the existing five themes, localization, keyboard navigation, console, export, and portable UAC workflow. Keep command rows compact; descriptions are visible in the selected-tool panel and command code remains available via hover/copy. Dashboard sits above START; only Tool catalog and Operations console are tabs.

## Diagnostic accuracy and safety
- Separate observations, possible causes and confirmed failures. Missing, unsupported or inaccessible measurements are unavailable, not healthy or zero. Account for Windows versions, permissions, drivers and hardware. Do not label ACPI thermal zones CPU core temperatures. Windows-reported health and single readings do not prove physical health.
- Require explicit confirmation for disruptive, destructive or configuration-changing actions. Never silently modify firmware, BIOS/UEFI, drivers, partitions, boot configuration or security settings. Driver lookup opens searches only; no automatic download.
- Protect customer data. Inform the technician before sensitive collection/export; do not expose passwords, recovery keys, tokens or secrets in output, reports or logs. Handle errors explicitly without sensitive information.
- Prefer Microsoft Learn and original hardware vendor documentation for technical behavior. Record consequential references and distinguish supported from experimental behavior.

## Verification and releases
- Verify structural validity, automated behavior and actual Windows operation separately. Run `python3 tasks/verify_static.py` for repeatable static checks. On Windows run `powershell -NoProfile -File tasks/verify_windows.ps1` for PowerShell parsing, C# compilation, and embedded-catalog CLI listing. GitHub Actions runs the safe checks; it never runs repair commands.
- Validate catalog XML, duplicate identifiers, translations, metadata, references and command ordering. Test PowerShell behavior, exit status, standard/admin operation and optional providers on Windows; test UI themes, English/Polish, navigation, console, cancel, clipboard and export. Verify Windows 10/11 where applicable. A compiled artifact or CLI smoke test is not a real-system hardware/UI test.
- On approved new versions update assembly metadata, in-app changelog, CHANGELOG.md, CHANGELOG.txt, README.md/txt as needed. Check resources/build scripts, final diff, portable binary and regressions. Deliver source backup plus accurate previews (label mockups), and a verified executable only when built.
- Report changes, actual static/automated/Windows results, limitations, and next steps. Never claim unrun tests passed or ship a known regression without documentation and approval. Add reusable corrections to `tasks/lessons.md`.

See `tasks/verification.md` for 7.1's outstanding Windows checks and technical decisions. See `docs/codex.md` for development setup.
