# No Editor launch. Use the same desktop SDK and sources as the game's own test suite.
param([string]$EditorData = $env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$unity=Join-Path (Split-Path $root) 'Unity'
$version=((Get-Content (Join-Path $unity 'ProjectSettings/ProjectVersion.txt') -First 1) -split ' ')[1]
if (!$EditorData) {
    $EditorData=if ($IsMacOS) {"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents"}
        elseif ($IsLinux) {"$HOME/Unity/Hub/Editor/$version/Editor/Data"}
        else {"$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"}
}
$sdk=Join-Path $EditorData 'DotNetSdk'
$dotnet=Join-Path $sdk $(if ($IsLinux -or $IsMacOS) {'dotnet'} else {'dotnet.exe'})
$compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
$refs=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
if (!$compiler -or !$refs) {throw 'Pass -EditorData with the path to Unity 6 Editor/Data.'}
$out=Join-Path $root 'Logs/JadeLogic'
$null=New-Item -ItemType Directory -Force -Path $out
Get-ChildItem "$($refs.FullName)/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
    Set-Content -Encoding UTF8 "$out/Jade.rsp"
& $dotnet $compiler.FullName /nologo /nowarn:0649 /optimize+ /target:exe /define:JADE_HDRP /define:JADE_LOGIC "/out:$out/Jade.dll" "@$out/Jade.rsp" "$unity/Assets/Scripts/Duel.cs" "$unity/Assets/Scripts/CombatBook.cs" "$unity/Assets/Scripts/CombatCommands.cs" "$root/Assets/JadeChoreography.cs" "$PSScriptRoot/JadeTest.cs"
if($LASTEXITCODE){throw 'Jade test compile failed'}
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
    Set-Content -Encoding ASCII "$out/Jade.runtimeconfig.json"
& $dotnet "$out/Jade.dll" "$unity/Assets/Resources/Roster.json"
if($LASTEXITCODE){throw 'Jade test failed'}
