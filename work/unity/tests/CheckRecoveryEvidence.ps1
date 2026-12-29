# Prove that the verifier rejects incomplete, repeated or reordered uploads.
# Exercise the actual installed package without changing the captured log.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Build,[Parameter(Mandatory)][string]$PlayerLog)
$ErrorActionPreference='Stop'
function Test-RecoveryTrace([string]$Path) {
    & "$PSScriptRoot/CheckMapCoverage.ps1" -Build $Build -PlayerLog $Path -RetryMaps -RestoreMaps
}
Test-RecoveryTrace $PlayerLog
$lines=[IO.File]::ReadAllLines((Resolve-Path -LiteralPath $PlayerLog).Path)
$first=[Array]::IndexOf($lines,'MAP_FAULT fighter=1')
$last=[Array]::IndexOf($lines,'MAP_RESTORED fighter=1')
if($first -lt 0 -or $last -lt $first){throw 'Missing first fighter recovery'}
$scratch=[IO.Path]::GetTempFileName()
try {
    $faults=@('missing','repeat','reorder','wrongId','wrongTier','invalid')
    $held=[Array]::IndexOf($lines,'PRESSURE_HELD fighter=1')
    if($held -gt $first){$faults+='pressure'}
    foreach($fault in $faults){
        $copy=$lines.Clone()
        switch($fault){
            'pressure' {$copy[$held]=''}
            'missing' {$copy[$last]=''}
            'repeat' {$copy[$last]+="`nMAP_RESTORED fighter=1"}
            'reorder' {$copy[$first],$copy[$last]=$copy[$last],$copy[$first]}
            'wrongId' {$copy[$last]='MAP_RESTORED fighter=2'}
            'wrongTier' {
                $base=[Array]::IndexOf($copy,'BASE_MAPS fighter=1')
                if($base -lt 0){throw 'Expected original model for fighter 1'}
                $copy[$base]='RESERVE_MAPS fighter=1'
            }
            'invalid' {$copy[$last]='MAP_RESTORED fighter=115'}
        }
        [IO.File]::WriteAllLines($scratch,$copy)
        try {Test-RecoveryTrace $scratch}
        catch {
            if($_.Exception.Message -notmatch '^(Invalid texture log record|Unexpected texture recovery sequence|Texture path mismatch)'){throw}
            continue
        }
        throw "Verifier accepted a damaged trace ($fault)"
    }
} finally {
    Remove-Item -LiteralPath $scratch
}
"All $($faults.Count) damaged texture traces rejected."
