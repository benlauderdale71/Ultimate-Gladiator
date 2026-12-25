# Run the pose and geometry code offline with Unity's managed maths.
param([string]$Data=$env:UNITY_EDITOR_DATA,[switch]$Stress)
$ErrorActionPreference='Stop'
$oldMono=$env:MONO_PATH
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$Data){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $dest='Unity/Logs/FaceRelief'
    $null=New-Item -ItemType Directory -Force -Path $dest
    $mono="$Data/MonoBleedingEdge"
    Get-ChildItem "$mono/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$dest/refs.rsp"
    $env:MONO_PATH="$Data/Managed/UnityEngine"
    $compiler=(Get-ChildItem "$Data/DotNetSdk/sdk/8.*/Roslyn/bincore/csc.dll"|Select-Object -Last 1).FullName
    $src='Unity/Assets/Scripts'
    & "$Data/DotNetSdk/dotnet.exe" $compiler /nologo /optimize+ /nostdlib /target:exe /define:JADE_HDRP /nowarn:0649 "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll" "/out:$dest/Test.exe" "@$dest/refs.rsp" "/reference:$Data/Managed/UnityEngine/UnityEngine.CoreModule.dll" "$src/FacialSurface.cs" "$src/RikishiFit.cs" "$src/FieldSculpt.cs" work/unity/tests/FaceReliefTest.cs
    if($LASTEXITCODE){throw 'Face relief test compilation failed'}
    if($Stress){& "$mono/bin/mono.exe" "$dest/Test.exe" --stress}
    else {& "$mono/bin/mono.exe" "$dest/Test.exe"}
    if($LASTEXITCODE){throw 'Face relief test failed'}
} finally { $env:MONO_PATH=$oldMono;Pop-Location }
