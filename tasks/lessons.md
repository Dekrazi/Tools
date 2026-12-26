# Engineering lessons

- **Native owner-drawn tree flicker:** frequent full-control invalidation for hover/selection produces needless repaint. Enable the documented native double-buffer extended style and invalidate only affected rows; verify on Windows at different DPI settings. Do not equate implementation with a verified flicker fix.
- **Telemetry provenance:** a thermal-zone sensor is not evidence of CPU core temperature. Keep each measurement labelled by source; missing/unsupported telemetry and unknown health must never become zero, OK, or a confirmed failure. Check both availability and error semantics.
- **Verification boundaries:** a portable WinForms application still requires Windows runtime/device testing. XML and static source checks, or an illustrative layout preview, cannot substitute for compilation and actual Windows testing.

- **Diagnostic usefulness:** aggregate local event evidence by provider and ID, prioritize findings over routine inventory, and distinguish missing provider data from unperformed tests. Generic recommendations on passed readings are misleading.
- **Dark owner-drawn controls:** WinForms missing subitem style may inherit black SystemColors.WindowText, not Color.Empty. Choose explicit themed text and verify foreground contrast against both normal and selected backgrounds; test all palettes separately from real UI rendering.
