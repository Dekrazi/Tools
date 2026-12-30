# Tools 7.1 — approved build plan

Baseline: WIP_source_7.1.zip (assembly version 7.0); PDF visual reference. User approved the complete pending scope by saying build. Preserve WinForms, embedded XML, PowerShell and portable behavior.

## Files and responsibility
- Program.cs, Workspace.cs: Dashboard above START, two tabs, targeted flicker fix, hover-only descriptions, restyle.
- Dashboard.cs, Catalog.xml, Loc.cs: health, unavailable readings, actionable issues, network, manual ping and driver commands; both languages.
- README.md/txt, CHANGELOG.md/txt, tasks/: release documentation and verification.
- Delivery: updated complete source ZIP, untouched original source backup, rendered visual previews (clearly identified if simulated), executable only if compiler available.

## Risks
- WIP already implements part of the list: retain and repair, don't duplicate.
- Windows telemetry / counters / privileges vary; don't mislabel ACPI as CPU core, unknown as healthy, or missing values as zero. Never download drivers.
- Preserve keyboard shortcuts, command jump, language/theme rebuild, search, console and other commands. No persistent data or new dependencies.
- Windows runtime unavailable here unless verified otherwise; report compiler and on-device checks honestly.

## Checklist
- [x] Inventory baseline; earlier audit and plan approved.
- [x] Inspect and render design PDF; audit source/workflow.
- [x] Dashboard collection and commands (catalog), UI integration and data cards.
- [x] Tree and tabs, command hover, modern compact style.
- [x] Update localization, version, changelogs, notes.
- [x] Validate XML, references, metadata, PowerShell and C#; compile/test where possible.
- [x] Generate preview images, delivery zip and backup; inspect contents and report limitations.

## Verification criteria
Exact catalog order; warning links resolve; missing values explicitly unavailable; manual latency command not run on refresh. Dashboard only appears in tree; tab switch, searches, selected entries, session rebuild remain coherent. English and Polish themes remain supported. Check XML and references; verify build version/resources. Separate static validation, automated checks, Windows runtime results.

## Final review
- WIP already contained all required ordered first commands and partial collectors/cards. Retained existing commands and corrected stale wording, missing availability and telemetry provenance.
- Source implementation and illustrative previews completed. Code changes limited to Program.cs, Workspace.cs, Dashboard.cs, Catalog.xml and Loc.cs; documentation, tasks verification, previews and original backup supplied. Version 7.1.0.0; no project architecture change.
- Static automated checks passed: catalog identity/metadata/order/references, warning destinations, C# and changed PowerShell lexical balance, literal Polish UI key coverage, resource inputs, version and backup identity. No C# compiler, PowerShell engine or real Windows runtime present; see verification.md for Windows tests.
- [x] Windows CI verification script passes and builds portable exe (migration run 51927964056).
- [ ] Real-system manual verification, including themes, localization, tree flicker, diagnostics, UAC, console and compatibility (not done here).
- Release status: source candidate, not a verified executable release.

# Codex migration (approved)

- Scope: migrate the verified 7.1 source candidate from the delivered ZIP to a new GitHub branch; leave master and releases unchanged. Add repo-local AGENTS.md, cross-platform static checks and a least-privilege Windows CI build with downloadable artifact. Connect a reusable Codex Cloud environment where account access permits.
- Affected files: AGENTS.md, app.manifest, README.md, docs/codex.md, tasks/todo.md, tasks/verify_static.py, tasks/verify_windows.ps1 (CI artifact output), .github/workflows/windows-build.yml and setup documentation. Source candidate is uncompiled until CI runs; preserve all existing project files and any unrelated repository content.
- Risks: public repository; no private data, credentials, personal profile, or unrelated attachments. Do not overwrite master or release an untested binary. CI must parse/compile/list only, never execute repairs. Codex setup may require account authorization. Preserve no-persistent-data behavior.
- [x] Inventory GitHub master and verified 7.1 ZIP; approved migration.
- [x] Add project rules, migration notes, static tests and Windows CI.
- [x] Review migration changes, run local static checks and verify source integrity.
- [x] Upload to dedicated branch, open draft PR and inspect CI.
- [x] Create and publish the private Tools Codex environment; verify the source checkout and repeatable static checks.

