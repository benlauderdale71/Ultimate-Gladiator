param([string]$UnityEditor='C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Unity.exe')
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$source=Join-Path (Split-Path $root) 'Unity'
$template=Join-Path (Split-Path $UnityEditor) 'Data\Resources\PackageManager\ProjectTemplates\com.unity.template.3d-high-end-17.0.7.tgz'
if(!(Test-Path -LiteralPath $template)){throw "No HDRP project template in $UnityEditor"}
$null=New-Item -ItemType Directory -Force -Path "$root/Assets/Shared/Scripts","$root/Assets/Shared/Resources","$root/Assets/StreamingAssets/Fighters","$root/Logs"
if(!(Test-Path "$root/ProjectSettings/ProjectVersion.txt")){
    & tar -xf $template -C $root --strip-components 2 'package/ProjectData~/Assets/Settings' 'package/ProjectData~/Assets/Settings.meta' 'package/ProjectData~/ProjectSettings'
    if($LASTEXITCODE){throw 'Cannot extract the installed HDRP template'}
    $settings="$root/ProjectSettings/ProjectSettings.asset"
    $config=(Get-Content $settings -Raw) -replace '  productName: .*','  productName: Jade Gate' -replace '  companyName: .*','  companyName: Bloodlines' -replace '  activeInputHandler: .*','  activeInputHandler: 0' -replace '  runInBackground: 0','  runInBackground: 1' -replace '  m_ActiveColorSpace: 0','  m_ActiveColorSpace: 1'
    $config|Set-Content $settings -Encoding utf8
    Copy-Item "$source/ProjectSettings/ProjectVersion.txt" "$root/ProjectSettings/"
}
function Sync-JadeFile([string]$from,[string]$to){
    $info=Get-Item -LiteralPath $from
    $out=Get-Item -LiteralPath $to -ErrorAction SilentlyContinue
    if(!$out -or $out.LastWriteTimeUtc -ne $info.LastWriteTimeUtc -or $out.Length -ne $info.Length){
        Copy-Item -Force -LiteralPath $from -Destination $to
    }
}
foreach($file in Get-ChildItem -LiteralPath "$source/Assets/Scripts" -File){
    Sync-JadeFile $file.FullName "$root/Assets/Shared/Scripts/$($file.Name)"
}
foreach($file in Get-ChildItem -LiteralPath "$source/Assets/Resources" -Recurse -File){
    $rel=$file.FullName.Substring(("$source/Assets/Resources").Length+1)
    if($rel -match '^Arenas[\\/](?!1\.)'){continue}
    $out="$root/Assets/Shared/Resources/$rel"
    $folder=Split-Path $out
    if(!(Test-Path -LiteralPath $folder)){$null=New-Item -ItemType Directory -Path $folder -Force}
    Sync-JadeFile $file.FullName $out
}
foreach($id in @('viking','samurai')+(0..19|Where-Object {$_ -notin 1,3})){
    Sync-JadeFile "$(Split-Path $root)/work/heroes9/$id.glb" "$root/Assets/StreamingAssets/Fighters/$id.glb"
}
$expansion=Join-Path $root 'Assets/StreamingAssets/Expansion'
$null=New-Item -ItemType Directory -Force -Path $expansion
$cast=Get-ChildItem -LiteralPath "$source/Assets/StreamingAssets/Expansion" -Filter '*.bytes' -File
if($cast.Count -ne 94){throw "Expected 94 additional fitted fighters, found $($cast.Count)"}
foreach($model in $cast){ Sync-JadeFile $model.FullName (Join-Path $expansion $model.Name) }
Sync-JadeFile "$source/Assets/Scenes/Gladiators.unity" "$root/Assets/Shared/JadeGate.unity"
Sync-JadeFile "$source/Assets/Scenes/Gladiators.unity.meta" "$root/Assets/Shared/JadeGate.unity.meta"
Write-Host 'Jade Gate assets staged.'
