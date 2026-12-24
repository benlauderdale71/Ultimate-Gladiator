# Run the production skinning loop against the previous per-vertex solver.
param([string]$Reference='46c79c06ae4d0e88138fc3217be8f1783c292238',
      [string]$Data='C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Data')
$ErrorActionPreference='Stop'
$oldMono=$env:MONO_PATH
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    $dest='Unity/Logs/SkinPalette'
    $null=New-Item -ItemType Directory -Path $dest -Force
    $old=(git show "${Reference}:Unity/Assets/Scripts/FighterView.cs") -join "`n"
    if($LASTEXITCODE){throw 'Reference skin could not be loaded.'}
    $from=$old.IndexOf('static Vector3 SkinNormal(')
    $to=$old.IndexOf('ShapeLimbs();',$from)
    if($from -lt 0 -or $to -lt $from){throw 'Missing reference method.'}
    $reference=$old.Substring($from,$to-$from)
    "using UnityEngine; namespace Gladiators { internal sealed partial class FighterView { $reference } } }" |
        Set-Content -Encoding utf8 "$dest/Previous.cs"
    $mono="$Data/MonoBleedingEdge"
    Get-ChildItem "$mono/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$dest/refs.rsp"
    $env:MONO_PATH="$Data/Managed/UnityEngine"
    & "$Data/DotNetSdk/dotnet.exe" (Get-ChildItem "$Data/DotNetSdk/sdk/8.*/Roslyn/bincore/csc.dll"|Select-Object -Last 1).FullName /nologo /optimize+ /nostdlib /target:exe "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll" "/out:$dest/Palette.exe" "@$dest/refs.rsp" "/reference:$Data/Managed/UnityEngine/UnityEngine.CoreModule.dll" Unity/Assets/Scripts/SkinPalette.cs "$dest/Previous.cs" work/unity/tests/SkinPaletteTest.cs
    if($LASTEXITCODE){throw 'Palette compilation failed'}
    & "$mono/bin/mono.exe" "$dest/Palette.exe"
    if($LASTEXITCODE){throw 'Palette checks failed'}
} finally { $env:MONO_PATH=$oldMono;Pop-Location }
