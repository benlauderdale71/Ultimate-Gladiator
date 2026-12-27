# Exercise the shipping watchdog with a fake process. Never stall or close a real player.
[CmdletBinding()]
param([string]$ExpectedBuild='')
$ErrorActionPreference='Stop'
$state=[pscustomobject]@{progress='';stopped=$false;reads=0}
function Start-SimulatedPlayer {
    param($FilePath,$WorkingDirectory,$ArgumentList,$WindowStyle,[switch]$PassThru)
    $logPath=$ArgumentList[([array]::IndexOf($ArgumentList,'-logFile')+1)].Trim('"')
    $state.progress=Join-Path (Split-Path -Parent $logPath) 'progress.json'
    Set-Content -LiteralPath $logPath -Value 'CAST_BEGIN 74 ARMY RANGER'
    $fake=[pscustomobject]@{HasExited=$false;monitor=$state}
    $fake|Add-Member ScriptMethod WaitForExit {
        param([int]$ms)
        $doc=Get-Content -LiteralPath $this.monitor.progress -Raw | ConvertFrom-Json
        if($doc.state -ne 'running'){throw 'Incomplete progress file'}
        $this.monitor.reads++
        Start-Sleep -Milliseconds $ms
        return $false
    }
    $fake|Add-Member ScriptMethod Kill {$this.monitor.stopped=$true;$this.HasExited=$true}
    $fake
}
# The alias is local to this test script and its child scope.
Set-Alias -Name Start-Process -Value Start-SimulatedPlayer -Scope Local
$sandbox=Join-Path ([IO.Path]::GetTempPath()) ('Gladiators-Stall-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $sandbox
try {
    & "$PSScriptRoot/VerifyPlayer.ps1" -ExpectedBuild $ExpectedBuild -StallSeconds 15 -CastOnly -LogDirectory $sandbox
    throw 'Verifier accepted an unresponsive player'
} catch {
    if($_.Exception.Message -notmatch '^Stopped at CAST_BEGIN 74 ARMY RANGER after'){throw}
}
$last=Get-Content -LiteralPath $state.progress -Raw | ConvertFrom-Json
if(!$state.stopped -or $state.reads -lt 2 -or $last.state -ne 'timeout' -or
    $last.checkpoint -ne 'CAST_BEGIN 74 ARMY RANGER' -or $last.elapsedSeconds -lt 15){
    throw 'Watchdog did not stop the simulated player with the correct checkpoint'
}
"PASS simulated stall at fighter 74 after $($last.elapsedSeconds)s and $($state.reads) progress reads."
