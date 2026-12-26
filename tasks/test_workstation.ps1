# In-memory Workstation Step 2 and restore contract tests (Windows PowerShell 5.1).
# The real command scripts are parsed and run with registry, files, shell and native
# effects intercepted. No real workstation, process, wallpaper, UI or registry change.
$ErrorActionPreference = 'Stop'
if ('ToolsWallpaper' -as [type]) { throw 'Wallpaper test stub would conflict with an existing type.' }
Microsoft.PowerShell.Utility\Add-Type -TypeDefinition @'
public class ToolsWallpaper {
    public static bool Result = true;
    public static int Calls;
    public static bool SystemParametersInfo(int action, int param, string path, int flags) {
        Calls++; return Result;
    }
}
'@ -ErrorAction Stop

# Catalog read happens before shadowing file operations.
[xml]$catalog = Get-Content -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'Catalog.xml') -Raw -Encoding UTF8
$codes = @{}
foreach ($title in @('Windows 11: 2. User settings (signed-in user)','Windows 10: 2. User settings (signed-in user)','Restore user settings')) {
    $codes[$title] = @($catalog.SelectNodes('/catalog/category/command') | Where-Object { $_.GetAttribute('title') -ceq $title })[0].SelectSingleNode('code').InnerText
}

function Assert([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw ('Workstation mock assertion: ' + $Message) }
}
function Tr([string]$en,[string]$pl) { if ($script:language -eq 'pl') { $pl } else { $en } }
function Reset-Mock {
    $script:registry = @{}; $script:files = @{}; $script:dirs = @{}
    $script:buildNumber = 22631; $script:productType = 1
    $script:activeUser = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $script:failRead = $false; $script:failWrite = $false; $script:failRemove = $false
    $script:skipWrite = ''; $script:mutations = 0; $script:shellStopped = 0; $script:shellStarted = 0
    $script:shellAlive = $true; $script:otherShellAlive = $true
    $script:profile = Join-Path $env:LOCALAPPDATA 'ToolsSetupBackup'
    $script:backup = Join-Path $script:profile 'user.json'
    $script:wallpaper = Join-Path $env:SystemRoot 'Web\Wallpaper\Windows\img19.jpg'
    $script:files[$script:wallpaper] = 'mock wallpaper file'
    [ToolsWallpaper]::Calls = 0; [ToolsWallpaper]::Result = $true
    $script:theme = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    $script:advanced = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
    $script:desktop = 'HKCU:\Control Panel\Desktop'
    $script:start = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Start'
    $script:search = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search'
    $script:people = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\People'
    $script:feeds = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Feeds'
    # Existing values, absent values, absent keys; original types include a string and a DWORD.
    Put $script:theme 'AppsUseLightTheme' 1 'DWord'
    Put $script:theme 'SystemUsesLightTheme' 1 'DWord'
    Put $script:desktop 'Wallpaper' 'C:\mock\original.jpg' 'String'
    Put $script:advanced 'LaunchTo' 2 'DWord'
    Put $script:advanced 'TaskbarDa' 1 'DWord'
    Put $script:start 'ShowRecentList' 1 'DWord'
    Put $script:search 'SearchboxTaskbarMode' 2 'DWord'
    $script:mutations = 0
}
function Put([string]$Path,[string]$Name,$Value,[string]$Kind) {
    if (-not $script:registry.ContainsKey($Path)) { $script:registry[$Path] = @{} }
    $script:registry[$Path][$Name] = @{ Value = $Value; Kind = $Kind }
}
function Find-Value([string]$Path,[string]$Name) {
    if ($script:registry.ContainsKey($Path) -and $script:registry[$Path].ContainsKey($Name)) { return $script:registry[$Path][$Name].Value }
    return $null
}
function Registry-State {
    # Ignore empty keys, which the app intentionally does not delete. Assert exact value and kind.
    $entries = @(foreach ($path in @($script:registry.Keys | Sort-Object)) {
        foreach ($name in @($script:registry[$path].Keys | Sort-Object)) {
            [pscustomobject]@{ Path=$path; Name=$name; Kind=$script:registry[$path][$name].Kind; Value=$script:registry[$path][$name].Value }
        }
    })
    ConvertTo-Json -InputObject $entries -Depth 6 -Compress
}
function Assert-MockRegistryPath([string]$Path) {
    if ($Path -notin $script:theme,$script:advanced,$script:desktop,$script:start,$script:search,$script:people,$script:feeds) {
        throw 'Blocked a registry path outside the mock allowlist.'
    }
}
function Assert-MockBackupPath([string]$Path) {
    if ($Path -ne $script:backup -and $Path -notlike ($script:backup + '.*.tmp')) { throw 'Blocked a file operation outside the in-memory backup path.' }
}

