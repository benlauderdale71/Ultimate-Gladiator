# Exercise the production sample block with an injected allocation failure.
$ErrorActionPreference='Stop'
$script=Get-Content "$PSScriptRoot/VerifyPlayer.ps1" -Raw
$start=$script.IndexOf('if($timer.Elapsed.TotalSeconds -ge $retryAt)')
$end=$script.IndexOf('if(Test-Path -LiteralPath $log)', $start)
if($start -lt 0 -or $end -le $start){throw 'Cannot find memory sampling block'}
$step=[scriptblock]::Create($script.Substring($start,$end-$start))
$memoryPath=[IO.Path]::GetTempFileName()
try{
    $player=[pscustomobject]@{HasExited=$false;Calls=0;WorkingSet64=1;PeakWorkingSet64=2;PrivateMemorySize64=3}
    $player | Add-Member ScriptMethod Refresh {
        $this.Calls++
        if($this.Calls -le 2){throw [OutOfMemoryException]::new()}
    }
    $hostMemoryAvailable=$false
    $timer=[pscustomobject]@{Elapsed=$null}
    $retryAt=$missedSamples=$sampleFailures=0
    foreach($t in 0,1,2,3,4,5,6,7){
        $timer.Elapsed=[TimeSpan]::FromSeconds($t)
        . $step
    }
    if($sampleFailures -ne 2 -or $missedSamples -ne 0 -or $player.Calls -ne 4){throw 'Retry policy failed'}
    if(((Get-Content $memoryPath) -join '|') -ne '6,1,2,3,,|7,1,2,3,,'){throw 'Incorrect sample records'}
    'Two injected allocation failures, two valid subsequent samples, no fabricated measurements.'
}finally{Remove-Item -LiteralPath $memoryPath}
