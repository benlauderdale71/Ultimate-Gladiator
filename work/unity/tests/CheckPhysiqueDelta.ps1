# Test the silhouette field against all twenty original control cages.
param([string]$Data=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
$oldMono=$env:MONO_PATH
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$Data){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $dest='Unity/Logs/PhysiqueDelta'
    $null=New-Item -ItemType Directory -Path $dest -Force
    $old=git cat-file blob de4a6d55a6b98a402111cbe8b557e3a76d84ac69
    if($LASTEXITCODE){throw 'Q27c source unavailable'}
    $part=($old -join "`n")
    $part="using UnityEngine; namespace Gladiators { internal sealed partial class FighterView { "+$part.Substring($part.IndexOf('void FitPhysique('))
    $part.Replace('void FitPhysique(', 'void FitBaseline(') | Set-Content "$dest/Baseline.cs"
    $mono="$Data/MonoBleedingEdge"
    Get-ChildItem "$mono/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$dest/refs.rsp"
    $env:MONO_PATH="$Data/Managed/UnityEngine"
    $compiler=(Get-ChildItem "$Data/DotNetSdk/sdk/8.*/Roslyn/bincore/csc.dll"|Select-Object -Last 1).FullName
    & "$Data/DotNetSdk/dotnet.exe" $compiler /nologo /optimize+ /nostdlib /target:exe "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll" "/out:$dest/Test.exe" "@$dest/refs.rsp" "/reference:$Data/Managed/UnityEngine/UnityEngine.CoreModule.dll" Unity/Assets/Scripts/FighterPhysique.cs "$dest/Baseline.cs" work/unity/tests/PhysiqueDeltaTest.cs
    if($LASTEXITCODE){throw 'PhysiqueDelta test compilation failed'}
    & "$mono/bin/mono.exe" "$dest/Test.exe"
    if($LASTEXITCODE){throw 'PhysiqueDelta test failed'}
} finally { $env:MONO_PATH=$oldMono;Pop-Location }
