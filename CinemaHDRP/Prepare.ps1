param(
    [string]$UnityEditor='C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Unity.exe',
    [Alias('DryRun')][switch]$Check,
    [switch]$EditorSync,
    [switch]$ScriptsOnly,
    [ValidatePattern('^[A-Za-z0-9_-]+\.shader$')][string[]]$KeepShader=@()
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$repo=Split-Path $root
$source=Join-Path $repo 'Unity'
$manifest="$root/Logs/JadeStage.sha256.json"
$prior=if(Test-Path -LiteralPath $manifest){Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json -AsHashtable}else{@{}}
$hashes=[ordered]@{}
$pending=[System.Collections.Generic.List[object]]::new()
$conflicts=[System.Collections.Generic.List[string]]::new()
$bootstrap=!(Test-Path -LiteralPath "$root/ProjectSettings/ProjectVersion.txt")
$lock="$root/Temp/UnityLockfile"
function Assert-JadeClosed {
    if(Test-Path -LiteralPath $lock){
        throw 'CinemaHDRP has a UnityLockfile. Close that project before staging. Use -Check for a read-only comparison.'
    }
}
if(($ScriptsOnly -or $KeepShader.Count) -and !$EditorSync){throw 'Filtering applies only to -EditorSync.'}
if($EditorSync){
    if($Check){throw 'Choose either -Check or -EditorSync.'}
    if($bootstrap -or !(Test-Path -LiteralPath $lock)){throw 'Editor sync requires an open, imported CinemaHDRP project.'}
}elseif(!$Check){Assert-JadeClosed}
if((Get-Content -LiteralPath "$root/Assets/csc.rsp" -Raw) -notmatch '(?m)^-define:JADE_HDRP\s*$'){
    throw 'Missing JADE_HDRP in CinemaHDRP/Assets/csc.rsp. Restore the compiler switch before staging shared code.'
}
function Get-JadeHash([string]$path){
    (Get-FileHash -Algorithm SHA256 -LiteralPath $path -ErrorAction Stop).Hash
}
# Existing checkouts predate the manifest. Only adopt a different file if
# the staged content is a published revision of this exact source path.
function Test-JadeRevision([string]$from,[string]$to){
    if(!(Get-Command git -ErrorAction SilentlyContinue)){return $false}
    $rel=[IO.Path]::GetRelativePath($repo,$from).Replace('\','/')
    $blob=git -C $repo hash-object "--path=$rel" -- $to 2>$null
    if($LASTEXITCODE){return $false}
    $entries=git -C $repo rev-list --objects HEAD -- $rel 2>$null
    return $LASTEXITCODE -eq 0 -and $entries -ccontains "$blob $rel"
}
function Test-JadeCode([string]$key){
    if($ScriptsOnly){return $key -cmatch '^Assets/Shared/Scripts/[A-Za-z0-9_-]+\.cs$'}
    if($key -like 'Assets/Shared/Resources/*' -and $KeepShader -contains (Split-Path -Leaf $key)){return $false}
    $key -cmatch '^Assets/Shared/(Scripts/[A-Za-z0-9_-]+\.cs|Resources/[A-Za-z0-9_-]+\.(shader|cginc))$'
}
function Add-JadeFile([string]$from,[string]$to){
    $key=[IO.Path]::GetRelativePath($root,$to).Replace('\','/')
    if($EditorSync -and !(Test-JadeCode $key)){return}
    $expected=Get-JadeHash $from
    $hashes.Add($key,$expected)
    $was=$null
    if(Test-Path -LiteralPath $to){
        $was=Get-JadeHash $to
        if($was -eq $expected){return}
        $known=if($prior.ContainsKey($key)){$prior[$key] -eq $was}else{Test-JadeRevision $from $to}
        if(!$known){
            $conflicts.Add($key)
            return
        }
    }
    $pending.Add([pscustomobject]@{From=$from; To=$to; Key=$key; Was=$was})
}
foreach($file in Get-ChildItem -LiteralPath "$source/Assets/Scripts" -Recurse -File){
    $rel=[IO.Path]::GetRelativePath("$source/Assets/Scripts",$file.FullName)
    Add-JadeFile $file.FullName "$root/Assets/Shared/Scripts/$rel"
}
foreach($file in Get-ChildItem -LiteralPath "$source/Assets/Resources" -Recurse -File){
    $rel=[IO.Path]::GetRelativePath("$source/Assets/Resources",$file.FullName)
    if($rel -match '^Arenas[\\/](?!1\.)'){continue}
    Add-JadeFile $file.FullName "$root/Assets/Shared/Resources/$rel"
}
foreach($id in @('viking','samurai')+(0..19|Where-Object {$_ -notin 1,3})){
    Add-JadeFile "$repo/work/heroes9/$id.glb" "$root/Assets/StreamingAssets/Fighters/$id.glb"
}
$expansion=Join-Path $root 'Assets/StreamingAssets/Expansion'
$cast=Get-ChildItem -LiteralPath "$source/Assets/StreamingAssets/Expansion" -Filter '*.bytes' -File
if($cast.Count -ne 94){throw "Expected 94 additional fitted fighters, found $($cast.Count)"}
foreach($model in $cast){Add-JadeFile $model.FullName (Join-Path $expansion $model.Name)}
Add-JadeFile "$source/Assets/Scenes/Gladiators.unity" "$root/Assets/Shared/JadeGate.unity"
Add-JadeFile "$source/Assets/Scenes/Gladiators.unity.meta" "$root/Assets/Shared/JadeGate.unity.meta"

# Unknown scripts would still compile after a rename. Never delete them, or
# import generated Unity metadata and HDRP-only materials into the mirror.
$extra=[System.Collections.Generic.List[string]]::new()
foreach($dir in @('Shared','StreamingAssets/Fighters','StreamingAssets/Expansion')){
    $area="$root/Assets/$dir"
    if(!(Test-Path -LiteralPath $area)){continue}
    foreach($item in Get-ChildItem -LiteralPath $area -File -Recurse){
        if($item.Extension -eq '.meta'){continue}
        $key=[IO.Path]::GetRelativePath($root,$item.FullName).Replace('\','/')
        if($EditorSync -and !(Test-JadeCode $key)){continue}
        if($hashes.Contains($key)){continue}
        # Older installs also staged other venues. Keep these outside the
        # courtyard mirror only when proven identical to an existing original.
        if($key -match '^Assets/Shared/Resources/Arenas/(\d+\.bytes)$'){
            $venue="$source/Assets/Resources/Arenas/$($Matches[1])"
            if((Test-Path -LiteralPath $venue) -and (Get-JadeHash $venue) -eq (Get-JadeHash $item.FullName)){
                Write-Host "UNCHANGED OPTIONAL  $key"
                continue
            }
        }
        $extra.Add($key)
    }
}
$missing=@($pending | Where-Object {!$_.Was}).Count
$changed=$pending.Count-$missing
$same=$hashes.Count-$pending.Count-$conflicts.Count
Write-Host "SHA-256 compared $($hashes.Count) files. $same identical, $changed outdated, $missing missing, $($conflicts.Count) local conflicts, $($extra.Count) extra."
foreach($entry in $pending){Write-Host ("{0} {1}" -f $(if($entry.Was){'OUTDATED'}else{'MISSING'}),$entry.Key)}
foreach($key in $conflicts){Write-Warning "LOCAL EDIT  $key"}
foreach($key in $extra){Write-Warning "UNMANAGED  $key"}
if($conflicts.Count -or $extra.Count){throw 'Resolve unexpected HDRP files first. No files were changed.'}
if($Check){
    if($bootstrap -or $pending.Count){throw 'HDRP staging is out of date. Check only, no files were changed.'}
    return
}
if($EditorSync){
    if($missing){throw 'Adding new files requires offline staging, including their Unity metadata.'}
    if(!$pending.Count){return}
    $token=[guid]::NewGuid().ToString('N')
    $package="$root/Logs/JadeStage-$token"
    $signal="$root/Logs/JadeStage.once"
    $null=New-Item -ItemType Directory -Path $package
    $rows=foreach($entry in $pending){
        $temp=Join-Path $package (Split-Path -Leaf $entry.To)
        Copy-Item -LiteralPath $entry.From -Destination $temp
        if((Get-JadeHash $temp) -ne $hashes[$entry.Key]){throw "Source changed during preparation of $($entry.Key)"}
        $entry.Key,$entry.Was,$hashes[$entry.Key] -join "`t"
    }
    $rows|Set-Content -LiteralPath "$package/plan.tsv" -Encoding utf8
    Set-Content -LiteralPath "$package/request" -Value $token -NoNewline
    # No editor-side assets are written by this process. The open editor
    # consumes a short-lived request only after checking its current state.
    [IO.File]::Move("$package/request",$signal)
    Write-Host "Requested editor staging in $package"
    $end=[DateTime]::UtcNow.AddSeconds(60)
    while(!(Test-Path -LiteralPath "$package/result.txt")){
        if([DateTime]::UtcNow -gt $end){throw "Editor request expired. See $package for status."}
        Start-Sleep -Milliseconds 300
    }
    $result=Get-Content -LiteralPath "$package/result.txt" -Raw
    if($result -notlike 'APPLIED *'){throw $result}
    foreach($entry in $pending){
        if((Get-JadeHash $entry.To) -ne $hashes[$entry.Key]){throw "Editor result differs for $($entry.Key)"}
        $prior[$entry.Key]=$hashes[$entry.Key]
    }
    $prior|ConvertTo-Json|Set-Content -LiteralPath $manifest -Encoding utf8
    Write-Host $result
    return
}
Assert-JadeClosed
if($bootstrap){
    $template=Join-Path (Split-Path $UnityEditor) 'Data\Resources\PackageManager\ProjectTemplates\com.unity.template.3d-high-end-17.0.7.tgz'
    if(!(Test-Path -LiteralPath $template)){throw "No HDRP project template in $UnityEditor"}
    if((Test-Path -LiteralPath "$root/ProjectSettings/ProjectSettings.asset") -or (Test-Path -LiteralPath "$root/Assets/Settings")){
        throw 'Partial HDRP template found. Preserve your settings and restore ProjectVersion.txt before staging.'
    }
    & tar -xf $template -C $root --strip-components 2 'package/ProjectData~/Assets/Settings' 'package/ProjectData~/Assets/Settings.meta' 'package/ProjectData~/ProjectSettings'
    if($LASTEXITCODE){throw 'Cannot extract the installed HDRP template'}
    $settings="$root/ProjectSettings/ProjectSettings.asset"
    $config=(Get-Content $settings -Raw) -replace '  productName: .*','  productName: Jade Gate' -replace '  companyName: .*','  companyName: Bloodlines' -replace '  activeInputHandler: .*','  activeInputHandler: 0' -replace '  runInBackground: 0','  runInBackground: 1' -replace '  m_ActiveColorSpace: 0','  m_ActiveColorSpace: 1'
    $config|Set-Content $settings -Encoding utf8
    Copy-Item "$source/ProjectSettings/ProjectVersion.txt" "$root/ProjectSettings/"
}
$null=New-Item -ItemType Directory -Force -Path "$root/Logs"
foreach($entry in $pending){
    Assert-JadeClosed
    $null=New-Item -ItemType Directory -Force -Path (Split-Path $entry.To)
    $temp="$root/Logs/JadeStage-$([guid]::NewGuid()).tmp"
    try {
        Copy-Item -LiteralPath $entry.From -Destination $temp
        if((Get-JadeHash $temp) -ne $hashes[$entry.Key]){throw "Source changed during staging of $($entry.Key)"}
        Assert-JadeClosed
        if($entry.Was){
            if((Get-JadeHash $entry.To) -ne $entry.Was){throw "Local edit during staging of $($entry.Key)"}
            [IO.File]::Replace($temp,$entry.To,[NullString]::Value)
        }else{
            [IO.File]::Move($temp,$entry.To)
        }
        if((Get-JadeHash $entry.To) -ne $hashes[$entry.Key]){throw "Stage verification failed for $($entry.Key)"}
    }finally{
        if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}
    }
}
$hashes|ConvertTo-Json|Set-Content -LiteralPath $manifest -Encoding utf8
Write-Host "Jade Gate staging verified. Updated $($pending.Count) files."
