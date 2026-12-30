# Windows PowerShell 5.1 verification: parse commands, compile, and list the embedded
# catalog. Executes only designated read-only self-tests on the CI machine, never customer hardware or repair commands; does not contact
# network targets. Temporary files are cleaned; only an explicitly requested artifact
# directory receives the verified portable executable.
param([string]$ArtifactDirectory)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($ArtifactDirectory) {
    $ArtifactDirectory = [IO.Path]::GetFullPath([IO.Path]::Combine((Get-Location).ProviderPath, $ArtifactDirectory))
}
$work = Join-Path ([IO.Path]::GetTempPath()) ('ToolsVerify-' + [Guid]::NewGuid().ToString('N'))
[void](New-Item -Path $work -ItemType Directory)
Push-Location $root
try {
    # Match the app's CLI runnable predicate and the Model.cs XML loader, including
    # hidden entries. A command with a param attribute receives a CLI suffix.
    [xml]$catalog = Get-Content -LiteralPath 'Catalog.xml' -Raw -Encoding UTF8
    $commands = @($catalog.SelectNodes('/catalog/category/command'))
    $runnable = @($commands | Where-Object {
        $_.GetAttribute('launch') -cne 'true' -and $_.GetAttribute('copyonly') -cne 'true' -and
        $_.GetAttribute('shell') -cnotin 'Reference','Shortcut'
    })
    $parseFailures = @()
    foreach ($entry in $runnable) {
        $tokens = $null; $errors = $null
        [void][System.Management.Automation.Language.Parser]::ParseInput($entry.SelectSingleNode('code').InnerText, [ref]$tokens, [ref]$errors)
        foreach ($err in $errors) {
            $parseFailures += ('{0}: line {1}: {2}' -f $entry.GetAttribute('title'), $err.Extent.StartLineNumber, $err.Message)
        }
    }
    if ($parseFailures.Count) { $parseFailures | Write-Host; throw 'PowerShell syntax validation failed.' }
    Write-Host ("PASS: parsed {0} executable command scripts in PowerShell {1}." -f $runnable.Count, $PSVersionTable.PSVersion)
    & (Join-Path $PSScriptRoot 'test_workstation.ps1')
    & (Join-Path $PSScriptRoot 'test_backup.ps1')

    $source = Get-Content -LiteralPath 'Program.cs' -Raw -Encoding UTF8
    $match = [regex]::Match($source, 'AssemblyVersion\s*\(\s*"(\d+\.\d+\.\d+\.\d+)"\s*\)')
    if (-not $match.Success) { throw 'Cannot find AssemblyVersion in Program.cs.' }
    $expectedVersion = [version]$match.Groups[1].Value
    $displayVersion = $expectedVersion.ToString($(if ($expectedVersion.Revision -gt 0) { 4 } elseif ($expectedVersion.Build -gt 0) { 3 } else { 2 }))
    $exe = Join-Path $work ('PCRepairToolkit_' + $displayVersion + '.exe')
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    if (-not (Test-Path -LiteralPath $csc)) { throw 'Windows .NET Framework compiler not found.' }
    # Same inputs/options as build.bat, with warnings promoted to errors for CI.
    $compilerArgs = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/warn:3','/warnaserror+','/codepage:65001',
        "/out:$exe",'/win32manifest:app.manifest','/win32icon:app.ico','/resource:Catalog.xml,Catalog.xml',
        '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xml.dll','/r:System.Xml.Linq.dll',
        'Program.cs','Model.cs','Loc.cs','Runner.cs','Workspace.cs','Navigation.cs','Dashboard.cs','Icons.cs','Diagnostics.cs','GuidedDiagnostics.cs')
    & $csc @compilerArgs
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'C# compile failed.' }
    $version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version
    if ($version -ne $expectedVersion) { throw "Unexpected assembly version: $version; expected $expectedVersion." }
    Write-Host "PASS: compiled with warnings as errors; assembly version $version."

    $expected = @(foreach ($entry in $runnable) {
        $row = $entry.GetAttribute('title')
        if ($entry.GetAttribute('admin') -ceq 'true') { $row += '   [admin]' }
        if ($entry.HasAttribute('param')) { $row += '   [takes --param]' }
        $row
    })
    $output = Join-Path $work 'catalog.txt'
    $proc = Start-Process -FilePath $exe -ArgumentList ('--list --out "' + $output + '"') -PassThru
    try {
        if (-not $proc.WaitForExit(30000)) { $proc.Kill(); $proc.WaitForExit(); throw 'CLI catalog smoke test timed out.' }
        if ($proc.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $output -PathType Leaf)) { throw 'CLI catalog smoke test failed.' }
    } finally { $proc.Dispose() }
    $rows = @(Get-Content -LiteralPath $output -Encoding UTF8)
    if ($rows.Count -ne $expected.Count) { throw "Unexpected CLI count: $($rows.Count); expected $($expected.Count)." }
    for ($i = 0; $i -lt $expected.Count; $i++) {
        if ($rows[$i] -cne $expected[$i]) { throw "CLI listing differs from Catalog.xml at row $($i + 1)." }
    }
    if (-not ($rows -ccontains 'Dashboard data') -or -not ($rows -ccontains 'Latency and packet loss test (gateway and internet)')) {
        throw 'Missing required embedded catalog entries.'
    }
    Write-Host "PASS: exact embedded catalog CLI listing ($($rows.Count) runnable entries, ordering and flags)."

    $diag = Start-Process -FilePath $exe -ArgumentList '--selftest-diagnostics' -PassThru
    try {
        if (-not $diag.WaitForExit(30000)) { $diag.Kill(); throw 'Diagnostic self-test timed out.' }
        if ($diag.ExitCode -ne 0) { throw "Diagnostic self-test failed: $($diag.ExitCode)" }
    } finally { $diag.Dispose() }
    Write-Host 'PASS: synthetic diagnostic rules, follow-up links and Workstation step 2 command length in EN/PL.'
    $guides = Start-Process -FilePath $exe -ArgumentList '--selftest-guides' -PassThru
    try {
        if (-not $guides.WaitForExit(30000)) { $guides.Kill(); throw 'Guided diagnostics self-test timed out.' }
        if ($guides.ExitCode -ne 0) { throw "Guided diagnostics self-test failed: $($guides.ExitCode)" }
    } finally { $guides.Dispose() }
    Write-Host 'PASS: guided symptom paths, read-only catalog targets, branch termination and outcomes.'
    $colors = Start-Process -FilePath $exe -ArgumentList '--selftest-colors' -PassThru
    try {
        if (-not $colors.WaitForExit(30000)) { $colors.Kill(); throw 'Theme contrast self-test timed out.' }
        if ($colors.ExitCode -ne 0) { throw "Theme contrast self-test failed: $($colors.ExitCode)" }
    } finally { $colors.Dispose() }
    Write-Host 'PASS: five theme palettes, inherited black text fallback and semantic color contrast (4.5:1 minimum).'
    $collector = Start-Process -FilePath $exe -ArgumentList '--selftest-collector' -PassThru
    try {
        if (-not $collector.WaitForExit(260000)) { $collector.Kill(); throw 'Read-only collector integration test timed out.' }
        if ($collector.ExitCode -ne 0) { throw "Read-only collector integration test failed: $($collector.ExitCode)" }
    } finally { $collector.Dispose() }
    Write-Host 'PASS: actual read-only extended collector on the Windows test host (EN/PL), coverage with explicit reasons (no sensitive output).'
    & (Join-Path $PSScriptRoot 'test_readonly.ps1') -Exe $exe -Work $work

    # Compile a test-only harness against the actual portable assembly, not against copies
    # of the app sources. It creates forms and uses synthetic evidence only.
    $ui = Join-Path $work 'UiSmoke.exe'
    $uiSource = Join-Path $work 'UiSmoke.cs'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'UiSmoke.cs') -Destination $uiSource -Force
    if (-not (Test-Path -LiteralPath $uiSource -PathType Leaf)) { throw 'WinForms QA harness source missing.' }
    $uiArgs = @('/nologo','/target:exe','/platform:anycpu','/warn:3','/warnaserror+','/codepage:65001',
        "/out:$ui","/r:$exe",'/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',$uiSource)
    Push-Location $work
    try { & $csc @uiArgs; if ($LASTEXITCODE -ne 0) { throw 'WinForms QA harness compilation failed.' } }
    finally { Pop-Location }
    # UiSmoke is a console executable. Invoke it synchronously so PowerShell records
    # the native exit status rather than relying on Start-Process's redirected handle.
    # Native stderr is useful evidence, not a PowerShell terminating error.
    # Preserve the actual process exit code and print both streams before failing.
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $uiLog = @(& $ui 2>&1)
        $uiExit = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $previousPreference }
    $uiLog | ForEach-Object { Write-Host ([string]$_) }
    if ($uiExit -ne 0) { throw "WinForms smoke test failed: $uiExit" }
    if (@($uiLog | Where-Object { $_ -match '^PASS: actual WinForms scenario ' }).Count -ne 12 -or
        -not ($uiLog -contains 'PASS: 12 live WinForms UI scenarios and safe console execution/cancel.')) {
        throw 'WinForms smoke test did not report all twelve scenarios.'
    }
    Write-Host 'PASS: actual WinForms controls on the Windows test host with fixture data, two languages, six themes, safe console and cancellation.'


    if ($ArtifactDirectory) {
        [void](New-Item -ItemType Directory -Path $ArtifactDirectory -Force)
        $artifact = Join-Path $ArtifactDirectory (Split-Path -Leaf $exe)
        Copy-Item -LiteralPath $exe -Destination $artifact -Force
        Write-Host "Verified executable: $artifact"
        Write-Host ("EXE SHA256: " + (Get-FileHash -LiteralPath $artifact -Algorithm SHA256).Hash)
        if ($env:GITHUB_SHA) { Write-Host ("Built source commit: " + $env:GITHUB_SHA) }
    }
    Write-Host 'Manual Windows UI and telemetry tests are still required (see tasks/todo.md).'
} finally {
    Pop-Location
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
