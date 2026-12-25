# Exercise the production hand repair with the shipped Imperial Guard scan.
param([string]$EditorData=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$EditorData){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $sdk="$EditorData/DotNetSdk"
    $engine="$EditorData/Managed/UnityEngine"
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $refs=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
    if(!$compiler -or !$refs){throw 'Unity .NET SDK missing. Set UNITY_EDITOR_DATA.'}
    $dest='Unity/Logs/ImperialHands'
    $null=New-Item -ItemType Directory -Path $dest -Force
    Get-ChildItem "$($refs.FullName)/*.dll","$engine/UnityEngine.*.dll" |
        ForEach-Object { '/reference:"'+$_.FullName+'"' } | Set-Content -Encoding UTF8 "$dest/refs.rsp"
    $sources=Get-ChildItem -LiteralPath Unity/Assets/Scripts -Filter '*.cs' | ForEach-Object { $_.FullName }
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /nowarn:0649,0414 /define:UNITY_STANDALONE_WIN /target:exe /main:Gladiators.ImperialHandsTest "/out:$dest/Test.dll" "@$dest/refs.rsp" @sources work/unity/tests/ImperialHandsTest.cs
    if($LASTEXITCODE){throw 'Imperial Guard test compilation failed'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII "$dest/Test.runtimeconfig.json"
    & "$sdk/dotnet.exe" "$dest/Test.dll" $engine
    if($LASTEXITCODE){throw 'Imperial Guard hand validation failed'}
} finally { Pop-Location }
