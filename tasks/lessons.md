# Engineering lessons

- **Native owner-drawn tree flicker:** frequent full-control invalidation for hover/selection produces needless repaint. Enable the documented native double-buffer extended style and invalidate only affected rows; verify on Windows at different DPI settings. Do not equate implementation with a verified flicker fix.
- **Telemetry provenance:** a thermal-zone sensor is not evidence of CPU core temperature. Keep each measurement labelled by source; missing/unsupported telemetry and unknown health must never become zero, OK, or a confirmed failure. Check both availability and error semantics.
- **Verification boundaries:** a portable WinForms application still requires Windows runtime/device testing. XML and static source checks, or an illustrative layout preview, cannot substitute for compilation and actual Windows testing.

- **Diagnostic usefulness:** aggregate local event evidence by provider and ID, prioritize findings over routine inventory, and distinguish missing provider data from unperformed tests. Generic recommendations on passed readings are misleading.
- **Dark owner-drawn controls:** WinForms missing subitem style may inherit black SystemColors.WindowText, not Color.Empty. Choose explicit themed text and verify foreground contrast against both normal and selected backgrounds; test all palettes separately from real UI rendering.

- **Backup before modification:** any failed registry snapshot, failed write or invalid previous backup must stop workstation changes before they start. Test failure paths and restore exact values/types in mocks; never run actual setup automatically in CI.
- **Test controls on Windows:** palette checks catch contrast errors but live controls with synthetic fixture data exercise layout, rendering, navigation, filtering and safe console cancellation. Windows Server test runners are not the same as Windows 10/11 clients.

- **Redirected interactive input:** encode replies as UTF-8 explicitly for both normal and elevated PowerShell input. Use an explicit redirected UTF-8 stream reader with BOM detection rather than relying on a host-cached Console.In reader. Verify Polish and other Unicode names through the actual console and fixture copy, not only an encoded command line.
- **Fresh scan snapshots:** cached findings are not a new scan. Enable before/after capture only after an explicitly completed scan with a timestamp.

- **WinForms popup lifetime:** never dispose ContextMenuStrip inside its Closed event; native SetVisibleCore may still access its handle. Reuse an owned menu and release after the message loop; test actual menu open, selection, dismissal and parent closure, not merely adding favorites.

- **Window rebuilds and background reads:** cancel the per-window Dashboard collector on FormClosed; do not start an overlapping old collector on language/theme rebuild. Test with a synthetic slow child process and verify prompt cancellation.
- **Hidden command links:** route links to the hidden report through explicit execution; ordinary catalog tools remain selected without automatic execution.

- **Console interpretation:** parse only known command stdout (never the displayed command itself), require successful completion and no stderr/truncation, retain raw output, and select follow-up tools without executing them. Unknown or contradictory data produces no inferred result.

- **Native grid repaint during a search/filter:** managed item count can be ahead of the actual list-view. Only cover empty client area when native count and managed count agree and the native rectangle lookup succeeds; otherwise leave the paint untouched. Suppress selection/detail updates during replacement and test repeated shrinking/growing lists.

- **Worker completion and UI ownership:** marshal result-panel updates (including creation/disposal of follow-up buttons) to the execution panel's UI thread. Even when simple property access appears to work, native child controls created by a PowerShell continuation can have the wrong HWND owner. Exercise a worker-thread callback and restoration in the actual WinForms test.
