# Run the independent static poses and every signed guard step.
# Preserve the caller's environment even if a case fails.
param([switch]$Stress,[switch]$Rolling,[switch]$Intermediate)
if($Intermediate -and !$Rolling){throw "Intermediate steps require -Rolling"}
$ErrorActionPreference='Stop'
& "$PSScriptRoot/CheckPairedGrip.ps1" -RunCases {
    param($runCase)
    $keys='GRIP_EXTENDED','GRIP_CONTINUITY','GRIP_DEGREES','GRIP_ROLLING'
    $saved=@{}
    foreach($key in $keys){$saved[$key]=[Environment]::GetEnvironmentVariable($key)}
    try{
        $env:GRIP_ROLLING=$null
        $env:GRIP_EXTENDED='1'
        $env:GRIP_CONTINUITY=$null
        $env:GRIP_DEGREES=$null
        & $runCase
        $env:GRIP_CONTINUITY='1'
        $steps=if($Stress){'6','-6','8','-8'}else{'0.5','-0.5','1','-1','2','-2','4','-4'}
        if($Rolling){
            $env:GRIP_EXTENDED=$null
            $env:GRIP_ROLLING='1'
            if(!$Stress){$steps='2','-2','4','-4'}
            if($Intermediate){$steps=if($Stress){'5','-5','7','-7'}else{'1','-1','3','-3'}}
        }
        $failures=@()
        foreach($step in $steps){
            $env:GRIP_DEGREES=$step
            try{ & $runCase }
            catch{ $failures+=$step; Write-Warning "$step degrees failed. $_" }
        }
        if($failures.Count){throw "Grip sweep failed at $($failures -join ', ') degrees"}
    }finally{
        foreach($key in $keys){[Environment]::SetEnvironmentVariable($key,$saved[$key])}
    }
}
