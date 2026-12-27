# Reproduce the fixed 114-fighter release sample. Run from any directory.
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '../../..')
try {
    $slots=@{}
    $total=0
    $missing=0
    $single=0
    $draws=0
    foreach($index in 0..2) {
        $range=@('--open','--mid','--close')[$index]
        & "$PSScriptRoot/CheckLive.ps1" $range --mirrored --audit
        $rows=Import-Csv -LiteralPath "Unity/Logs/DuelAudit-$index.csv"
        $seen=@{}
        foreach($row in $rows) {
            $a=[int]$row.First
            $b=[int]$row.Second
            $key="$a/$b"
            if($a -eq $b -or $a -lt 1 -or $a -gt 114 -or $b -lt 1 -or $b -gt 114 -or $seen.ContainsKey($key)){
                throw "Unexpected ordered matchup $key at $range"
            }
            $seen[$key]=$true
            if([int]$row.DamageEvents -lt 1){throw "No damage at $key seed $($row.Seed)"}
            if([int]$row.DamageEvents -eq 1){$single++}
            if([int]$row.LeftStarts -eq 0 -or [int]$row.RightStarts -eq 0){
                $missing++
                Write-Output "No opening attack at $range $key seed $($row.Seed)"
            }
            if([int]$row.Winner -eq 0){$draws++}
            $slots[$a]=[uint64]$slots[$a] -bor [uint64]$row.LeftMask
            $slots[$b]=[uint64]$slots[$b] -bor [uint64]$row.RightMask
            $total++
        }
        if($seen.Count -ne 12882){throw "Incomplete $range audit"}
    }
    foreach($fighter in 1..114) {
        if($slots[$fighter] -ne ([uint64]1 -shl 56)-1){throw "Not all moves started for fighter $fighter"}
    }
    Write-Output "$total bouts across three ranges, $single single-damage bouts, $missing missing starts, $draws draws. All 6384 moves started."
    if($single -gt 0 -or $missing -gt 3){throw 'Opening regression on fixed release seeds'}
} finally {Pop-Location}