## Migration review
- Static verifier passed with and without original WIP baseline (36 categories, 226 commands, 65 reference links, 21 warning occurrence targets, 182 localization keys). Corrected stale manifest version to match assembly 7.1.0.0.
- Windows workflow: read-only repository permission, no persisted checkout credentials, 10-minute timeout, static check, Windows PowerShell AST parse, compiling with warnings as errors, exact CLI listing, 14-day portable EXE artifact only on success. No repair commands run.
- Codex Cloud environment Tools published after account authorization. Only the Tools repository is selected, Git access is restricted to that repository, visibility is private, unrestricted internet is disabled, and no packages, secrets, or services were added.
- GitHub branch: codex-7.1; draft PR #1. All 30 migrated repository file hashes verified; master unchanged. Windows CI run 51927964056 passed static checks, parsed 189 executable PowerShell scripts, compiled 7.1.0.0 with warnings as errors, matched all 189 runnable CLI catalog entries, and uploaded PCRepairToolkit_7.1.exe. Real-system manual verification still outstanding. Updated checkout/upload actions to their Node 24 versions after CI reported Node 20 deprecation; Windows CI run 51928119024 also passed and uploaded the portable executable.

- Verified in the Codex cloud checkout at ebfb654cdd607806eb4cd4ac5b19a8362968df0e: 30 static checks passed, zero failures, clean codex-7.1 branch. The environment is pinned to this verified commit; the start skill selects the current candidate tip only on a fresh, clean, automatically provisioned checkout and preserves explicit branch selections and existing work. No source changes, merge, or release were performed during cloud setup. Real Windows UI and hardware testing remains outstanding.

# 7.2 — approved build (2026-12-26)
- [x] Establish 7.1 baseline at 101d78a; repeat static audit vs original WIP. Prior Windows CI compiled and listed catalog; real hardware/UI tests not claimed.
- [x] FEAT-001: shared dashboard/diagnostic data, explicit read-only scan, structured evidence/state and next command, cancel, bilingual report export. Extend existing collector only for explicit deeper checks; no automatic repairs or network probes.
- [x] BUG/Issue #2: source fix to prevent column artifacts; manual Windows theme test outstanding.
- [x] Workstation step 2: verified command-line transport and both language variants in CI; actual setup operation not run.
- [x] Version, bilingual changelog, source backup, illustrative previews and release gate; compiled on separate development branch, no merge/tag/release.

# 7.3 — approved development build (2026-12-26)
- Baseline 7.2 source / CI artifact; preserve 7.2 branch and no release changes.
- [x] Review diagnostic report: 33 rows, mostly observations (14) or unavailable (8); rows lack specific evidence and sometimes recommend backup for healthy disks. No raw customer report enters repository.
- [x] Redesign diagnostics: ranked actual findings, meaningful evidence summaries, group repeated system events, concrete next tests, distinguish untested/unsupported/access failures, no automatic repair or external probes; synthetic tests including no-fault and unavailable cases.
- [x] Source fix for black/default font in owner-drawn generic lists, menus and text colors; add five-theme contrast regression test.
- [x] Existing dashboard cards, navigation, driver ordering and manual ping reviewed. Add direct catalog shortcuts (DNS flush, single adapter restart, spooler, Device Manager, Windows Update) with explicit Run and existing risk confirmation. No repair execution in CI.
- [x] Read complete synchronized Hub board; all seven original entries confirmed. States to be updated separately after build verification.
- [x] Bilingual changelog, version/manifest, standalone EXE CI, complete source ZIP and 7.2 backup, accurate verification boundaries (Windows CI 51984561276).
- [ ] Physical Windows 10/11 UI, privileges, sensors and real repair operations (not available in cloud runner).

