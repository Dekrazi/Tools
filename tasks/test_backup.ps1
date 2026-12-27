# Windows PowerShell 5.1: safe tests of the embedded backup and network discovery scripts.
# Only generated fixture data in a new temporary directory is copied. Network providers
# and Ping are mocked: no actual network probes are sent. The fixture is removed afterward.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
[xml]$x=[IO.File]::ReadAllText((Join-Path $root 'Catalog.xml'))
$backupCode=$x.SelectSingleNode('/catalog/category/command[@title="Back up selected files and folders"]').SelectSingleNode('code').InnerText
$scanCode=$x.SelectSingleNode('/catalog/category/command[@title="Find devices on the local network"]').SelectSingleNode('code').InnerText
function Run-Script([string]$code,[string[]]$replies,[string]$language='en') {
    $script = '$ErrorActionPreference="Continue"; $ProgressPreference="SilentlyContinue"; $global:LASTEXITCODE=0; $global:ToolsLang="' + $language + '"; function Tr([string]$en,[string]$pl){if($global:ToolsLang -eq "pl"){$pl}else{$en}}; [Console]::OutputEncoding=New-Object System.Text.UTF8Encoding($false); [Console]::InputEncoding=New-Object System.Text.UTF8Encoding($false); try { & {' + "`r`n" + $code + "`r`n" + '} | Out-String -Width 250 -Stream; if($global:LASTEXITCODE -ne 0){exit $global:LASTEXITCODE}}catch{[Console]::Error.WriteLine($_.Exception.Message); exit 1}'
    $encoded=[Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($script))
    $psi=New-Object Diagnostics.ProcessStartInfo
    $psi.FileName=Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
    $psi.Arguments='-NoLogo -NoProfile -OutputFormat Text -EncodedCommand '+$encoded
    $psi.UseShellExecute=$false; $psi.CreateNoWindow=$true
    $psi.RedirectStandardOutput=$true; $psi.RedirectStandardError=$true; $psi.RedirectStandardInput=$true
    $psi.StandardOutputEncoding=[Text.Encoding]::UTF8; $psi.StandardErrorEncoding=[Text.Encoding]::UTF8
    $p=[Diagnostics.Process]::Start($psi)
    try {
      $stdout=$p.StandardOutput.ReadToEndAsync()
      $stderr=$p.StandardError.ReadToEndAsync()
      foreach($line in $replies) {
        # The real Tools runner sends UTF-8 bytes (not the process' OEM-codepage input writer).
        $bytes=[Text.Encoding]::UTF8.GetBytes($line+[Environment]::NewLine)
        $p.StandardInput.BaseStream.Write($bytes,0,$bytes.Length)
        $p.StandardInput.BaseStream.Flush()
      }
      $p.StandardInput.Close()
      if(-not $p.WaitForExit(30000)){$p.Kill(); throw 'Catalog test timed out'}
      [pscustomobject]@{Exit=$p.ExitCode;Out=$stdout.Result;Err=$stderr.Result}
    } finally {$p.Dispose()}
}
$fixtureParent=[IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$fixture=[IO.Path]::GetFullPath((Join-Path $fixtureParent ('ToolsCatalogTest-'+[guid]::NewGuid().ToString('N'))))
if (-not $fixture.StartsWith(($fixtureParent.TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) {throw 'Bad fixture path'}
if (Test-Path -LiteralPath $fixture) {throw 'Fixture already exists'}
[void][IO.Directory]::CreateDirectory($fixture)
try {
  $src=Join-Path $fixture 'źródło'
  $dest=Join-Path $fixture 'cel-東京'
  $second=Join-Path $fixture 'single-Łódź.txt'
  [void][IO.Directory]::CreateDirectory((Join-Path $src 'empty'))
  [void][IO.Directory]::CreateDirectory((Join-Path $src 'nested'))
  [void][IO.Directory]::CreateDirectory($dest)
  [IO.File]::WriteAllText((Join-Path $src 'alpha.txt'),'alpha')
  [IO.File]::WriteAllText((Join-Path $src 'nested\beta-żółć.txt'),'beta')
  [IO.File]::WriteAllText($second,'single')
  $inputSelection=$src+'|'+$second
  $r=Run-Script $backupCode @()
  if($r.Exit -ne 0 -or $r.Out -notmatch 'Cancelled'){throw ('Closed stdin test failed: '+$r.Exit+' '+$r.Out+' '+$r.Err)}
  'PASS closed stdin: cancelled, no writes'
  $r=Run-Script $backupCode @($inputSelection,$dest,'NO')
  if($r.Exit -ne 0 -or $r.Out -notmatch 'Preview: 3 files' -or @(Get-ChildItem -LiteralPath $dest -Force).Count){throw ('Preview/cancel failed: '+$r.Exit+' '+$r.Out+' '+$r.Err)}
  'PASS preview/cancel: 3 eligible files, no destination writes, Unicode paths parsed'
  $bom=[string][char]0xFEFF
  $r=Run-Script $backupCode @(($bom+$inputSelection),($bom+$dest),'NO')
  if($r.Exit -ne 0 -or $r.Out -notmatch 'Preview: 3 files' -or @(Get-ChildItem -LiteralPath $dest -Force).Count){throw ('BOM preview/cancel failed: '+$r.Exit+' '+$r.Out+' '+$r.Err)}
  'PASS UTF-8 BOM at stream start and before subsequent reply; no destination writes'
  $r=Run-Script $backupCode @($src,(Join-Path $src 'nested'),'COPY')
  if($r.Exit -eq 0 -or $r.Out -notmatch 'Destination is inside a selected source'){throw ('Recursive destination rejection failed: '+$r.Out+' '+$r.Err)}
  'PASS recursive destination rejection'
  $overlap=$src+'|'+(Join-Path $src 'alpha.txt')
  $r=Run-Script $backupCode @($overlap,$dest,'COPY')
  if($r.Exit -eq 0 -or $r.Out -notmatch 'Overlapping source paths' -or @(Get-ChildItem -LiteralPath $dest -Force).Count){throw ('Overlapping source rejection failed: '+$r.Out+' '+$r.Err)}
  'PASS overlapping sources rejection'
  $r=Run-Script $backupCode @($inputSelection,$dest,'COPY')
  if($r.Exit -ne 0){throw ('Copy failed: '+$r.Out+' '+$r.Err)}
  $backup=@(Get-ChildItem -LiteralPath $dest -Directory)
  if($backup.Count -ne 1){throw 'Expected one new backup folder'}
  $backupRoot=$backup[0].FullName
  if([IO.File]::ReadAllText((Join-Path $backupRoot '01_źródło\alpha.txt')) -ne 'alpha' -or [IO.File]::ReadAllText((Join-Path $backupRoot '01_źródło\nested\beta-żółć.txt')) -ne 'beta' -or [IO.File]::ReadAllText((Join-Path $backupRoot '02_single-Łódź.txt\single-Łódź.txt')) -ne 'single' -or -not(Test-Path -LiteralPath (Join-Path $backupRoot '01_źródło\empty') -PathType Container)){throw 'Backup content mismatched'}
  'PASS real fixture: all 3 files and empty folder copied to unique directory'
  $r=Run-Script $backupCode @($inputSelection,$dest,'COPY') 'pl'
  if($r.Exit -ne 0 -or $r.Out -notmatch 'skopiowano 3/3' -or @(Get-ChildItem -LiteralPath $dest -Directory).Count -ne 2){throw ('Bilingual/repeat failed: '+$r.Out+' '+$r.Err)}
  'PASS Polish repeated backup creates unique separate directory (no overwrites)'
  # Junction points to another generated fixture directory, never outside the temporary root.
  $outside=Join-Path $fixture 'outside'
  [void][IO.Directory]::CreateDirectory($outside)
  [IO.File]::WriteAllText((Join-Path $outside 'not-selected.txt'),'not selected')
  $junction=Join-Path $src 'junction'
  try {
    try { [void](New-Item -ItemType Junction -Path $junction -Target $outside -ErrorAction Stop) }
    catch { throw ('Junction fixture creation failed: '+$_.Exception.Message) }
    $r=Run-Script $backupCode @($inputSelection,$dest,'COPY')
    if($r.Exit -eq 0 -or $r.Out -notmatch 'skipped reparse points: 1' -or @(Get-ChildItem -LiteralPath $dest -Directory).Count -ne 3){throw ('Reparse skip failed: '+$r.Out+' '+$r.Err)}
    if(@(Get-ChildItem -LiteralPath $dest -Recurse -Filter 'not-selected.txt').Count){throw 'Reparse target copied'}
    'PASS reparse/junction skipped and incomplete coverage reported'
  } finally { if(Test-Path -LiteralPath $junction){[IO.Directory]::Delete($junction)} }
} finally {
  $resolved=(Resolve-Path -LiteralPath $fixture).ProviderPath
  if($resolved -eq $fixture -and $resolved.StartsWith(($fixtureParent.TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $resolved) -match '^ToolsCatalogTest-[0-9a-f]{32}$'){Remove-Item -LiteralPath $resolved -Recurse -Force}
}

# Mock native providers and Ping itself. A "SCAN" reply must invoke only the mock.
$mock=@'
$global:MockProbeCount=0
$global:MockProbes=Microsoft.PowerShell.Utility\New-Object 'System.Collections.Generic.List[string]'
function Get-NetIPConfiguration {
  [pscustomobject]@{
    IPv4DefaultGateway=@([pscustomobject]@{NextHop='192.0.2.129'})
    NetAdapter=[pscustomobject]@{Status='Up'}
    IPv4Address=@([pscustomobject]@{IPAddress='192.0.2.130';PrefixLength=MOCK_PREFIX})
    InterfaceAlias='Mock interface'; InterfaceIndex=12345
  }
}
function Get-NetNeighbor {
  param($AddressFamily,$InterfaceIndex,$ErrorAction)
  if($InterfaceIndex -ne 12345){throw 'Mock interface scope lost'}
  foreach($ip in '192.0.2.129','192.0.2.190','192.0.2.200','198.51.100.1'){
    [pscustomobject]@{IPAddress=$ip;LinkLayerAddress='00-11-22-33-44-55';State='Reachable'}
  }
}
function New-Object {
  param([string]$TypeName)
  if($TypeName -ne 'Net.NetworkInformation.Ping'){throw "Unexpected object type $TypeName"}
  $p=[pscustomobject]@{}
  $p | Add-Member ScriptMethod SendPingAsync {
    param([string]$address,[int]$timeout)
    $global:MockProbeCount++
    $global:MockProbes.Add($address)
    [Threading.Tasks.Task]::FromResult([pscustomobject]@{Status='Success'})
  }
  $p | Add-Member ScriptMethod Dispose { }
  $p
}
'@
function Test-Scan([int]$prefix,[string[]]$replies) {
  $code=$mock.Replace('MOCK_PREFIX',$prefix.ToString()) + "`r`n" + $scanCode + "`r`n" + 'Write-Output ("MOCK_PROBE_COUNT="+$global:MockProbeCount); Write-Output ("MOCK_PROBES="+($global:MockProbes -join ","))'
  Run-Script $code $replies
}
$r=Test-Scan 26 @()
if($r.Exit -ne 0 -or $r.Out -notmatch 'subnet 192\.0\.2\.128/26' -or $r.Out -notmatch '192\.0\.2\.129 to 192\.0\.2\.190' -or $r.Out -notmatch 'MOCK_PROBE_COUNT=0' -or $r.Out -match '192\.0\.2\.200|198\.51\.100\.1'){throw ('/26 cache-only test failed: '+$r.Out+' '+$r.Err)}
'PASS actual /26 prefix and neighbor filtering, no probes without consent'
$r=Test-Scan 23 @('SCAN')
if($r.Exit -ne 0 -or $r.Out -notmatch 'Subnet exceeds 254 hosts' -or $r.Out -notmatch 'MOCK_PROBE_COUNT=0' -or $r.Out -match '198\.51\.100\.1'){throw ('/23 bound test failed: '+$r.Out+' '+$r.Err)}
'PASS /23 too broad; cache only even when SCAN reply supplied'
$r=Test-Scan 30 @(([string][char]0xFEFF)+'SCAN')
if($r.Exit -ne 0 -or $r.Out -notmatch '192\.0\.2\.129 to 192\.0\.2\.130' -or $r.Out -notmatch 'MOCK_PROBE_COUNT=1' -or $r.Out -notmatch 'MOCK_PROBES=192\.0\.2\.129(\r?\n|$)'){throw ('/30 confirmed mock test failed: '+$r.Out+' '+$r.Err)}
'PASS /30 confirmed sweep calls the mock for peer only, excluding local/network/broadcast'