# Effectful commands are shadowed in this script scope. The allowlist below also
# rejects new/unreviewed commands in the production script before it is evaluated.
function Get-CimInstance {
    [CmdletBinding()]param([Parameter(Position=0)][string]$ClassName)
    switch ($ClassName) {
        'Win32_OperatingSystem' { [pscustomobject]@{BuildNumber=[string]$script:buildNumber; ProductType=$script:productType} }
        'Win32_ComputerSystem' { [pscustomobject]@{UserName=$script:activeUser} }
        default { throw 'Unapproved mocked CIM class.' }
    }
}
function Test-Path {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Path)
    if (-not $LiteralPath) { $LiteralPath=$Path }
    return ($script:registry.ContainsKey($LiteralPath) -or $script:files.ContainsKey($LiteralPath) -or $script:dirs.ContainsKey($LiteralPath))
}
function Get-Item {
    [CmdletBinding()]param([string]$LiteralPath)
    Assert-MockRegistryPath $LiteralPath
    if ($script:failRead) { throw 'Simulated denied registry read.' }
    if (-not $script:registry.ContainsKey($LiteralPath)) { throw 'Mock registry key not present.' }
    $key = [pscustomobject]@{ Items=$script:registry[$LiteralPath] }
    $key | Add-Member ScriptMethod GetValueNames { @($this.Items.Keys) }
    $key | Add-Member ScriptMethod GetValue { param($Name,$Default,$Options) if ($this.Items.ContainsKey($Name)) { $this.Items[$Name].Value } else { $Default } }
    $key | Add-Member ScriptMethod GetValueKind { param($Name) $this.Items[$Name].Kind }
    $key
}
function New-Item {
    [CmdletBinding()]param([string]$Path,[string]$ItemType,[switch]$Force)
    if ($Path -eq $script:profile -and $ItemType -eq 'Directory') { $script:dirs[$Path] = $true; return }
    Assert-MockRegistryPath $Path
    if (-not $script:registry.ContainsKey($Path)) { $script:registry[$Path] = @{} }
}
function New-ItemProperty {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Name,$Value,[string]$PropertyType,[switch]$Force)
    Assert-MockRegistryPath $LiteralPath
    $script:mutations++
    if ($Name -ne $script:skipWrite) { Put $LiteralPath $Name $Value $PropertyType }
}
function Set-ItemProperty {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Name,$Value)
    Assert-MockRegistryPath $LiteralPath
    $script:mutations++
    $kind = 'String'
    if ($script:registry[$LiteralPath].ContainsKey($Name)) { $kind = $script:registry[$LiteralPath][$Name].Kind }
    Put $LiteralPath $Name $Value $kind
}
function Get-ItemProperty {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Name)
    Assert-MockRegistryPath $LiteralPath
    if (-not $script:registry.ContainsKey($LiteralPath) -or -not $script:registry[$LiteralPath].ContainsKey($Name)) {
        if ($ErrorActionPreference -eq 'SilentlyContinue') { return }
        throw 'Mock property not present.'
    }
    $result = @{}; $result[$Name] = $script:registry[$LiteralPath][$Name].Value
    [pscustomobject]$result
}
function Remove-ItemProperty {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Name)
    Assert-MockRegistryPath $LiteralPath
    if ($script:failRemove) { throw 'Simulated denied registry value removal.' }
    $script:mutations++
    $script:registry[$LiteralPath].Remove($Name)
}
function Set-Content {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Encoding,[Parameter(ValueFromPipeline=$true)][string]$Value)
    process {
        Assert-MockBackupPath $LiteralPath
        if ($script:failWrite) { throw 'Simulated backup write failure.' }
        $script:files[$LiteralPath] = $Value
    }
}
function Get-Content {
    [CmdletBinding()]param([string]$LiteralPath,[switch]$Raw)
    Assert-MockBackupPath $LiteralPath
    if (-not $script:files.ContainsKey($LiteralPath)) { throw 'Mock file missing.' }
    $script:files[$LiteralPath]
}
function Move-Item {
    [CmdletBinding()]param([string]$LiteralPath,[string]$Destination)
    Assert-MockBackupPath $LiteralPath; Assert-MockBackupPath $Destination
    if (-not $script:files.ContainsKey($LiteralPath) -or $script:files.ContainsKey($Destination)) { throw 'Mock atomic backup publish failed.' }
    $script:files[$Destination] = $script:files[$LiteralPath]
    $script:files.Remove($LiteralPath)
}
function Remove-Item {
    [CmdletBinding()]param([string]$LiteralPath,[switch]$Force)
    Assert-MockBackupPath $LiteralPath
    $script:files.Remove($LiteralPath)
}
function Get-Process {
    [CmdletBinding()]param([string]$Name,[int]$Id)
    if ($Id -eq $PID) { [pscustomobject]@{SessionId=1;Id=$PID}; return }
    if ($Name -ne 'explorer') { throw 'Unexpected mocked process.' }
    if ($script:shellAlive) { [pscustomobject]@{SessionId=1;Id=101} }
    if ($script:otherShellAlive) { [pscustomobject]@{SessionId=2;Id=102} }
}
function Stop-Process {
    [CmdletBinding()]param([object[]]$InputObject,[switch]$Force)
    foreach ($process in $InputObject) {
        if ($process.SessionId -ne 1 -or $process.Id -ne 101) { throw 'Attempted to stop another process/session.' }
        $script:shellAlive=$false; $script:shellStopped++
    }
}
function Start-Process {
    [CmdletBinding()]param([Parameter(Position=0)][string]$FilePath)
    if ($FilePath -ne 'explorer.exe') { throw 'Blocked a process outside the mock shell restart.' }
    $script:shellAlive=$true; $script:shellStarted++
}
function Start-Sleep { [CmdletBinding()]param([int]$Seconds,[int]$Milliseconds) }
function Add-Type { [CmdletBinding()]param([string]$TypeDefinition,[string[]]$AssemblyName) throw 'Blocked real type loading/UI automation in the mock.' }
function reg.exe { $global:LASTEXITCODE=1; throw 'Blocked native registry command in the mock.' }

