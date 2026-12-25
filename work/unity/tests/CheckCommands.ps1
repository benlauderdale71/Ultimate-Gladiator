$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    $editorData=$env:UNITY_EDITOR_DATA
    if(!$editorData){
        $version=((Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1) -split ' ')[1]
        $editorData=Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Data"
    }
    $sdk=Join-Path $editorData 'DotNetSdk'
    $dotnet=Join-Path $sdk 'dotnet.exe'
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $refs=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
    if(!$compiler -or !$refs){throw 'Unity 6 .NET SDK missing. Set UNITY_EDITOR_DATA to the Editor/Data folder.'}
    $null=New-Item -ItemType Directory -Force -Path Unity/Logs
    Get-ChildItem "$($refs.FullName)/*.dll" | ForEach-Object {'/reference:"'+$_.FullName+'"'} |
        Set-Content -Encoding UTF8 Unity/Logs/CommandTest.rsp
    $sources=@('Duel','CombatBook','CombatCommands','MatchTrials','Bloodlines','FieldAccounts','MoveLedger') |
        ForEach-Object { "Unity/Assets/Scripts/$_.cs" }
    & $dotnet $compiler.FullName /nologo /optimize+ /nowarn:0649 /target:exe /main:Gladiators.CommandTest /out:Unity/Logs/CommandTest.dll '@Unity/Logs/CommandTest.rsp' @sources work/unity/tests/ExpansionTest.cs work/unity/tests/CommandTest.cs work/unity/tests/MoveLedgerTest.cs
    if($LASTEXITCODE){throw 'Command test compilation failed'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII Unity/Logs/CommandTest.runtimeconfig.json
    & $dotnet Unity/Logs/CommandTest.dll
    if($LASTEXITCODE){throw 'Command checks failed'}
} finally { Pop-Location }
