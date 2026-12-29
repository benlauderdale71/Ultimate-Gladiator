# Run the independent static poses and every signed guard step.
# Preserve the caller's environment even if a case fails.
param([switch]$Stress)
$ErrorActionPreference='Stop'
$keys='GRIP_EXTENDED','GRIP_CONTINUITY','GRIP_DEGREES'
$saved=@{}
foreach($key in $keys){$saved[$key]=[Environment]::GetEnvironmentVariable($key)}
try{
    $env:GRIP_EXTENDED='1'
    $env:GRIP_CONTINUITY=$null
    $env:GRIP_DEGREES=$null
    & "$PSScriptRoot/CheckPairedGrip.ps1"
    $env:GRIP_CONTINUITY='1'
    $steps=if($Stress){'6','-6','8','-8'}else{'0.5','-0.5','1','-1','2','-2','4','-4'}
    $failures=@()
    foreach($step in $steps){
        $env:GRIP_DEGREES=$step
        try{ & "$PSScriptRoot/CheckPairedGrip.ps1" }
        catch{ $failures+=$step; Write-Warning "$step degrees failed. $_" }
    }
    if($failures.Count){throw "Grip sweep failed at $($failures -join ', ') degrees"}
}finally{
    foreach($key in $keys){[Environment]::SetEnvironmentVariable($key,$saved[$key])}
}
