param([ValidateSet('Windows','CombatPreview','RosterPreview','QualityPreview')][string]$Variant='Windows')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$build = Join-Path $root "Unity/Builds/$Variant"
$exe = Join-Path $build 'Gladiators.exe'
$maps = Join-Path $build 'Gladiators_Data/StreamingAssets/Fighters'
if (!(Test-Path -LiteralPath $exe)) { throw "Build $Variant in the Gladiators menu first." }
foreach ($id in 0..19) {
    $model = switch ($id) { 1 {'samurai'} 3 {'viking'} default { "$id" } }
    $src = Join-Path $root "work/heroes9/$model.glb"
    $dst = Join-Path $maps "$model.glb"
    if ((Get-FileHash -LiteralPath $src).Hash -ne (Get-FileHash -LiteralPath $dst).Hash) {
        throw "Packaged model differs from original for $model"
    }
}
Write-Output 'Verified all 20 packaged model files by SHA-256.'
$name=if($Variant -eq 'Windows'){'GladiatorsVerification.log'}else{"${Variant}Verification.log"}
$log = Join-Path $root "Unity/Logs/$name"
$null = New-Item -Path (Split-Path $log) -ItemType Directory -Force
$player = Start-Process -FilePath $exe -WorkingDirectory $build -ArgumentList @(
    '-batchmode','-screen-fullscreen','0','-screen-width','960','-screen-height','540',
    '-noaudio','-gladiatorsVerify','-logFile',('"' + $log + '"')
) -WindowStyle Hidden -PassThru
if (!$player.WaitForExit(300000)) {
    $player.Kill()
    throw "Verification timed out. See $log"
}
Get-Content -LiteralPath $log | Select-String 'verified fighter|GLADIATORS_VERIFY|Exception|failed:|Shader error'
if ($player.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'GLADIATORS_VERIFY_COMPLETE errors=0' -Quiet)) {
    throw "Player verification failed with exit $($player.ExitCode). See $log"
}
