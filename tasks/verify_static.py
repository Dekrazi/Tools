#!/usr/bin/env python3
"""Dependency-free source/catalog checks. Run with Python 3; no Windows commands run."""

import argparse
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
import zipfile

ROOT = Path(__file__).resolve().parents[1]
CS = {"Program.cs", "Model.cs", "Loc.cs", "Runner.cs", "Workspace.cs",
      "Navigation.cs", "Dashboard.cs", "Icons.cs", "Diagnostics.cs", "GuidedDiagnostics.cs"}
ORDER = {
    "cpu": ["CPU and chipset: drivers info and search links"],
    "bios": ["Motherboard: info and driver search links"],
    "gpu": ["GPU and driver details"],
    "events": ["Open Event Viewer"],
    "drivers": ["Device Manager", "Devices with errors"],
}
REQUIRED_COMMANDS = {
    "Dashboard data", "Latency and packet loss test (gateway and internet)",
    "IP / gateway / DNS details", "Check for a pending reboot", "Full system report",
    "Devices with errors", "Hardware inventory (what this PC has)",
    "Last 20 system errors", "PC overview (one screen)",
}
STRING = r'"(?:\\.|[^"\\])*"'


def verify(baseline=None):
    errors = []

    def check(ok, description):
        print(f"{'PASS' if ok else 'FAIL'}: {description}")
        if not ok:
            errors.append(description)

    def unique(values):
        return all(values) and len(values) == len(set(values))

    def not_blank(value):
        return bool(value and value.strip())

    try:
        catalog = ET.parse(ROOT / "Catalog.xml").getroot()
    except (OSError, ET.ParseError) as exc:
        print(f"FAIL: Catalog.xml cannot be parsed: {exc}")
        return 1
    check(catalog.tag == "catalog", "Catalog XML root element")
    categories = catalog.findall("category")
    pairs = [(cat, entry) for cat in categories for entry in cat.findall("command")]
    ids = [cat.get("id", "") for cat in categories]
    titles = [entry.get("title", "") for _, entry in pairs]
    title_set = set(titles)
    print(f"Catalog: {len(categories)} categories, {len(pairs)} commands (including hidden)")
    check(bool(categories) and unique([x.casefold() for x in ids]), "Unique, non-empty category IDs")
    check(bool(pairs) and unique([x.casefold() for x in titles]), "Unique, non-empty command titles (case-insensitive CLI lookup)")
    check(all(not_blank(cat.get(attr)) for cat in categories if cat.get("hidden") != "true"
              for attr in ("id", "title", "titlePl", "group", "description", "descriptionPl")),
          "Visible category metadata is complete in English and Polish")

    missing = []
    bad_meta = []
    for cat, entry in pairs:
        title = entry.get("title", "(unnamed)")
        for attr in ("title", "titlePl", "shell"):
            if not not_blank(entry.get(attr)):
                missing.append(f"{cat.get('id')}/{title}: {attr}")
        for tag in ("description", "descriptionPl", "code"):
            if not not_blank(entry.findtext(tag)):
                missing.append(f"{cat.get('id')}/{title}: {tag}")
        if entry.get("risk") not in {"safe", "info", "caution", "danger"}:
            bad_meta.append(f"{title}: risk")
        for attr in ("admin", "launch", "copyonly", "norp"):
            if (attr == "admin" or attr in entry.attrib) and entry.get(attr) not in {"true", "false"}:
                bad_meta.append(f"{title}: {attr}")
        if "param" in entry.attrib:
            for attr in ("param", "paramLabel", "paramLabelPl"):
                if not not_blank(entry.get(attr)):
                    bad_meta.append(f"{title}: {attr}")
    check(not missing, "Command code and bilingual titles/descriptions are complete" + (f": {missing}" if missing else ""))
    check(not bad_meta, "Risk, administrator and other command flags/parameter metadata" + (f": {bad_meta}" if bad_meta else ""))

    refs = {ref for block in catalog.findall(".//block")
            for ref in re.findall(r"\[\[([^\[\]]+)\]\]", block.text or "")}
    check(refs <= title_set, f"{len(refs)} embedded reference links resolve" + (f": {sorted(refs - title_set)}" if refs - title_set else ""))
    check(REQUIRED_COMMANDS <= title_set, "Required dashboard/diagnostic commands exist" +
          (f": {sorted(REQUIRED_COMMANDS - title_set)}" if REQUIRED_COMMANDS - title_set else ""))
    catmap = {cat.get("id"): cat for cat in categories}
    for cid, expected in ORDER.items():
        cat = catmap.get(cid)
        actual = [] if cat is None else [e.get("title") for e in cat.findall("command")[:len(expected)]]
        check(actual == expected, f"{cid}: first command(s) match required ordering")

    check("start" not in catmap and "Performance options" not in title_set and
          "Self-test: long command (changes nothing)" not in title_set, "Deprecated user-facing tools removed")
    check(all(catmap.get("workstation" + os) is not None and
              len(catmap["workstation" + os].findall("command")) == 7 and
              all(e.get("title").startswith("Windows " + os + ": ") for e in catmap["workstation" + os].findall("command"))
              for os in ("10", "11")), "Separated ordered Windows setup lists")
    check(catmap["workstation"].get("group") == "Workstation" and len(catmap["workstation"].findall("command")) == 3,
          "Preview and restore remain available for both sets")
    check({"PC overview (one screen)", "Hardware inventory (what this PC has)", "Activation status"} <=
          {e.get("title") for e in catmap["sysinfo"].findall("command")}, "Inventory and activation moved to System Information")
    check("updates" in catmap and len(catmap["updates"].findall("command")) == 5,
          "Windows Update tools have their own category")

    dash = catalog.find("category[@id='_dashboard']/command[@special='dashboard']/code")
    check(dash is not None, "Hidden dashboard collector exists")
    if dash is not None:
        collector = dash.text or ""
        targets = []
        unresolved = []
        for line in collector.splitlines():
            if re.search(r"\bW\s+(?:'[^']+'|\$[A-Za-z_]\w*)\s", line):
                # Current W calls are each on one line and end with a literal command title.
                match = re.search(r"'((?:''|[^'])*)'\s*(?:}\s*)*$", line)
                title = match.group(1).replace("''", "'") if match else None
                if title in title_set:
                    targets.append(title)
                else:
                    unresolved.append(title or line.strip())
        check(bool(targets) and not unresolved, f"Dashboard warning targets: {len(targets)} occurrences resolve" +
              (f"; missing: {unresolved}" if unresolved else ""))
        check(not re.search(r"(?im)\b(?:Test-Connection|Test-NetConnection|Ping\.Send|ping(?:\.exe)?)\b", collector),
              "Dashboard collector does not start the manual ping test")
        check("Kv 'acpi.temp'" in collector and "Kv 'cpu.temp'" not in collector,
              "ACPI thermal zone is not mislabelled as CPU core telemetry")

    if baseline:
        try:
            with zipfile.ZipFile(baseline) as archive:
                old = ET.fromstring(archive.read("Catalog.xml"))
            old_ids = {c.get("id") for c in old.findall("category")}
            old_pairs = {(c.get("id"), e.get("title")) for c in old.findall("category") for e in c.findall("command")}
            new_pairs = {(c.get("id"), e.get("title")) for c, e in pairs}
            check(old_ids <= set(ids), "Baseline category IDs retained")
            check(old_pairs <= new_pairs, "Baseline command titles and category placements retained")
        except (OSError, KeyError, zipfile.BadZipFile, ET.ParseError) as exc:
            check(False, f"Cannot inspect comparison archive: {exc}")

    check(all((ROOT / filename).is_file() for filename in CS | {"app.manifest", "app.ico", "build.bat", "Catalog.xml"}),
          "All compile and embedded resource inputs exist")
    if not all((ROOT / filename).is_file() for filename in CS | {"app.manifest", "build.bat"}):
        return 1
    source = {filename: (ROOT / filename).read_text(encoding="utf-8-sig") for filename in CS}
    program = source["Program.cs"]
    version = re.search(r'AssemblyVersion\s*\(\s*"(\d+\.\d+\.\d+\.\d+)"\s*\)', program)
    check(bool(version), "AssemblyVersion contains a complete four-component version")
    try:
        identity = ET.parse(ROOT / "app.manifest").getroot().find("{urn:schemas-microsoft-com:asm.v1}assemblyIdentity")
        check(version is not None and identity is not None and identity.get("version") == version.group(1),
              "Manifest and C# assembly version match" + (f" ({version.group(1)})" if version else ""))
    except (OSError, ET.ParseError) as exc:
        check(False, f"Cannot parse app.manifest: {exc}")
    build = (ROOT / "build.bat").read_text(encoding="utf-8-sig")
    verifier = (ROOT / "tasks/verify_windows.ps1").read_text(encoding="utf-8-sig")
    for label, script in (("build.bat", build), ("verify_windows.ps1", verifier)):
        check(CS <= set(re.findall(r"\b[A-Za-z][A-Za-z0-9_]*\.cs\b", script)), f"{label}: all C# inputs listed")
        check(all(flag in script for flag in ("/resource:Catalog.xml,Catalog.xml", "/win32manifest:app.manifest", "/win32icon:app.ico")),
              f"{label}: catalog, manifest and icon embedded")
    check('GetManifestResourceStream("Catalog.xml")' in source["Model.cs"], "Catalog loader matches embedded resource name")

    loc_keys = set(re.findall(r"d\[(" + STRING + r")\]\s*=", source["Loc.cs"]))
    calls = {key for name in ("Program.cs", "Dashboard.cs", "Workspace.cs", "Navigation.cs")
             for key in re.findall(r"Loc\.(?:T|F)\(\s*(" + STRING + r")", source[name])}
    check(calls <= loc_keys, f"{len(calls)} literal UI localization keys covered" +
          (f": {sorted(calls - loc_keys)}" if calls - loc_keys else ""))
    check(re.findall(r'=\s*Page\(Loc\.T\("([^\"]+)"\)\)', program) == ["Tool catalog", "Operations console"],
          "Exactly two workspace tabs: Tool catalog and Operations console")
    check("nav.Nodes.Add(dashboardCategory.Name)" in program and "dashboardNode.Tag = dashboardCategory" in program,
          "Dashboard is a selectable navigation root")
    check("TVS_EX_DOUBLEBUFFER" in source["Workspace.cs"] and "new BufferedTreeView" in program,
          "Navigation uses the buffered tree control")
    info_lines = re.findall(r"info\.Set\(pills,([^\n]*)", program)
    check("entry.Desc" not in source["Workspace.cs"] and bool(info_lines) and all("e.Desc" not in line for line in info_lines)
          and "list.ShowItemToolTips = true" in program and "item.ToolTipText = (e.Desc" in program and "RenderToolDetails(e, undo)" in program,
          "Command list retains hover/code and visible selected-tool details")
    check("class ServiceSessionDialog" not in source["Workspace.cs"] and "CaptureSessionScan" not in source["Diagnostics.cs"],
          "Unused service-session UI and capture removed")
    check(all(any(e.get("title") == name for _, e in pairs) for name in
          ["Device Manager", "Open Windows Update", "Flush DNS cache", "Restart graphics driver",
           "Restart print spooler", "List queued print jobs", "Printer ports (USB, network, IP)"]),
          "Quick access and interpreted-result targets resolve to existing commands")
    # Font fallback uses a measured contrast threshold; the Windows executable tests
    # actual System.Drawing colors for all six themes.
    skin = source["Workspace.cs"]
    check("Color color = e.ColumnIndex == 0 ? Text" in skin and "ReadableText(color, back, Text)" in skin,
          "Generic grid first column and inherited colors cannot fall back to black")
    check("--selftest-colors" in program and "--selftest-colors" in verifier and "Contrast(actual, background) < 4.5" in skin,
          "Theme contrast regression test is called by Windows CI")
    check("MakeLightTheme()" in skin and 'Id = "light"' in skin and "ThemeCaption(this)" in program
          and "DwmSetWindowAttribute" in skin and "PrepareRestart(); // capture the old palette" in program
          and "RecolorConsoleRtf" in skin and "12 live WinForms UI scenarios" in verifier,
          "Light palette, native title bar, session color remapping and 12-scenario QA")
    quick = {"Flush DNS cache", "Restart a network adapter", "Restart print spooler", "Device Manager", "Open Windows Update"}
    check(quick <= title_set and all('"' + t + '"' in source["Dashboard.cs"] for t in quick),
          "Requested Dashboard quick action links resolve without executing repairs")
    restart = next((e for _, e in pairs if e.get("title") == "Restart a network adapter"), None)
    check(restart is not None and restart.get("risk") == "caution" and restart.get("admin") == "true"
          and restart.get("param") == "ADAPTER_INDEX" and "[int]::TryParse" in (restart.findtext("code") or ""),
          "Adapter restart requires administrator, confirmation, and explicit validated index")
    check("--selftest-collector" in program and "--selftest-collector" in verifier and "CommandRunner.RunHidden(entry, 120000" in program,
          "CI includes a read-only extended collector integration probe")
    # All patch-version surfaces agree, while pre-existing 7.3 stays its own artifact.
    ver = version.group(1).split(".") if version else []
    display_ver = ".".join(ver[:4 if int(ver[3]) else 3 if int(ver[2]) else 2]) if len(ver) == 4 else ""
    if display_ver:
        changelog = (ROOT / "CHANGELOG.md").read_text(encoding="utf-8-sig")
        changelog_txt = (ROOT / "CHANGELOG.txt").read_text(encoding="utf-8-sig")
        app_heads = catalog.findall("category[@id='changelog']/reference")
        check(changelog.split("## ")[1].splitlines()[0] == display_ver and changelog_txt.startswith("TOOLS " + display_ver)
              and all(h.find("block[@kind='heading']").text == display_ver for h in app_heads),
              "Patch version agrees across both changelogs and embedded EN/PL headings")
    check(all((ROOT / "tasks" / n).is_file() and n in verifier for n in ("test_workstation.ps1", "test_readonly.ps1", "test_backup.ps1", "UiSmoke.cs")),
          "CI includes in-memory workstation, backup/network fixtures, allowlisted read-only and actual WinForms test harnesses")
    print(f"Static checks: {len(errors)} failure(s). C# compilation, PowerShell parsing and runtime verification are separate Windows checks.")
    return int(bool(errors))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline-zip", type=Path, help="Optional previous source ZIP to detect removed or moved commands.")
    args = parser.parse_args()
    sys.exit(verify(args.baseline_zip))