# 7.3.1 — additional QA (approved 2026-12-26)
- Baseline 7.3 commit 4b3b3d4bc1f8f9ffc7c75d28859c73d945d41e17; preserve its artifact and branch.
- [ ] Safe Workstation Setup step 2 mock tests (both Win10/11 and EN/PL; fail closed if backup fails); no real settings mutations in CI.
- [ ] Actual WinForms smoke harness for both languages, five themes, dashboard cards, search, changelog, actionable diagnostic filters, console execution/cancel and rendering; deterministic synthetic fixture data, no repair commands.
- [ ] Expand independent diagnostic and provider regression checks; evaluate real collector on Windows CI.
- [ ] Verify patched source/EXE/version naming, bilingual changelog, clean branch and new verified artifacts.
- [ ] Update Hub only for acceptance criteria actually completed. No master merge/tag/release.
- Physical Win10/11 hardware, actual UAC prompts and workstation operation on a disposable client VM remain separate manual gates.

# Tools 7.4 - approved development build (2026-12-27)
- Baseline: codex-7.3.1 at 24c3d15 plus verified on-device fixes for NVIDIA fractional temperatures and redundant protected registry restore writes.
- User-approved: remove overlapping catalog tools, selective file backup, Dashboard symptom shortcuts, adaptive interactive diagnostics and clearer results, session-only service record, complete EN/PL text, simplify catalog.
- Keep fixed company Workstation Setup settings and restore; no profile redesign. Single self-contained exe; no application settings, logs, notes, or automatic reports on disk. Explicit technician-initiated backups, reports and Windows command effects remain documented exceptions. No credential masking change requested; never publish customer records.
- Implementations: Catalog.xml (de-duplicate, backup), Dashboard/Program/GuidedDiagnostics/Loc (guided UI, interactive tests), Workspace.cs (service session in memory), metadata and bilingual documentation, tests and build wiring.
- [x] Verify all new catalog/navigation references, translations and command metadata.
- [x] Restore and retain previously verified local fixes.
- [x] Test guided paths (all symptoms, choices, cancellation, PL/EN and five palettes), service session, selective backup preview/copy with synthetic data.
- [x] Run safe local Windows QA; distinguish real client/physical checks from mock/CI.
- [ ] Verify GitHub CI.
- [x] Update embedded changelog + CHANGELOG.md/txt, readme, version/manifest, verified standalone executable.
- [ ] Push development branch; verify remote commit, CI and exact artifact; update Development Hub only with supported outcomes. No master merge or published release/tag.
- Remaining hardware/OS coverage: physical NVMe and actual Windows 10 client only if available; do not claim passed without evidence.
Local verification (Windows 11):
- 37 static checks passed, 187 runnable PowerShell entries parsed; exact CLI list match.
- Four mocked Workstation Setup/restore combinations, 11 backup/network fixture checks, guide graph selftest (six symptoms), diagnostic and theme tests, real extended collector in EN/PL, 14 allowlisted local commands.
- Ten live WinForms UI scenarios: two languages, five themes; navigation, essential/all views, risk filter, favorites, guided branching, service report, fresh-scan before/after snapshots, console cancellation and UTF-8 input; actual selected-file backup of a synthetic Unicode path through the app console, explicit COPY and no write before authorization.
- Local candidate EXE 7.4.0.0, single-file, SHA-256 6944085C463016581B2ED33870DFC9B3BBA204A15F8200F1F1F2DAF3F1C73015. No customer data or test artifacts committed.
- Previously tested real Polish Windows 11 Workstation step 2/restore, RTX 5080 fractional temperature and elevated SATA SMART readings; those two local fixes included. Physical NVMe and real Windows 10 client still not tested. No live repair or network sweep in this QA.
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
# MAINT-004 - full tool catalog
- [x] Program.cs: remove Essentials and the risk selector, including their state and layout row. Keep risk labels and confirmation prompts.
- [x] README.md/txt and tasks/UiSmoke.cs: document the default catalog and verify every visible category against its ordered entries, search and navigation.
- [x] Local Windows 11: static verification and verify_windows.ps1 passed, including 187 scripts, 14 read-only invocations and 10 WinForms scenarios (PL/EN, five themes). Development build 7.4.2.0 SHA-256 5879F9E9F151DDB61B27552466C85D737958F0C333BE82DE67C9EC4AD68589FB.
- [ ] MAINT-003 still requires physical NVMe and Windows 10 client testing.

