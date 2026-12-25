# Exercise the live melee dispatcher with controlled endpoints for both skeleton
# conventions. Uses Unity's managed assemblies without starting an Editor.
param([string]$EditorData=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$EditorData){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $sdk="$EditorData/DotNetSdk"
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $refs=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
    if(!$compiler -or !$refs){throw 'Unity .NET SDK missing'}
    $output='Unity/Logs/DeliveryContact'
    $null=New-Item -ItemType Directory -Force -Path $output
    $engine="$EditorData/Managed/UnityEngine"
    Get-ChildItem "$($refs.FullName)/*.dll","$engine/UnityEngine.*.dll" |
        ForEach-Object {'/reference:"'+$_.FullName+'"'} | Set-Content -Encoding UTF8 "$output/references.rsp"
    $sources=Get-ChildItem Unity/Assets/Scripts -Filter '*.cs' | ForEach-Object { $_.FullName }
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /nowarn:0649,0414 /define:UNITY_STANDALONE_WIN /target:exe /main:Gladiators.DeliveryContactTest "/out:$output/Test.dll" "@$output/references.rsp" @sources "$PSScriptRoot/DeliveryContactTest.cs"
    if($LASTEXITCODE){throw 'Cannot compile contact test'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII "$output/Test.runtimeconfig.json"
    & "$sdk/dotnet.exe" "$output/Test.dll" $engine
    if($LASTEXITCODE){throw 'Contact test failed'}
} finally { Pop-Location }
