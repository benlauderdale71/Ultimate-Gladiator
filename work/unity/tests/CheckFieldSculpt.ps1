# Validate the complete non-Sumo field cast using the real geometry and depth maps.
param([string]$Data=$env:UNITY_EDITOR_DATA,[string]$CompareSource)
$ErrorActionPreference='Stop'
$oldMono=$env:MONO_PATH
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$Data){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $dest='Unity/Logs/FieldSculpt'
    $null=New-Item -ItemType Directory -Path $dest -Force
    $mono="$Data/MonoBleedingEdge"
    Get-ChildItem "$mono/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$dest/refs.rsp"
    $env:MONO_PATH="$Data/Managed/UnityEngine"
    $compiler=(Get-ChildItem "$Data/DotNetSdk/sdk/8.*/Roslyn/bincore/csc.dll"|Select-Object -Last 1).FullName
    $extra=@()
    if($CompareSource){
        $baseline=Get-Content -LiteralPath $CompareSource -Raw
        $baseline=$baseline.Replace('partial class FieldBody','partial class PreviousFit').Replace('static void FitFieldSurface(', 'internal static void FitFieldSurface(')
        $baseline|Set-Content "$dest/PreviousFit.cs" -Encoding utf8
        $extra=@('/define:COMPARE_FIT',"$dest/PreviousFit.cs")
    }
    & "$Data/DotNetSdk/dotnet.exe" $compiler /nologo /optimize+ /nostdlib /target:exe "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll" "/out:$dest/Test.exe" "@$dest/refs.rsp" "/reference:$Data/Managed/UnityEngine/UnityEngine.CoreModule.dll" Unity/Assets/Scripts/FieldSculpt.cs work/unity/tests/FieldSculptTest.cs @extra
    if($LASTEXITCODE){throw 'FieldSculpt test compilation failed'}
    & "$mono/bin/mono.exe" "$dest/Test.exe"
    if($LASTEXITCODE){throw 'FieldSculpt test failed'}
} finally { $env:MONO_PATH=$oldMono;Pop-Location }
