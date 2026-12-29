# Time every fighter in an adjacent-number pairing, with a rendered proof per pair.
[CmdletBinding()]
param(
    [ValidateRange(90,1800)][int]$Samples=120,
    [switch]$Simulation,
    [switch]$Require60,
    [ValidateRange(0,56)][int]$FromPair=0,
    [ValidateRange(0,56)][int]$LastPair=56,
    [ValidateSet('QualityPreview','QualityPreviewQ12','Q12Candidate','Q12Final','QualityPreviewQ13','Q13Candidate','Q13Final','Q14Candidate','Q14Final','QualityPreviewQ14','Q15Candidate','QualityPreviewQ15','QualityPreviewQ16','QualityPreviewQ17b','QualityPreviewQ18','QualityPreviewQ19','QualityPreviewQ19b','QualityPreviewQ20','QualityPreviewQ20b','QualityPreviewQ20c','QualityPreviewQ20d','QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28','Q15Final')][string]$Variant='QualityPreview',
    [string]$ExpectedBuild='',
    [ref]$EvidencePath
)
$ErrorActionPreference='Stop'
if($LastPair -lt $FromPair -or ($LastPair -ne 56 -and $Variant -notin @('QualityPreviewQ16','QualityPreviewQ17b','QualityPreviewQ18','QualityPreviewQ19','QualityPreviewQ19b','QualityPreviewQ20','QualityPreviewQ20b','QualityPreviewQ20c','QualityPreviewQ20d','QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28'))){throw 'Use Q16, Q17b or Q18 with an ordered pair range'}
$root=(Resolve-Path "$PSScriptRoot/../../../Unity").Path
$build="$root/Builds/$Variant"
$stamp=(Get-Content "$build/build.txt" -Raw).Trim()
if($ExpectedBuild -and ($stamp -split '  ',2)[0] -cne $ExpectedBuild){throw "Unexpected preview $stamp"}
. "$PSScriptRoot/PlayerTestGate.ps1"
$playerGate=Enter-GladiatorsPlayerTest -BuildName $Variant
try {
$mode=if($Simulation){'Simulation'}else{'Arcade'}
$out="$root/Logs/RosterFrames-$mode-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
$null=New-Item -Path $out -ItemType Directory
if($EvidencePath){$EvidencePath.Value=$out}
"Measuring $stamp in $out"
$log="$out/player.log"
$opts="-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -noaudio -force-d3d12 -frameTest -frameCountTest $Samples -motionUhd -arcadeUhd -roster4k -rosterFrom $FromPair -logFile ""$log"""
if($LastPair -ne 56){$opts+=" -rosterLast $LastPair"}
if($Simulation){$opts+=' -rosterFilm'}
# Preserve the preflight separately so it never enters the measured frames.
$probe=Join-Path $PSScriptRoot 'MeasureHost.cjs'
if((Test-Path $probe) -and (Get-Command node -CommandType Application -ErrorAction SilentlyContinue)){
    try {
        $load=node $probe | ConvertFrom-Json
        if($load.state -eq 'busy'){Write-Warning 'High CPU use before the roster test. Keep the trace and check again on a quiet system.'}
        if($load){$load | ConvertTo-Json | Set-Content "$out/host.json" -Encoding utf8}
    }catch{Write-Warning "Host sampling unavailable. $($_.Exception.Message)"}
}
$job=Start-Process -FilePath "$build/Gladiators.exe" -WorkingDirectory $build -WindowStyle Hidden -ArgumentList $opts -PassThru
if(!$job.WaitForExit(1200000 + 2500*$Samples)){throw "Long-running study. Inspect $log"}
$lines=Get-Content -LiteralPath $log
if($job.ExitCode -ne 0 -or !($lines -cmatch '^FRAME_END full_quality=True$') -or
   ($lines -match '^Shader error|Exception:|^Gladiators verification failed')){throw "Invalid run in $log"}
if(!($lines -match 'Version:\s+Direct3D 12')){throw "Unexpected API in $log"}
$pair=$FromPair
$pending=$false
Add-Type -AssemblyName System.Drawing
$rows=foreach($line in $lines){
    if($line -cmatch '^ROSTER_PAIR index=(\d+) first=(\d+) second=(\d+)$'){
        if($pending -or $pair -ne [int]$Matches[1] -or [int]$Matches[2] -ne 2*$pair+1 -or [int]$Matches[3] -ne 2*$pair+2){throw "Wrong pair $line"}
        $pending=$true
    }elseif($line -cmatch '^FRAME_RESULT '){
        if(!$pending -or $line -cnotmatch "^FRAME_RESULT forced_draw=True mode=$mode size=3840 x 2160 samples=$Samples .*full_maps=True reduced=False msaa=2 "){throw "Unexpected frame trace $line"}
        $r=@{}
        foreach($m in [regex]::Matches($line,'(\w+)=([^\s]+)')){$r[$m.Groups[1].Value]=$m.Groups[2].Value}
        $first=2*$pair+1
        $file="$out/player.pair-$first.png"
        $bitmap=[System.Drawing.Bitmap]::FromFile($file)
        try{
            if($bitmap.Width -ne 640 -or $bitmap.Height -ne 360){throw "Wrong image size $file"}
            $errorPixels=0
            for($x=100;$x -lt 540;$x+=4){for($y=40;$y -lt 320;$y+=4){
                $p=$bitmap.GetPixel($x,$y)
                if($p.R -gt 205 -and $p.B -gt 205 -and $p.G -lt 45){$errorPixels++}
            }}
            if($errorPixels -gt 30){throw "Possible missing shader in $file"}
        }finally{$bitmap.Dispose()}
        [pscustomobject]@{First=$first;Second=$first+1;Mode=$mode;FPS=[double]$r.fps;Samples=$Samples;Late=[int]$r.over_16ms;
            MedianMs=[double]$r.median_ms;P95Ms=[double]$r.p95_ms;P99Ms=[double]$r.p99_ms;WorstMs=[double]$r.worst_ms;
            ModelMs=[double]$r.model_ms;UpdateMs=[double]$r.update_ms;Hits=[int]$r.hits;MSAA=2}
        $pair++
        $pending=$false
    }
}
if($pending -or $pair -ne ($LastPair+1)){throw "Incomplete roster trace in $log"}
$rows |Export-Csv "$out/timings.csv" -NoTypeInformation -Encoding utf8
"Verified $($rows.Count) $mode pairs. Paired starts above or at 60 FPS $(@($rows |Where-Object FPS -ge 60).Count)."
$rows |Sort-Object FPS |Select-Object -First 5 |Format-Table First,Second,FPS,Late,P95Ms,WorstMs
if($Require60 -and @($rows |Where-Object Late -gt 0).Count){throw "One or more missed frame deadlines. See $out"}
} finally {
    Exit-GladiatorsPlayerTest $playerGate
}