$allowed = @('Tr','Get-CimInstance','Join-Path','New-Item','Out-Null','Test-Path','Get-Item','New-ItemProperty','Remove-ItemProperty','Get-ItemProperty','Set-ItemProperty','Set-Content','Get-Content','ConvertTo-Json','ConvertFrom-Json','Move-Item','Remove-Item','Get-Date','New-Object','Where-Object','Select-Object','ForEach-Object','Start-Sleep','Start-Process','Stop-Process','Get-Process','Add-Type','reg.exe','Get-RegSnap','Get-UserSpecs','Read-UserBackup','Set-Dword','Restore-RegSnap','Step','Restart-Explorer','Set-WidgetsOff','Get-WidgetsValue','Set-WidgetsOffViaSettings')
$staticAllowed = @('[Security.Principal.WindowsIdentity]::GetCurrent()','[Guid]::NewGuid()','[Environment]::ExpandEnvironmentVariables([string]$original.Value)')
function Safe-Code([string]$Source) {
    $tokens=$null; $errors=$null
    $ast=[System.Management.Automation.Language.Parser]::ParseInput($Source,[ref]$tokens,[ref]$errors)
    Assert ($errors.Count -eq 0) 'production script must parse'
    # UI automation cannot run in headless tests. Replace only this named fallback's
    # entire definition with a failing mock; all normal registry/setup logic remains.
    $ui = @($ast.FindAll({param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Set-WidgetsOffViaSettings'},$true))
    if ($ui.Count -gt 1) { throw 'Multiple UI fallback definitions.' }
    if ($ui.Count -eq 1) {
        $x=$ui[0].Extent
        $Source=$Source.Substring(0,$x.StartOffset)+"function Set-WidgetsOffViaSettings { throw 'UI fallback is disabled in this test.' }"+$Source.Substring($x.EndOffset)
        $ast=[System.Management.Automation.Language.Parser]::ParseInput($Source,[ref]$tokens,[ref]$errors)
        Assert ($errors.Count -eq 0) 'mock UI substitution must parse'
    }
    foreach ($call in $ast.FindAll({param($n) $n -is [System.Management.Automation.Language.CommandAst]},$true)) {
        $name=$call.GetCommandName()
        if (-not $name) { Assert ($call.Extent.Text -eq '& $Body') 'unknown dynamic invocation'; continue }
        Assert ($name -cin $allowed) ('unreviewed command: '+$name)
        if ($name -eq 'New-Object') { Assert ($call.Extent.Text -eq 'New-Object System.Collections.Generic.List[string]') 'unreviewed object creation' }
    }
    foreach ($call in $ast.FindAll({param($n) $n -is [System.Management.Automation.Language.InvokeMemberExpressionAst] -and $n.Static},$true)) {
        Assert (($call.Extent.Text -cin $staticAllowed) -or ($call.Expression.Extent.Text -eq '[ToolsWallpaper]' -and $call.Member.Value -eq 'SystemParametersInfo')) ('unreviewed static invocation: '+$call.Extent.Text)
    }
    return $Source
}
# Ensure mocked commands cannot resolve to the OS commands, even when running elevated.
foreach ($name in @('Get-CimInstance','Get-Item','Test-Path','Get-ItemProperty','New-Item','New-ItemProperty','Remove-ItemProperty','Set-ItemProperty','Set-Content','Get-Content','Move-Item','Remove-Item','Get-Process','Stop-Process','Start-Process','Start-Sleep','Add-Type','reg.exe')) {
    Assert ((Get-Command $name -ErrorAction Stop).CommandType -eq 'Function') ('mock not active: '+$name)
}
foreach ($title in @($codes.Keys)) { $codes[$title] = Safe-Code $codes[$title] }
function Run-Mocked([string]$Title) {
    # Match the runner's error semantics: only terminating failures reach its top-level catch.
    $ErrorActionPreference='Continue'; $global:LASTEXITCODE=0
    try {
        $output = @(& ([ScriptBlock]::Create($codes[$Title])))
        [pscustomobject]@{Exit=$global:LASTEXITCODE; Output=($output -join "`n")}
    } catch { [pscustomobject]@{Exit=1; Output=$_.Exception.Message} }
}
function Assert-Blocked($result,[string]$before,[string]$case,[bool]$expectNoBackup=$true) {
    Assert ($result.Exit -eq 1) ($case+' should fail')
    Assert ((Registry-State) -ceq $before) ($case+' mutated registry')
    Assert ($script:mutations -eq 0 -and $script:shellStopped -eq 0 -and [ToolsWallpaper]::Calls -eq 0) ($case+' invoked an effect')
    if ($expectNoBackup) { Assert (-not $script:files.ContainsKey($script:backup)) ($case+' created backup') }
}
foreach ($language in @('en','pl')) {
    $script:language=$language
    foreach ($version in @('10','11')) {
        $title='Windows '+$version+': 2. User settings (signed-in user)'
        $restore='Restore user settings'
        Reset-Mock
        if ($version -eq '10') { $script:buildNumber=19045 }
        $before=Registry-State
        $result=Run-Mocked $title
        Assert ($result.Exit -eq 0) ($version+' '+$script:language+' apply: '+$result.Output)
        if ($script:language -eq 'pl') { Assert ($result.Output -match 'Wszystkie kroki użytkownika zakończone') 'Polish output' }
        else { Assert ($result.Output -match 'All user steps finished') 'English output' }
        Assert ((Find-Value $script:theme 'AppsUseLightTheme') -eq 0 -and (Find-Value $script:theme 'SystemUsesLightTheme') -eq 0) 'both theme values set'
        Assert ((Find-Value $script:desktop 'Wallpaper') -eq $script:wallpaper) 'wallpaper mock set'
        Assert ((Find-Value $script:advanced 'LaunchTo') -eq 1 -and (Find-Value $script:advanced 'ShowTaskViewButton') -eq 0 -and (Find-Value $script:advanced 'Start_TrackDocs') -eq 0 -and (Find-Value $script:search 'SearchboxTaskbarMode') -eq 0) 'common settings'
        if ($version -eq '11') {
            Assert ((Find-Value $script:advanced 'UseCompactMode') -eq 1 -and (Find-Value $script:advanced 'TaskbarDa') -eq 0 -and (Find-Value $script:start 'ShowRecentList') -eq 0 -and (Find-Value $script:start 'AllAppsViewMode') -eq 2) 'Win11 settings'
            Assert ($null -eq (Find-Value $script:feeds 'ShellFeedsTaskbarViewMode')) 'Win10-only values not set'
        } else {
            Assert ((Find-Value $script:feeds 'ShellFeedsTaskbarViewMode') -eq 2 -and (Find-Value $script:people 'PeopleBand') -eq 0 -and (Find-Value $script:advanced 'ShowCortanaButton') -eq 0) 'Win10 settings'
            Assert ($null -eq (Find-Value $script:advanced 'UseCompactMode')) 'Win11-only values not set'
        }
        Assert ($script:shellStopped -eq 1 -and $script:shellStarted -eq 1 -and $script:otherShellAlive -and [ToolsWallpaper]::Calls -eq 1) 'only mock current shell restarted, wallpaper stub called'
        Assert ($script:files.ContainsKey($script:backup)) 'first backup published'
        $saved=$script:files[$script:backup]
        $obj=$saved | ConvertFrom-Json
        Assert (@($obj.Registry).Count -eq 14) 'complete shared snapshot'
        $result=Run-Mocked $title
        Assert ($result.Exit -eq 0 -and $script:files[$script:backup] -ceq $saved) 'repeat setup retains original backup'
        $result=Run-Mocked $restore
        Assert ($result.Exit -eq 0) ('restore: '+$result.Output)
        Assert ((Registry-State) -ceq $before) 'restore exact value and kind, removes originally absent values'
        Assert ($script:files[$script:backup] -ceq $saved) 'restore retains original backup'
        # Old valid backups have no Profile property; remain compatible.
        $obj.PSObject.Properties.Remove('Profile')
        $script:files[$script:backup]=$obj | ConvertTo-Json -Depth 6
        $result=Run-Mocked $restore
        Assert ($result.Exit -eq 0 -and (Registry-State) -ceq $before) 'restore legacy backup'
        # Refusal paths: no effects and no backup published.
        Reset-Mock; $script:buildNumber=if ($version -eq '10') {22631} else {19045}; $before=Registry-State
        Assert-Blocked (Run-Mocked $title) $before 'wrong Windows version'
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $script:productType=3; $before=Registry-State
        Assert-Blocked (Run-Mocked $title) $before 'server OS'
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $script:activeUser='MOCK\OtherUser'; $before=Registry-State
        Assert-Blocked (Run-Mocked $title) $before 'wrong active account'
        $script:activeUser=''; Assert-Blocked (Run-Mocked $title) $before 'active account unknown'
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $script:failRead=$true; $before=Registry-State
        Assert-Blocked (Run-Mocked $title) $before 'snapshot read failure'
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $script:failWrite=$true; $before=Registry-State
        Assert-Blocked (Run-Mocked $title) $before 'backup write failure'
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $script:files[$script:backup]='{}'; $before=Registry-State
        Assert-Blocked (Run-Mocked $title) $before 'invalid pre-existing backup' $false
        Assert-Blocked (Run-Mocked $restore) $before 'invalid restore backup' $false
        if ($version -eq '11') {
            # No real reg.exe or UIAutomation fallback may run when a registry write fails.
            Reset-Mock; $script:skipWrite='TaskbarDa'
            $result=Run-Mocked $title
            Assert ($result.Exit -eq 1 -and $script:files.ContainsKey($script:backup)) 'Widgets fallback failure must not report success'
        }
        # Simulate one setter silently failing: verification must report nonzero.
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $script:skipWrite='AppsUseLightTheme'
        $result=Run-Mocked $title
        Assert ($result.Exit -eq 1 -and $script:files.ContainsKey($script:backup)) 'verification failure must not report success'
        # Simulate a restore removal failure (originally absent value).
        Reset-Mock; if ($version -eq '10') {$script:buildNumber=19045}; $null=Run-Mocked $title; $script:failRemove=$true
        $result=Run-Mocked $restore
        Assert ($result.Exit -eq 1) 'restore removal failure must not report success'
        Write-Host ('PASS: Workstation user setup '+$version+' / '+$script:language+': mock apply, first backup, restore, refusals and failure paths (no real changes).')
    }
}
