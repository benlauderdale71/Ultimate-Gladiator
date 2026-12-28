# Compile the production procedural animation code without launching Unity.
# Run again with -Source pointing at a saved Scripts folder for a baseline.
param([string]$Source="Unity/Assets/Scripts", [switch]$Baseline,
      [string]$EditorData=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$EditorData){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $sdk="$EditorData/DotNetSdk"
    $dotnet="$sdk/dotnet.exe"
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $refs=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
    if(!$compiler -or !$refs){throw 'Unity .NET SDK missing'}
    $output=if($Baseline){'Unity/Logs/MotionBaseline'}else{'Unity/Logs/MotionTest'}
    $null=New-Item -ItemType Directory -Force -Path $output
    $engine="$EditorData/Managed/UnityEngine"
    Get-ChildItem "$($refs.FullName)/*.dll","$engine/UnityEngine.*.dll" |
        ForEach-Object {'/reference:"'+$_.FullName+'"'} | Set-Content -Encoding UTF8 "$output/references.rsp"
    $sources=Get-ChildItem -LiteralPath $Source -Filter '*.cs' | ForEach-Object { $_.FullName }
    $symbols=if($Baseline){'/define:UNITY_STANDALONE_WIN'}else{'/define:UNITY_STANDALONE_WIN,DELIVERY'}
    & $dotnet $compiler.FullName /nologo /optimize+ /nowarn:0649,0414 $symbols /target:exe /main:Gladiators.CommandMotionTest "/out:$output/CommandMotion.dll" "@$output/references.rsp" @sources work/unity/tests/CommandMotionTest.cs work/unity/tests/GestureTest.cs work/unity/tests/ExpressionTest.cs
    if($LASTEXITCODE){throw 'Motion test compilation failed'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII "$output/CommandMotion.runtimeconfig.json"
    & $dotnet "$output/CommandMotion.dll" $engine "$output/contacts.csv" "$($Baseline.IsPresent)"
    if($LASTEXITCODE){throw 'Motion tests failed'}
} finally { Pop-Location }
