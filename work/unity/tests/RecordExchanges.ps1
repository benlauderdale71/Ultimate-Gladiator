# Capture the same four scripted exchanges, then extend the Sumo / Monk
# session without pausing or splicing. Keep outputs outside the package.
[CmdletBinding()]
param(
    [ValidatePattern('^QualityPreviewQ[0-9]+[a-z]?$')][string]$Variant='QualityPreviewQ27c',
    [string]$Reference,
    [ValidateRange(301,1800)][int]$LongFrames=900
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../Unity").Path
$build=Join-Path $root "Builds/$Variant"
$stamp=(Get-Content "$build/build.txt" -Raw).Trim()
$expected=$Variant.Substring('QualityPreview'.Length)
if(!$stamp.StartsWith("QualityPreview / $expected-")){throw "Wrong preview $stamp"}
$dest=Join-Path $root "Logs/Exchanges-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
$null=New-Item -ItemType Directory -Path $dest
Write-Output "Recording $stamp in $dest"
. "$PSScriptRoot/PlayerTestGate.ps1"
$lease=Enter-GladiatorsPlayerTest -BuildName $Variant
try{
    foreach($name in 'Thai','Sumo','Seal','Viking','LongSumo'){
        $log=Join-Path $dest "$name.log"
        $frames=if($name -eq 'LongSumo'){$LongFrames}else{300}
        $pair=if($name -eq 'Viking'){''}elseif($name -eq 'LongSumo'){'-testSumo'}else{"-test$name"}
        $flags="-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -noaudio -force-d3d12 -frameTest -frameCountTest $frames -motionUhd -arcadeUhd -exchangeTape $pair -logFile ""$log"""
        $player=Start-Process -FilePath "$build/Gladiators.exe" -WorkingDirectory $build -ArgumentList $flags -PassThru -WindowStyle Hidden
        if(!$player.WaitForExit(600000)){throw "Recording timeout in $log"}
        if($player.ExitCode){throw "Capture failed in $log"}
        Write-Output "Captured $name"
    }
    $compare=@($dest)
    if($Reference){$compare+=(Resolve-Path -LiteralPath $Reference).Path}
    node "$PSScriptRoot/CheckExchangeTape.cjs" @compare
    if($LASTEXITCODE){throw 'Exchange comparison failed'}
    node "$PSScriptRoot/CheckLongExchange.cjs" $dest $LongFrames
    if($LASTEXITCODE){throw 'Sustained exchange failed'}
    node "$PSScriptRoot/BuildExchangeReview.cjs" $dest
    if($LASTEXITCODE){throw 'Could not build the offline exchange viewer'}
}finally{Exit-GladiatorsPlayerTest $lease}