# Development Hub follow-up — candidate after 7.4.3
- [x] Source: BUG-003: surface bounded, progressive Dashboard reads without masking failure; test timeout/partial and cancellation. Keep full diagnostics independent and opt-in.
- [x] Source: BUG-004: separate Win10/Win11 setup into selectable categories inside one collapsible group, preserve exact commands.
- [x] Source: MAINT-006/007: remove Performance options and the user-facing long-command probe; keep safe transport QA; move overview/inventory to System Information and prominent Dashboard access.
- [x] Source: FEAT-009: review duplicate cleanup/Windows repair operations; preserve distinct repair paths and confirmation, organize logically. Record rationale.
- [ ] FEAT-007/008/MAINT-005: propose focused next features and UI ideas; test lightweight and compatible design; do not claim client coverage not done.
- [ ] Run static checks and Windows CI on isolated development branch; no master merge/tag/release.

- Static verification passed; exact XML comparison confirms only the two explicitly removed tools and Dashboard collector changed, all other command definitions unchanged.
- Windows repair: keep narrow and full SFC/DISM and Update actions distinct (different effects), keep dedicated diagnostics and recovery. Windows Update is now separate; four activation reads moved to System Information. Cleanup runs measurement list first.
- Proposed next features (not implemented): session-only printable intake/hand-over summary; explicit comparison of two captured hardware snapshots; read-only laptop battery/charging checklist; compact Dashboard first-view on narrow screens with optional details. Avoid automatic network probes, persistent settings and extra dependencies.
- Candidate version 7.4.4; CI branch only. Physical Windows 10 and NVMe not verified. Do not equate server CI with client hardware.

# 7.4.5 – approved UI and usability candidate
- Baseline master 069a388d7639017d80cec6d2842619d1e0d72c08; development branch codex-7.4.5; no release or merge without approval.
- Keep existing six compact symptom buttons, add fixed quick-access shortcuts; put essential warning and overview data first. Existing deep readings remain available.
- Global ranked bilingual search, explicit clear, purpose filters (all by default), readable selected-tool panel, adaptive layout. No command deletion or automatic execution.
- Console: evidence-based summary and explicit follow-up selection for recognized checks only; keep raw output, copy/export/stop. Remove service-session UI and unused session capture/history; recent tools and guided state remain in memory.
- [x] Source changes, review and static checks passed (0 failures).
- [ ] WinForms tests for navigation, search, details, narrow layout, summary evidence, links and no service-session controls; both languages and five themes.
- [ ] Windows CI build and executable verification. Real client and DPI/device testing remain separate.

# 7.4.5 candidate refinement — selected tool panel
- [x] Replace the catalog-only native header (including its unpainted right margin) with a completely themed header aligned with the actual list columns; leave other grids alone.
- [x] Give details a distinct border/gutter, readable title, colored headings and concise risk/admin/undo sections; preserve selectable text and narrow layout.
- [ ] Verify both languages, five themes, empty/long selections, resize, column alignment and painted gutter, without executing tools.
- [x] Static validation: no failures.
- [ ] Windows CI; candidate only, no master or release changes. Confirm the reported artifact on client hardware separately.

# 7.4.6 — approved FEAT-010 and FEAT-011
- Baseline candidate codex-7.4.5: remote af45285c97256a1d40409a94cf3bbb8efeba9e81, tree d7c72a2922d085f0c77b0b1aa3182b04723c3e84; both CI jobs passed. Master/release unchanged.
- [ ] Add a true light palette with dark semantic colors and test every UI surface; preserve all five previous dark palettes and the session-only choice.
- [ ] Native DWM title bar: matching caption, text and active/inactive border on supported Windows; best-effort native dark/light frame, then default on older systems. No global setting, no custom non-client frame. Main window and app-owned dialogs.
- [ ] Preserve console contents and semantic colors across dark/light rebuild, preserve language/session and existing tool behavior.
- [ ] Extend headless contrast and live Windows UI coverage to six palettes x two languages, check native frame controls, light/dark rebuild, console, high contrast and safe fallback. Physical Windows client, per-monitor DPI/Snap are separate manual validation.
- [ ] New assembly/manifest, bilingual changelog/README, static checks, candidate CI and matching source + one verified portable EXE on GitHub development branch only.
