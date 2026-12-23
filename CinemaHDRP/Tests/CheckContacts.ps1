# Review the most recent UHD take. A failed capture or missing finish must not
# fall through to an earlier, successful recording in the same Editor log.
param(
    [string]$Log = (Join-Path (Split-Path $PSScriptRoot) 'Logs/Editor.log'),
    [string]$Take,
    [switch]$Strict,
    [ValidateRange(0,1000)][double]$LimitMm = 5
)
$ErrorActionPreference='Stop'
$reading=$false
$start='^Jade: recording 3840 x 2160 at 30 fps to (.+)$'
foreach($line in [IO.File]::ReadLines((Resolve-Path -LiteralPath $Log).Path)){
    if($line -match $start){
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
    if(!$reading){continue}
    if($line -match 'Exception:|Quaternion To Matrix conversion failed|Assertion failed|error CS\d+'){ $issues++ }
    if($line -match '^Jade: winner (-?1), .+? seed (-?\d+)\. .+?shield crossings (\d+)'){
        $finish=[int]$Matches[1]
        $seed=[int]$Matches[2]
        $crossings=[int]$Matches[3]
    }
    if($line -match '^Jade contact reference=False '){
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
if(!$name -or !$frames){throw 'No completed recording for the requested take.'}
if(!$finish -or !$metrics){throw 'Recording has no decisive result with a final contact report.'}
$fields=@('body','bodyShield','weaponBody','steel','weaponShield','axeOwn','sweep','hold')
foreach($k in $fields+@('poses','hold','over20mm','boardOver30mm','step')){
    if(!$metrics.ContainsKey($k)){throw "Missing $k in contact report"}
}
$flagged=@($fields | Where-Object { $metrics[$_] -gt $LimitMm })
[pscustomobject]@{
    Take=$name
    Seed=$seed
    Winner=if($finish -eq 1){'Viking'}else{'Samurai'}
    Frames=$frames
    Poses=$metrics.poses
    BodyMm=$metrics.body
    BodyShieldMm=$metrics.bodyShield
    WeaponBodyMm=$metrics.weaponBody
    WeaponWeaponMm=$metrics.steel
    WeaponShieldMm=$metrics.weaponShield
    OwnAxeShieldMm=$metrics.axeOwn
    SweepCorrectionRemainingMm=$metrics.sweep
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
