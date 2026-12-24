# Offline test using the actual Sumo scan, Unity's managed math, and the
# production binding, torso subdivision and moving knit code.
param([string]$Data=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
$oldMono=$env:MONO_PATH
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$Data){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $dest='Unity/Logs/Rikishi'
    $null=New-Item -ItemType Directory -Path $dest -Force
    $cloth=Get-Content -LiteralPath Unity/Assets/Scripts/GarmentFit.cs -Raw
    $start=$cloth.IndexOf('int[] CleanShells(')
    $end=$cloth.IndexOf('struct Stitch {',$start)
    if($start -lt 0 -or $end -lt $start){throw 'Could not locate Sumo shell and belt methods'}
    $body=$cloth.Substring($start,$end-$start)
    "using UnityEngine; using System.Collections.Generic; namespace Gladiators { internal sealed partial class FighterView { sealed partial class FieldBody { $body } } }" |
        Set-Content -Encoding utf8 "$dest/Wrap.cs"
    $mono="$Data/MonoBleedingEdge"
    Get-ChildItem "$mono/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$dest/refs.rsp"
    $env:MONO_PATH="$Data/Managed/UnityEngine"
    $compiler=(Get-ChildItem "$Data/DotNetSdk/sdk/8.*/Roslyn/bincore/csc.dll"|Select-Object -Last 1).FullName
    & "$Data/DotNetSdk/dotnet.exe" $compiler /nologo /optimize+ /nostdlib /target:exe "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll" "/out:$dest/Test.exe" "@$dest/refs.rsp" "/reference:$Data/Managed/UnityEngine/UnityEngine.CoreModule.dll" Unity/Assets/Scripts/RikishiFit.cs "$dest/Wrap.cs" work/unity/tests/RikishiTest.cs
    if($LASTEXITCODE){throw 'Rikishi test compilation failed'}
    & "$mono/bin/mono.exe" "$dest/Test.exe"
    if($LASTEXITCODE){throw 'Rikishi test failed'}
} finally { $env:MONO_PATH=$oldMono;Pop-Location }
