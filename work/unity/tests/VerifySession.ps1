# Exercise the actual Windows player, including the menu trial and rendered combat.
[CmdletBinding()]
param([ValidateSet('QualityPreview','QualityPreviewQ12','Q12Candidate','Q12Final','QualityPreviewQ13','Q13Candidate','Q13Final','Q14Candidate','Q14Final','QualityPreviewQ14','Q15Candidate','QualityPreviewQ15','QualityPreviewQ16','QualityPreviewQ17b','QualityPreviewQ18','QualityPreviewQ19','QualityPreviewQ19b','QualityPreviewQ20','QualityPreviewQ20b','QualityPreviewQ20c','QualityPreviewQ20d','QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28','Q15Final')][string]$Variant='QualityPreview', [string]$ExpectedBuild='', [switch]$Complete, [string]$OutputDirectory='')
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$build=Join-Path $root "Unity/Builds/$Variant"
$stamp=(Get-Content -LiteralPath "$build/build.txt" -Raw).Trim()
if($ExpectedBuild -and ($stamp -split '  ',2)[0] -cne $ExpectedBuild){throw "Unexpected preview $stamp"}
if(!$OutputDirectory){$OutputDirectory=Join-Path $root "Unity/Logs/Session-$(Get-Date -Format yyyyMMdd-HHmmssfff)"}
$null=New-Item -ItemType Directory -Path $OutputDirectory -Force
$dest=(Resolve-Path -LiteralPath $OutputDirectory).Path
function Invoke-SessionCheck([string]$test){
    $log=Join-Path $dest "$test.log"
    if(Test-Path -LiteralPath $log){throw "Use a fresh output directory for $test"}
    $flags="-$test -batchmode -noaudio -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile ""$log"""
    $job=Start-Process -WindowStyle Hidden -PassThru -WorkingDirectory $build -FilePath "$build/Gladiators.exe" -ArgumentList $flags
    if(!$job.WaitForExit(480000)){throw "Timeout for $test. Check $log"}
    if($job.ExitCode -ne 0 -or (Select-String -Path $log -Pattern '^Shader error|Exception:|^Gladiators verification failed' -Quiet)){throw "Failed $test. Check $log"}
    if($test -eq 'verifySession' -and !(Select-String -Path $log -Pattern '^SESSION_OK ' -Quiet)){throw "Missing session evidence in $log"}
    if($test -eq 'verifySession' -and !(Select-String -Path $log -Pattern '^PRACTICE_OK pause=1 guard=1 speed=1 steps=2 resume=1$' -Quiet)){throw "Missing practice evidence in $log"}
    if($test -eq 'verifySession' -and !(Select-String -Path $log -Pattern '^RECOVERY_OK stale_input=0 pause=1 resume=1$' -Quiet)){throw "Missing focus loss test in $log"}
    if($Variant -ne 'QualityPreview' -and $test -eq 'verifySession' -and !(Select-String -Path $log -Pattern '^FLOW_OK quick=1824 pages=16 queue=1$' -Quiet)){throw "Missing Q12 input or chain startup in $log"}
    if($test -eq 'auditControls'){
        if(!(Select-String -Path $log -Pattern '^CONTROL_DETAIL assignments=16 armoryViews=128 focus=1 guard=1 padLogic=1 readerWrap=1$' -Quiet) -or
           !(Select-String -Path $log -Pattern '^CONTROL_END roster=114 errors=0$' -Quiet)){throw "Missing control or layout tests in $log"}
    }
    if($test -eq 'verifyRecording'){
        $replayed=Select-String -Path $log -Pattern '^REPLAY_OK pair='
        if($replayed.Count -ne 3 -or !(Select-String -Path $log -Pattern '^RECORDING_COMPLETE pairs=3 errors=0$' -Quiet)){throw "Missing replay evidence in $log"}
    }
    Write-Output "Passed $test in $log"
}
. "$PSScriptRoot/PlayerTestGate.ps1"
$playerGate=Enter-GladiatorsPlayerTest -BuildName $Variant
try {
Write-Output $stamp
Invoke-SessionCheck verifySession
if($Complete){
    Invoke-SessionCheck auditControls
    Invoke-SessionCheck verifyPilots
    $paired=Select-String -Path "$dest/verifyPilots.log" -Pattern "^PILOT pair="
    if($paired.Count -ne 8){throw "Missing pilot pairs"}
    Invoke-SessionCheck completeContacts
    node "$PSScriptRoot/CheckFullContacts.cjs" "$dest/completeContacts.log"
    if($LASTEXITCODE){throw 'Full contact checks failed'}
    Invoke-SessionCheck verifyRecording
}
} finally {
    Exit-GladiatorsPlayerTest $playerGate
}
