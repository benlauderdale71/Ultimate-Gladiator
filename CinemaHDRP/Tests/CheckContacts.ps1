# Review the most recent UHD take. A failed capture or missing finish must not
# fall through to an earlier, successful recording in the same Editor log.
param(
    [string]$Log = (Join-Path (Split-Path $PSScriptRoot) 'Logs/Editor.log'),
    [string]$Take,
    [switch]$Strict,
    [ValidateRange(0,1000)][double]$LimitMm = 5,
    [switch]$Probe
)
$ErrorActionPreference='Stop'
if($Probe -and $Take){throw 'Choose either a live probe or a specific recording.'}
$reading=$false
$start='^Jade: recording 3840 x 2160 at (?:30|60) fps to (.+)$'
foreach($line in (Get-Content -LiteralPath $Log)){
    if($Probe){
        # A new run invalidates any earlier result, including one from a
        # completed session followed by an incomplete editor test.
        if($line -match '^Jade: HDRP active,'){
            $name='Editor replay'
            $finish=$metrics=$ticks=$traces=$null
            $issues=0
            $reading=$true
        }
        if(!$reading){continue}
        if($line -match 'Exception:|Quaternion To Matrix conversion failed|Assertion failed|error CS\d+'){ $issues++ }
        if($line -notmatch '^Jade result (\d+) winner (-?1) traces (\d+) shield crossings (\d+) reference=False '){continue}
        $ticks=[int]$Matches[1]
        $finish=[int]$Matches[2]
        $traces=[int]$Matches[3]
        $crossings=[int]$Matches[4]
        $reading=$false
    }elseif($line -match $start){
        $id=[IO.Path]::GetFileName($Matches[1].Trim())
        $reading= !$Take -or $Take -eq $id
        if($reading){
            $name=$id
            $finish=$null
            $metrics=$null
            $frames=0
            $issues=0
        }
    }
    if(!$reading -and !$Probe){continue}
    if(!$Probe -and $line -match 'Exception:|Quaternion To Matrix conversion failed|Assertion failed|error CS\d+'){ $issues++ }
    if($line -match '^Jade: winner (-?1), .+? seed (-?\d+)\. .+?shield crossings (\d+)'){
        $finish=[int]$Matches[1]
        $seed=[int]$Matches[2]
        $crossings=[int]$Matches[3]
    }
    if($Probe -or $line -match '^Jade contact reference=False '){
        $metrics=@{}
        foreach($part in [regex]::Matches($line,'(\w+)=(\d+(?:[.,]\d+)?)')){
            $metrics[$part.Groups[1].Value]=[double]::Parse($part.Groups[2].Value.Replace(',','.'),[cultureinfo]::InvariantCulture)
        }
    }
    if($line -match '^Jade: closed (\d+) frames at (.+)\.mp4$'){
        if([IO.Path]::GetFileName($Matches[2]) -ne $name){throw 'Output file differs from the active take.'}
        $frames=[int]$Matches[1]
        $reading=$false
    }
}
if($Probe){
    if(!$ticks -or !$traces -or !$metrics.holdPoses){throw 'No completed editor replay with weapon traces and a final hold.'}
}elseif(!$name -or !$frames){throw 'No completed recording for the requested take.'}
if(!$finish -or !$metrics){throw 'No decisive result with a final contact report.'}
$fields=@('body','bodyShield','weaponBody','steel','weaponShield','axeOwn','sweep','hold')
if($metrics.ContainsKey('ownSweep')){$fields+='ownSweep'}
foreach($k in $fields+@('poses','over20mm','boardOver30mm','step')){
    if(!$metrics.ContainsKey($k)){throw "Missing $k in contact report"}
}
$flagged=@($fields | Where-Object { $metrics[$_] -gt $LimitMm })
[pscustomobject]@{
    Take=$name
    Seed=if(!$Probe){$seed}
    Winner=if($finish -eq 1){'Viking'}else{'Samurai'}
    Frames=if(!$Probe){$frames}
    ReplayTicks=if($Probe){$ticks}
    WeaponTraces=if($Probe){$traces}
    Poses=$metrics.poses
    BodyMm=$metrics.body
    BodyShieldMm=$metrics.bodyShield
    WeaponBodyMm=$metrics.weaponBody
    WeaponWeaponMm=$metrics.steel
    WeaponShieldMm=$metrics.weaponShield
    OwnAxeShieldMm=$metrics.axeOwn
    SweepCorrectionRemainingMm=$metrics.sweep
    OwnSweepRemainingMm=$metrics.ownSweep
    FinishBodyMm=$metrics.hold
    LargestSingleRootCorrectionMm=$metrics.step
    Over20Mm=$metrics.over20mm
    BoardOver30Mm=$metrics.boardOver30mm
    BladePlaneCrossings=$crossings
    EngineWarnings=$issues
    AboveReviewLimit=$flagged -join ', '
}
if($issues){throw 'Logged engine errors require inspection.'}
if($Strict -and ($crossings -gt 0 -or $flagged.Count -or $metrics.over20mm -gt 0)){
    throw "Review contact values above $LimitMm mm and inspect any blade crossings."
}
