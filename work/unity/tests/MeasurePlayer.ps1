[CmdletBinding()]
param(
    [ValidateRange(90,1800)] [int]$Samples=240,
    [ValidateSet("Auto","D3D11","D3D12")] [string]$Api="Auto",
    [ValidateSet("Viking","Monk","Sumo","Seal","Spartan")][string[]]$Pairs=@("Viking","Monk","Sumo","Seal"),
    [switch]$Require60,
    [switch]$MotionUhd,
    [switch]$ArcadeUhd,
    [ref]$EvidencePath,
    [ValidateRange(10,1800)] [int]$DurationSeconds,
    [ValidateSet("CombatPreview","QualityPreview","QualityPreviewQ12","Q12Candidate","Q12Final","QualityPreviewQ13","Q13Candidate","Q13Final","Q14Candidate","Q14Final","QualityPreviewQ14","Q15Candidate","QualityPreviewQ15","QualityPreviewQ16","QualityPreviewQ17b","QualityPreviewQ18","QualityPreviewQ19","QualityPreviewQ19b","QualityPreviewQ20","QualityPreviewQ20b","QualityPreviewQ20c","QualityPreviewQ20d","QualityPreviewQ21b","QualityPreviewQ21c","QualityPreviewQ22","QualityPreviewQ22b","QualityPreviewQ23","QualityPreviewQ24","QualityPreviewQ25","QualityPreviewQ26","QualityPreviewQ27","QualityPreviewQ27b","QualityPreviewQ27c","QualityPreviewQ28","Q15Final")][string]$Variant="CombatPreview"
)
# A hidden swap chain can skip draws. FrameTest renders explicitly into
# an MSAA target and saves a proof frame after each timed interval.
$ErrorActionPreference="Stop"
$root=(Resolve-Path (Join-Path $PSScriptRoot "../../../Unity")).Path
$build=Join-Path $root "Builds/$Variant"
$exe=(Get-Item -LiteralPath (Join-Path $build "Gladiators.exe")).FullName
. "$PSScriptRoot/PlayerTestGate.ps1"
$playerGate=Enter-GladiatorsPlayerTest -BuildName $Variant
try {
$out=Join-Path $root ("Logs/FrameTest-"+(Get-Date -Format yyyyMMdd-HHmmssfff))
[void](New-Item -ItemType Directory -Path $out)
if($EvidencePath){$EvidencePath.Value=$out}
$force=if($Api -ne "Auto"){"-force-"+$Api.ToLowerInvariant()}else{""}
$duration=$PSBoundParameters.ContainsKey('DurationSeconds')
if($duration -and $ArcadeUhd){throw 'A continuous run uses Simulation only.'}
if($duration -and $PSBoundParameters.ContainsKey('Samples')){throw 'Choose a duration or a fixed frame count.'}
$clock=if($duration){"-uhdSeconds $DurationSeconds"}else{"-frameCountTest $Samples"}
$expected=if($duration){1}else{3}
# Keep the preflight outside the measured process. Always preserve raw
# samples, including slow frames. Do not fail a measurement if counters
# are unavailable on a test machine without the project tooling.
$hostProbe=Join-Path $PSScriptRoot 'MeasureHost.cjs'
$node=Get-Command node -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
$rows=foreach($name in $Pairs){
    $load=$null
    if($node -and (Test-Path -LiteralPath $hostProbe)){
        try {
            $load=& $node.Source $hostProbe | ConvertFrom-Json
            if($load.state -eq 'busy'){Write-Warning "Host already busy before $name. Retain this run as a stress sample and repeat on a quiet host."}
            if($load){$load | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out "$name.host.json") -Encoding utf8}
        } catch {Write-Warning "No host load sample for $name. $($_.Exception.Message)"}
    }
    $extra=if($name -eq "Viking"){""}else{"-test$name"}
    if($MotionUhd){$extra+=" -motionUhd"}
    if($ArcadeUhd){$extra+=" -arcadeUhd"}
    $log=Join-Path $out "$name.log"
    $flags="-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -noaudio $force -frameTest $clock $extra -logFile ""$log"""
    $job=Start-Process -WindowStyle Hidden -WorkingDirectory $build -FilePath $exe -ArgumentList $flags -PassThru
    if(!$job.WaitForExit(420000+1000*$DurationSeconds)){throw "Player $($job.Id) is still running. See $log"}
    $lines=Get-Content -LiteralPath $log
    $proofs=@($lines -cmatch "^FRAME_RESULT ")
    if($job.ExitCode -ne 0 -or $proofs.Count -ne $expected -or !($lines -cmatch "^FRAME_END full_quality=True") -or
       ($lines -match '^Shader error|Exception:|^Gladiators verification failed')){throw "Invalid run in $log"}
    if($duration){
        $elapsed=$lines -cmatch '^UHD_DURATION ' | Select-Object -Last 1
        if(!$elapsed -or $elapsed -notmatch '^UHD_DURATION seconds=([0-9.]+) restarts=(\d+)$' -or
           [double]$Matches[1] -lt $DurationSeconds -or ($DurationSeconds -ge 600 -and [int]$Matches[2] -lt 1)){
            throw "Incomplete continuous test in $log"
        }
    }
    $driver=($lines -match "^\s+Version:\s+Direct3D" |Select-Object -First 1).Trim()
    foreach($entry in $proofs){
        $fixed=($entry -match "mode=Simulation ") -or ($ArcadeUhd -and $entry -match "mode=Arcade ")
        $aa=if($MotionUhd -and $fixed){2}else{4}
        if($entry -notmatch "forced_draw=True .*samples=\d+ .*full_maps=True reduced=False msaa=$aa "){throw $entry}
        $r=@{}
        foreach($pair in [regex]::Matches($entry,"(\w+)=([^\s]+)")){$r[$pair.Groups[1].Value]=$pair.Groups[2].Value}
        if(($duration -and ($r.mode -ne 'Simulation' -or [int]$r.hits -lt 1)) -or
           (!$duration -and [int]$r.samples -ne $Samples)){throw "Unexpected frame sequence $entry"}
        $res=if($fixed){"3840 x 2160"}else{"1920 x 1080"}
        if(!$entry.Contains("size=$res ")){throw "Unexpected render size $entry"}
        $suffix=@{Arcade="arcade"; Simulation="simulation"; SimDisplay="native"}[$r.mode]
        $file=Join-Path $out "$name.$suffix.png"
        if(!$suffix -or (Get-Item -LiteralPath $file).Length -lt 1000){throw "Missing proof $file"}
        [pscustomobject]@{Opponent=$name;Mode=$r.mode;Size=$res;FPS=[double]$r.fps;
            MedianMs=[double]$r.median_ms;P95Ms=[double]$r.p95_ms;WorstMs=[double]$r.worst_ms;
            Late=[int]$r.over_16ms;Samples=[int]$r.samples;Hits=[int]$r.hits;API=$driver;
            ModelMs=[double]$r.model_ms;UpdateMs=[double]$r.update_ms;P99Ms=[double]$r.p99_ms;
            Variant=$Variant;MSAA=[int]$r.msaa;
            PreflightBusyPct=$load.busyPercent;PreflightMs=$load.intervalMs;
            HostSample=if($load){$load.state}else{'unavailable'}}
    }
}
$rows |Export-Csv (Join-Path $out "timings.csv") -NoTypeInformation
Write-Host "Evidence in $out"
$rows |Format-Table -AutoSize
if(!$duration -and !(@("Viking","Monk","Sumo","Seal") |Where-Object {$_ -notin $Pairs})){
    & (Join-Path $PSScriptRoot 'CheckPlayerSurfaces.ps1') -Folder $out
}
if($Require60 -and @($rows|Where-Object {$_.Late -gt 0}).Count){throw "At least one frame exceeded 16.67 ms."}
} finally {
    Exit-GladiatorsPlayerTest $playerGate
}
