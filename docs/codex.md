# Codex development setup

The repository is the source of truth. The development branch `codex-7.1` contains the 7.1 source candidate and engineering rules; master/release history are not changed by the migration. Start tasks from the development branch until the owner approves merging it.

## Cloud environment

The owner’s private **Tools** environment is published and available to select in Codex for future chats. It is pinned to the verified PR #1 commit `ebfb654c`; its start skill safely selects the current `codex-7.1` tip on fresh clean checkouts and preserves existing work or explicit branch selections. Cloud static verification passed (30 checks, zero failures). Git access is restricted to the selected repository; unrestricted internet is disabled. To recreate it or use another account, follow the steps below.

1. Open [Codex](https://chatgpt.com/codex/cloud) on web or desktop and sign in to the account that owns Tools.
2. In Codex Cloud settings, create an environment for `Dekrazi/Tools`, or select it when starting a cloud task. Name it Tools. If GitHub access needs authorization, grant access to this repository only.
3. No package installation, secrets, special network access or additional services are required. The source is plain C#, XML and PowerShell. Use Python 3 for the static check: `python3 tasks/verify_static.py`.
4. Review the environment and publish it. Select the `codex-7.1` branch as the task base until merge is approved. Open separate tasks for scoped changes. Codex reads AGENTS.md automatically; keep tasks/todo.md current.
5. Cloud workers are not Windows hardware test machines. Use the Windows CI job for compile, parser and CLI checks; use a Windows test PC for the manual checklist in tasks/verification.md.

See [Codex Cloud environments](https://developers.openai.com/codex/environments/cloud-environments).

## Windows build and checks

Run `build.bat` on Windows for a portable executable. Run `powershell -NoProfile -File tasks/verify_windows.ps1` for the non-destructive verifier. The verifier parses catalog PowerShell without executing the commands; it builds an executable into temporary storage and smoke-tests its embedded catalog. GitHub Actions produces a downloadable executable artifact on a successful build, not a published release. Actual GUI, telemetry, admin and compatibility testing is still required.

## Suggested first Codex task

Read AGENTS.md and tasks/todo.md. Review the current 7.1 source candidate without changing architecture or command IDs. Inspect Windows CI results and address only demonstrated validation failures. Report which checks pass, which were not run, and the remaining Windows manual tests. Do not merge or publish a release.
