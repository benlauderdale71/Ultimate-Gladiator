param([ValidateSet('Windows','CombatPreview','RosterPreview','QualityPreview')][string]$Variant='QualityPreview',
    [ValidateRange(15,600)][int]$StallSeconds=150,
    [ValidateRange(5,120)][int]$OverallMinutes=45,
    [switch]$RequireFaces, [switch]$CastOnly, [switch]$LegacyOnly,
    [string]$ExpectedBuild='')
if($CastOnly -and $LegacyOnly){throw 'Choose a single verification mode.'}
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$build = Join-Path $root "Unity/Builds/$Variant"
$exe = Join-Path $build 'Gladiators.exe'
$maps = Join-Path $build 'Gladiators_Data/StreamingAssets/Fighters'
if (!(Test-Path -LiteralPath $exe)) { throw "Build $Variant in the Gladiators menu first." }
$stampFile=Join-Path $build 'build.txt'
if(Test-Path -LiteralPath $stampFile){$stamp=(Get-Content -LiteralPath $stampFile -Raw).Trim(); Write-Output "Player $stamp"}
$buildId=($stamp -split '  ',2)[0]
if($ExpectedBuild -and $ExpectedBuild -cne $buildId -and $ExpectedBuild -cne ($buildId -split ' / ')[-1]){throw "Wrong player build. Expected $ExpectedBuild in $stampFile"}
foreach ($id in 0..19) {
    $model = switch ($id) { 1 {'samurai'} 3 {'viking'} default { "$id" } }
    $src = Join-Path $root "work/heroes9/$model.glb"
    $dst = Join-Path $maps "$model.glb"
    if ((Get-FileHash -LiteralPath $src).Hash -ne (Get-FileHash -LiteralPath $dst).Hash) {
        throw "Packaged model differs from original for $model"
    }
}
Write-Output 'Verified all 20 packaged model files by SHA-256.'
function Invoke-PlayerVerification([bool]$Cast) {
    $name=if($Cast){"${Variant}Cast"}else{"${Variant}Verification"}
    $dir=Join-Path $root ("Unity/Logs/"+$name+"-"+(Get-Date -Format yyyyMMdd-HHmmssfff))
    $null=New-Item -Path $dir -ItemType Directory
    $log=Join-Path $dir "player.log"
    $options=@('-batchmode','-screen-fullscreen','0','-screen-width','960','-screen-height','540',
        '-noaudio','-gladiatorsVerify','-logFile',('"' + $log + '"'))
    if($Cast){$options+='-verifyCast'}
    Write-Output "Checking $name in $dir"
    $player=Start-Process -FilePath $exe -WorkingDirectory $build -ArgumentList $options -WindowStyle Hidden -PassThru
    $timer=[Diagnostics.Stopwatch]::StartNew()
    $mark=0
    $last='startup'
    $progressFile=Join-Path $dir 'progress.json'
    function Write-VerificationProgress([string]$state){
        [pscustomobject]@{build=$stamp;mode=$name;state=$state;checkpoint=$last;elapsedSeconds=[int]$timer.Elapsed.TotalSeconds;playerLog=$log} |
            ConvertTo-Json | Set-Content -LiteralPath $progressFile -Encoding utf8
    }
    Write-VerificationProgress 'running'
    while(!$player.WaitForExit(1500)){
        if(Test-Path -LiteralPath $log){
            $message=Get-Content -LiteralPath $log -Tail 1800 | Where-Object {$_ -match '^(CAST_(BEGIN|OK)|Gladiators verified fighter|GLADIATORS_VERIFY_START|PROFILES_COMPLETE|DRESS |READY |REGISTERED |ROUTE |PROJECTION )'} | Select-Object -Last 1
            if($message -and $message -ne $last){$mark=$timer.Elapsed.TotalSeconds;$last=$message;Write-VerificationProgress "running";Write-Output $last}
        }
        if($timer.Elapsed.TotalMinutes -gt $OverallMinutes -or $timer.Elapsed.TotalSeconds-$mark -gt $StallSeconds){
            Write-VerificationProgress 'timeout'
            if(!$player.HasExited){$player.Kill()}
            throw "Stopped at $last after $([int]$timer.Elapsed.TotalSeconds) seconds. See $log"
        }
    }
    if(!(Test-Path -LiteralPath $log)){
        $last='Player exited before writing the verification log'
        Write-VerificationProgress 'failed'
        throw "$last ($log)"
    }
    $lines=Get-Content -LiteralPath $log
    $lines | Select-String 'CAST_COMPLETE|GLADIATORS_VERIFY|Exception|failed:|Shader error'
    $marker=if($Cast){'^CAST_COMPLETE count=114 errors=0$'}else{'^GLADIATORS_VERIFY_COMPLETE errors=0$'}
    if($player.ExitCode -ne 0 -or !($lines -match $marker) -or ($lines -match '^Shader error|Exception:|^Gladiators verification failed')){
        Write-VerificationProgress 'failed'
        throw "Player verification failed with exit $($player.ExitCode). See $log"
    }
    if($Cast){
        $ids=@($lines | ForEach-Object {if($_ -match '^CAST_OK (\d+) hits=[1-9]\d* winner=-?\d+$'){[int]$Matches[1]}})
        if($ids.Count -ne 114 -or (Compare-Object (1..114) ($ids|Sort-Object -Unique))){Write-VerificationProgress 'failed';throw "Missing publication IDs in $log"}
        $folders=@("CastProof")
        if($RequireFaces -or (Test-Path (Join-Path $dir 'FaceProof'))){$folders+="FaceProof"}
        foreach($id in $ids){
          foreach($folder in $folders){
            $proof=Join-Path $dir ("$folder/{0:D3}.jpg" -f $id)
            if(!(Test-Path -LiteralPath $proof) -or (Get-Item -LiteralPath $proof).Length -lt 1000){
                $last="Missing render for fighter $id"
                Write-VerificationProgress 'failed'
                throw "Missing render $proof"
            }
          }
        }
    }
    $last=if($Cast){'114 roster entries and images verified'}else{'20 reference fighters verified'}
    Write-VerificationProgress 'passed'
}
if(!$LegacyOnly){Invoke-PlayerVerification $true}
if(!$CastOnly){Invoke-PlayerVerification $false}
