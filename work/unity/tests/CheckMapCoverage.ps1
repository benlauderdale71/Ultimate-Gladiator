# The totals alone also pass if a pair of fighters uses the wrong fallback.
# Check each ID against the actual packaged expansion and reserve files.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Build,
    [Parameter(Mandatory)][string]$PlayerLog,
    [switch]$ReserveMaps,
    [switch]$RestoreMaps,
    [switch]$RetryMaps
)
$ErrorActionPreference='Stop'
$stream=Join-Path $Build 'Gladiators_Data/StreamingAssets'
$stamp=Join-Path $Build 'build.txt'
$requirePressure=$false
if($RestoreMaps){
    if(!(Test-Path -LiteralPath $stamp -PathType Leaf) -or
        (Get-Content -LiteralPath $stamp -First 1) -cnotmatch '^QualityPreview / Q([1-9][0-9]*)[a-z]?-'){
        throw 'Cannot verify recovery without a valid preview version'
    }
    # Starting in Q26 each interruption must stay on a fallback under pressure.
    $requirePressure=[int]$Matches[1] -ge 26
}
$observed=@{PRESSURE_HELD=@{}; MAP_RESTORED=@{}; MAP_FAULT=@{}; BASE_MAPS=@{}; RESERVE_MAPS=@{}}
$reader=[IO.File]::OpenText((Resolve-Path -LiteralPath $PlayerLog).Path)
try {
    while($null -ne ($line=$reader.ReadLine())){
        if($line -cnotmatch '^(MAP_RESTORED|MAP_FAULT|BASE_MAPS|RESERVE_MAPS|PRESSURE_HELD)\b'){continue}
        if($line -cnotmatch '^(MAP_RESTORED|MAP_FAULT|BASE_MAPS|RESERVE_MAPS|PRESSURE_HELD) fighter=([1-9]\d*)$' -or [int]$Matches[2] -gt 114){
            throw "Invalid texture log record $line"
        }
        $kind=$Matches[1]
        $id=[int]$Matches[2]
        if($RestoreMaps){
            # Evidence for a recovery must come from the same interrupted load.
            $fallbackSeen=$observed.BASE_MAPS.ContainsKey($id) -or $observed.RESERVE_MAPS.ContainsKey($id)
            if($observed[$kind].ContainsKey($id) -or
               ($kind -ne 'MAP_FAULT' -and !$observed.MAP_FAULT.ContainsKey($id)) -or
               ($kind -eq 'PRESSURE_HELD' -and (!$fallbackSeen -or $observed.MAP_RESTORED.ContainsKey($id))) -or
               ($kind -eq 'MAP_RESTORED' -and (!$fallbackSeen -or ($requirePressure -and !$observed.PRESSURE_HELD.ContainsKey($id))))){
                throw "Unexpected texture recovery sequence for fighter $id at $kind"
            }
        }
        $observed[$kind][$id]=$true
    }
} finally {
    $reader.Dispose()
}
$mismatch=@()
$count=0
foreach($number in 1..114){
    $expansion=Test-Path -LiteralPath "$stream/Expansion/$number.bytes" -PathType Leaf
    $reserve=Test-Path -LiteralPath "$stream/Reserve/$number.bytes" -PathType Leaf
    if($reserve -ne $expansion){throw "Expansion and reserve packages differ at fighter $number"}
    if($expansion){$count++}
    $fallback=$ReserveMaps -or $RetryMaps
    if($observed.RESERVE_MAPS.ContainsKey($number) -ne ($fallback -and $expansion) -or
       $observed.BASE_MAPS.ContainsKey($number) -ne ($fallback -and !$expansion) -or
       $observed.MAP_RESTORED.ContainsKey($number) -ne $RestoreMaps.IsPresent -or
       $observed.MAP_FAULT.ContainsKey($number) -ne $RetryMaps.IsPresent){
        $mismatch+=$number
    }
}
if($count -ne 94){throw "Expected 94 paired reserve files, found $count"}
if($mismatch.Count){throw "Texture path mismatch for fighters [$($mismatch -join ', ')]"}
Write-Output 'Texture paths matched all 114 fighter IDs.'
