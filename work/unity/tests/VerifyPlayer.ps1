param([ValidateSet('Windows','CombatPreview','RosterPreview','QualityPreview','QualityPreviewQ12','Q12Candidate','Q12Final','QualityPreviewQ13','Q13Candidate','Q13Final','Q14Candidate','Q14Final','QualityPreviewQ14','Q15Candidate','QualityPreviewQ15','QualityPreviewQ16','QualityPreviewQ17b','QualityPreviewQ18','QualityPreviewQ19','QualityPreviewQ19b','QualityPreviewQ20','QualityPreviewQ20b','QualityPreviewQ20c','QualityPreviewQ20d','QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28','Q15Final')][string]$Variant='QualityPreview',
    [ValidateRange(15,600)][int]$StallSeconds=150,
    [ValidateRange(5,120)][int]$OverallMinutes=45,
    [ValidateSet('Auto','D3D11','D3D12')][string]$Api='Auto',
    [switch]$DetailedProof, [switch]$RestoreMaps, [switch]$RetryMaps, [switch]$ReserveMaps, [switch]$RequireFaces, [switch]$CastOnly, [switch]$LegacyOnly,
    [string]$ExpectedBuild='', [string]$LogDirectory='')
if($RestoreMaps -and (!$RetryMaps -or $Variant -notin @('QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28'))){throw 'Use -RestoreMaps with -RetryMaps and -CastOnly on Q23 or later.'}
if($RetryMaps){
    if($ReserveMaps -or !$CastOnly -or $Variant -notin @('QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28')){throw 'Use -RetryMaps with -CastOnly on Q21b or later without forced reserve.'}
    $ReserveMaps=$true
}
if($ReserveMaps -and ($Variant -notin @('QualityPreviewQ19','QualityPreviewQ19b','QualityPreviewQ20','QualityPreviewQ20b','QualityPreviewQ20c','QualityPreviewQ20d','QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28') -or !$CastOnly)){throw 'Use -CastOnly and a supported Q19 or newer build for reserve verification.'}
if($CastOnly -and $LegacyOnly){throw 'Choose a single verification mode.'}
$ErrorActionPreference = 'Stop'
# A replacement build can supersede a queued cast run. Only honour the
# marker in an explicitly selected evidence directory, for that variant.
# Stop before launching, never interrupt a running player or return success.
function Assert-VerificationRequested {
    if($LogDirectory -and (Test-Path -LiteralPath (Join-Path $LogDirectory "$Variant.cancel"))){
        throw "Cancelled $Variant verification by request in $LogDirectory"
    }
}
Assert-VerificationRequested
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
    if(!$LogDirectory){$LogDirectory=Join-Path $root 'Unity/Logs'}
    $dir=Join-Path $LogDirectory ($name+"-"+(Get-Date -Format yyyyMMdd-HHmmssfff))
    $null=New-Item -Path $dir -ItemType Directory
    $log=Join-Path $dir "player.log"
    $options=@('-batchmode','-screen-fullscreen','0','-screen-width','960','-screen-height','540',
        '-noaudio','-gladiatorsVerify','-logFile',('"' + $log + '"'))
    if($Cast){$options+='-verifyCast'}
    if($Cast -and $DetailedProof){
        if($Variant -notin @('QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28')){throw 'Detailed capture requires Q25 or newer'}
        $options+='-verifyDetailProof'
    }
    if($Api -ne 'Auto'){$options+="-force-$($Api.ToLowerInvariant())"}
    if($RestoreMaps){$options+='-verifyMapRestore'}
    if($RetryMaps){$options+='-verifyTextureRetry'}elseif($ReserveMaps){$options+='-reserveMaps'}
    Write-Output "Checking $name in $dir"
    $hostMemoryAvailable=$false
    try{
        . "$PSScriptRoot/HostMemory.ps1"
        $hostSample=[Gladiators.HostMemory]::Read()
        $hostMemoryAvailable=$true
        if($hostSample.AvailablePhysical -lt 1536MB -or $hostSample.AvailableCommit -lt 2GB){
            Write-Warning 'Windows memory is already below the full texture threshold. Some uploads may switch to reserve before the retry test.'
        }
    }catch{ Write-Warning "Windows memory counters unavailable. $_" }
    $startedUtc=[DateTime]::UtcNow
    $player=Start-Process -FilePath $exe -WorkingDirectory $build -ArgumentList $options -WindowStyle Hidden -PassThru
    $timer=[Diagnostics.Stopwatch]::StartNew()
    $mark=0
    $last='startup'
    $progressFile=Join-Path $dir 'progress.json'
    function Write-VerificationProgress([string]$state){
        [pscustomobject]@{build=$stamp;mode=$name;state=$state;checkpoint=$last;elapsedSeconds=[int]$timer.Elapsed.TotalSeconds;playerLog=$log} |
            ConvertTo-Json | Set-Content -LiteralPath "$progressFile.next" -Encoding utf8
        # Readers must never observe a partial progress document.
        if(Test-Path -LiteralPath $progressFile){
            [IO.File]::Replace("$progressFile.next",$progressFile,"$progressFile.previous")
        }else{
            [IO.File]::Move("$progressFile.next",$progressFile)
        }
    }
    Write-VerificationProgress 'running'
    # Sample only the launched process. The operating system peak includes
    # spikes between polls. Private bytes are sampled, not a VRAM measurement.
    $memoryPath=Join-Path $dir 'player-memory.csv'
    'seconds,working_set_bytes,peak_working_set_bytes,private_bytes,available_physical_bytes,available_commit_bytes' |
        Set-Content -LiteralPath $memoryPath -Encoding ascii
    $missedSamples=0
    $sampleFailures=0
    $retryAt=0
    while(!$player.WaitForExit(1500)){
        if($timer.Elapsed.TotalSeconds -ge $retryAt){
            try{
                $player.Refresh()
                if(!$player.HasExited){
                    $available=$null
                    $commit=$null
                    if($hostMemoryAvailable){
                        try{
                            $hostSample=[Gladiators.HostMemory]::Read()
                            $available=$hostSample.AvailablePhysical
                            $commit=$hostSample.AvailableCommit
                        }catch{ $hostMemoryAvailable=$false; Write-Warning "Host memory sampling stopped. $_" }
                    }
                    $sample=[string]::Join(',',@([int]$timer.Elapsed.TotalSeconds,$player.WorkingSet64,
                                                $player.PeakWorkingSet64,$player.PrivateMemorySize64,$available,$commit))
                    Add-Content -LiteralPath $memoryPath -Value $sample -Encoding ascii
                    if($missedSamples){
                        Write-Warning "Memory sampling resumed after $missedSamples failed attempts. The gap is unmeasured."
                        $missedSamples=0
                    }
                }
            }catch{
                # Pressure can prevent the monitor itself from allocating. Keep
                # monitoring player liveness and resume samples after pressure clears.
                $missedSamples++
                $sampleFailures++
                $retryAt=$timer.Elapsed.TotalSeconds+[Math]::Min(15,2*$missedSamples)
                if($missedSamples -eq 1){Write-Warning "Memory sample failed, retrying. $_"}
            }
        }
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
    if($sampleFailures){Write-Warning "Incomplete memory trace with $sampleFailures failed sample attempts. See $memoryPath"}
    $lines=Get-Content -LiteralPath $log
    if($Api -ne 'Auto'){
        $major=$Api.Substring(3)
        if(!($lines -match "^\s*Version:\s*Direct3D $major\b")){
            Write-VerificationProgress 'failed'
            throw "Expected $Api in $log"
        }
    }
    if($lines -match '^Could not allocate memory:|^OutOfMemoryException:'){
        Write-VerificationProgress 'out-of-memory'
        throw "Player ran out of memory at $last. Check concurrent jobs and available Windows commit space. See $log"
    }
    if(!$Cast -and ($lines -match '^(BASE|RESERVE)_MAPS fighter=')){
        Write-Warning "Reference run used fallback textures. Count only the full-map cast toward visual acceptance."
    }
    $lines | Select-String 'CAST_COMPLETE|GLADIATORS_VERIFY|Exception|failed:|Shader error'
    $marker=if($Cast){'^CAST_COMPLETE count=114 errors=0$'}else{'^GLADIATORS_VERIFY_COMPLETE errors=0$'}
    if($player.ExitCode -ne 0 -or !($lines -match $marker) -or ($lines -match '^Shader error|Exception:|^Gladiators verification failed')){
        Write-VerificationProgress 'failed'
        # Model diagnostics use the internal roster index. Texture records
        # use the fighter number shown in the guide, which can differ.
        if($Cast -and !$ReserveMaps){
            $reduced=@($lines | ForEach-Object {
                if($_ -match '^(?:BASE|RESERVE)_MAPS fighter=(\d+)$'){[int]$Matches[1]}
            } | Sort-Object -Unique)
            if($reduced.Count){
                Write-Warning "Reduced textures in full-quality run for fighter IDs [$($reduced -join ', ')]. See $memoryPath for Windows memory samples."
            }
        }
        throw "Player verification failed with exit $($player.ExitCode). See $log"
    }
    if($Cast){
        try {
            $compact=@($lines | Where-Object {$_ -match '^RESERVE_MAPS fighter='} | Sort-Object -Unique)
            if($RetryMaps){
                $ids=@($lines | Where-Object {$_ -match '^MAP_FAULT fighter=\d+$'} | Sort-Object -Unique)
                $missing=@(1..114 | Where-Object {"MAP_FAULT fighter=$_" -cnotin $ids})
                if($ids.Count -ne 114 -or $missing.Count){
                    throw "Expected 114 interrupted sets, saw $($ids.Count). Missing fighters [$($missing -join ', ')]. Check reserve activation and $memoryPath."
                }
                Write-Output "Second upload interruptions verified: $($ids.Count)"
            }
            $required=if($ReserveMaps){94}else{0}
            if($compact.Count -ne $required){throw "Expected $required reserve fighters, got $($compact.Count)"}
            if($Variant -in @('QualityPreviewQ20','QualityPreviewQ20b','QualityPreviewQ20c','QualityPreviewQ20d','QualityPreviewQ21b','QualityPreviewQ21c','QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28')){
                $baseCount=@($lines | Where-Object {$_ -match '^BASE_MAPS fighter='} | Sort-Object -Unique).Count
                $expectedBase=if($ReserveMaps){20}else{0}
                if($baseCount -ne $expectedBase){throw "Wrong base-map count $baseCount"}
                Write-Output "Original fighters on base maps: $baseCount"
            }
            Write-Output "Reserve fighters verified: $($compact.Count)"
            if($Variant -in @('QualityPreviewQ22','QualityPreviewQ22b','QualityPreviewQ23','QualityPreviewQ24','QualityPreviewQ25','QualityPreviewQ26','QualityPreviewQ27','QualityPreviewQ27b','QualityPreviewQ27c','QualityPreviewQ28')){
                & "$PSScriptRoot/CheckMapCoverage.ps1" -Build $build -PlayerLog $log -ReserveMaps:$ReserveMaps -RetryMaps:$RetryMaps -RestoreMaps:$RestoreMaps
            }
            & "$PSScriptRoot/CheckCastEvidence.ps1" -Folder $dir -StartedUtc $startedUtc -RequireFaces:$RequireFaces
        }catch{
            $last=$_.Exception.Message
            Write-VerificationProgress 'failed'
            throw
        }
    }
    $last=if($Cast){'114 roster entries and images verified'}else{'20 reference fighters verified'}
    Write-VerificationProgress 'passed'
}
. "$PSScriptRoot/PlayerTestGate.ps1"
$playerGate=Enter-GladiatorsPlayerTest -BuildName $Variant
try {
Assert-VerificationRequested
if(!$LegacyOnly){Invoke-PlayerVerification $true}
if(!$CastOnly){Invoke-PlayerVerification $false}
} finally {
    Exit-GladiatorsPlayerTest $playerGate
}
