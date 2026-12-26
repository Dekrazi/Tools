# Invoke only these specifically reviewed, non-elevated, local read-only commands in
# the isolated CI VM. Output is confined to the verification work folder and never
# printed/uploaded; do not broaden this allowlist to all "safe" catalog commands.
param([Parameter(Mandatory=$true)][string]$Exe,[Parameter(Mandatory=$true)][string]$Work)
$ErrorActionPreference = 'Stop'
$commands = @('PC overview (one screen)', 'Hardware inventory (what this PC has)', 'Full CPU information',
    'RAM modules and configured speed', 'Devices with errors', 'Last 20 system errors', 'IP / gateway / DNS details')
$i = 0
foreach ($lang in @('en','pl')) {
    foreach ($title in $commands) {
        $i++
        $output = Join-Path $Work "readonly-$i.txt"
        $argLine = '--run "' + $title + '" --lang ' + $lang + ' --out "' + $output + '"'
        $proc = Start-Process -FilePath $Exe -ArgumentList $argLine -PassThru
        try {
            if (-not $proc.WaitForExit(30000)) { $proc.Kill(); throw "Read-only command timed out: $title ($lang)" }
            if ($proc.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $output -PathType Leaf)) { throw "Read-only command failed: $title ($lang), exit $($proc.ExitCode)" }
            if ((Get-Item -LiteralPath $output).Length -lt 4) { throw "Empty read-only command result: $title ($lang)" }
        } finally {
            $proc.Dispose()
            Remove-Item -LiteralPath $output -Force -ErrorAction SilentlyContinue
        }
    }
}
# Invalid invocation cases must be rejected before executing the catalog command.
foreach ($case in @(@{ Title='__QA_NoSuchCommand_7_3_1__'; Code=2 }, @{ Title='Restart a network adapter'; Code=4 })) {
    $output = Join-Path $Work 'rejected.txt'
    $proc = Start-Process -FilePath $Exe -ArgumentList ('--run "' + $case.Title + '" --out "' + $output + '"') -PassThru
    try {
        if (-not $proc.WaitForExit(10000)) { $proc.Kill(); throw 'Invalid invocation timed out' }
        if ($proc.ExitCode -ne $case.Code) { throw "Invalid invocation unexpectedly returned $($proc.ExitCode)" }
    } finally { $proc.Dispose(); Remove-Item -LiteralPath $output -Force -ErrorAction SilentlyContinue }
}
Write-Host "PASS: $i allowlisted local read-only CLI invocations (EN/PL), invalid command and missing parameter rejected."
