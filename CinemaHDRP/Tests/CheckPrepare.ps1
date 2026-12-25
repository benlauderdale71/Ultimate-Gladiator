# Exercise staging on tiny stand-ins. No Unity process or real assets needed.
$ErrorActionPreference='Stop'
$base=[IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$fixture=Join-Path $base "JadeStageTest-$([guid]::NewGuid())"
$project="$fixture/CinemaHDRP"
$source="$fixture/Unity/Assets"
function Add-StageFixture([string]$path,[string]$value='fixture'){
    $null=New-Item -ItemType Directory -Force -Path (Split-Path $path)
    Set-Content -LiteralPath $path -Value $value -NoNewline
}
function Assert-StageRefusal([string]$pattern,[switch]$DryRun){
    try {& "$project/Prepare.ps1" -Check:$DryRun 6>$null 3>$null}
    catch{
        if($_.Exception.Message -notmatch $pattern){throw}
        return
    }
    throw "Missing staging refusal for $pattern"
}
try{
    Add-StageFixture "$project/ProjectSettings/ProjectVersion.txt"
    Add-StageFixture "$project/Assets/csc.rsp" '-define:JADE_HDRP'
    Add-StageFixture "$project/Assets/Resources/LitVariants/Groom.mat" 'user material'
    Add-StageFixture "$source/Scripts/Sample.cs" 'first'
    Add-StageFixture "$source/Resources/Look.shader" 'normal'
    Add-StageFixture "$source/Resources/Arenas/1.bytes"
    Add-StageFixture "$source/Resources/Arenas/2.bytes"
    Add-StageFixture "$source/Scenes/Gladiators.unity"
    Add-StageFixture "$source/Scenes/Gladiators.unity.meta"
    foreach($id in @('viking','samurai')+(0..19|Where-Object {$_ -notin 1,3})){
        Add-StageFixture "$fixture/work/heroes9/$id.glb"
    }
    foreach($id in 1..94){Add-StageFixture "$source/StreamingAssets/Expansion/$id.bytes"}
    Copy-Item -LiteralPath "$(Split-Path $PSScriptRoot)/Prepare.ps1" -Destination $project
    Assert-StageRefusal 'out of date' -DryRun
    if((Test-Path "$project/Logs") -or (Test-Path "$project/Assets/Shared")){throw 'Check mode modified the fixture'}
    & "$project/Prepare.ps1" 6>$null
    & "$project/Prepare.ps1" -Check
    if(Test-Path "$project/Assets/Shared/Resources/Arenas/2.bytes"){throw 'Non-courtyard arena copied'}
    Add-StageFixture "$project/Assets/Shared/Resources/Arenas/2.bytes"
    & "$project/Prepare.ps1" -Check
    $from="$source/Scripts/Sample.cs"
    $to="$project/Assets/Shared/Scripts/Sample.cs"
    $initial=(Get-Item -LiteralPath $from).LastWriteTimeUtc
    Add-StageFixture $from 'later'
    (Get-Item -LiteralPath $from).LastWriteTimeUtc=$initial
    Assert-StageRefusal 'out of date' -DryRun
    Add-StageFixture "$project/Temp/UnityLockfile"
    Assert-StageRefusal 'UnityLockfile'
    if((Get-Content $to -Raw) -ne 'first'){throw 'Dry run or locked staging changed output'}
    Remove-Item -LiteralPath "$project/Temp/UnityLockfile"
    & "$project/Prepare.ps1"
    if((Get-Content $to -Raw) -ne 'later'){throw 'Missed same-size, same-time change'}
    Add-StageFixture "$project/Assets/Shared/Scripts/Old.cs"
    Assert-StageRefusal 'unexpected'
    Add-StageFixture $to 'final'
    Add-StageFixture "$source/Resources/Look.shader" 'change'
    Remove-Item -LiteralPath "$project/Assets/Shared/Scripts/Old.cs"
    Assert-StageRefusal 'unexpected'
    if((Get-Content $to -Raw) -ne 'final' -or
       (Get-Content "$project/Assets/Shared/Resources/Look.shader" -Raw) -ne 'normal' -or
       (Get-Content "$project/Assets/Resources/LitVariants/Groom.mat" -Raw) -ne 'user material'){
        throw 'Conflict changed local files or allowed a partial update'
    }
    Write-Host 'Staging simulation passed, including same-size changes, lockfile, local edits and orphaned scripts.'
}finally{
    $resolved=(Resolve-Path -LiteralPath $fixture).Path
    if((Split-Path $resolved) -ne $base.TrimEnd('\','/') -or (Split-Path $resolved -Leaf) -notlike 'JadeStageTest-*'){
        throw "Unexpected fixture path $resolved"
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
