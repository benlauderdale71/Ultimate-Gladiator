# Run the independent static poses and every signed guard step.
# Preserve the caller's environment even if a case fails.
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
    foreach($step in '0.5','-0.5','1','-1','2','-2','4','-4'){
        $env:GRIP_DEGREES=$step
        & "$PSScriptRoot/CheckPairedGrip.ps1"
    }
}finally{
    foreach($key in $keys){[Environment]::SetEnvironmentVariable($key,$saved[$key])}
}
