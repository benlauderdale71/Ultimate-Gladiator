param(
    [string]$EditorData='C:/Program Files/Unity/Hub/Editor/6000.5.7f1/Editor/Data'
)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    $dir="Unity/Logs/PeerTable-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
    $null=New-Item $dir -ItemType Directory
    $sdk=Join-Path $EditorData 'DotNetSdk'
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -First 1
    $refs=Get-ChildItem "$sdk/shared/Microsoft.NETCore.App/8.*" -Directory | Select-Object -First 1
    Get-ChildItem "$($refs.FullName)/*.dll" | Where-Object {
        $_.BaseName -notlike '*.Native' -and $_.BaseName -match '^(System\.|netstandard)'
    } | ForEach-Object {'/reference:"'+$_.FullName+'"'} | Set-Content -Encoding UTF8 "$dir/refs.rsp"
    $sources='Duel','CombatBook','CombatCommands','MatchTrials','Bloodlines','FieldAccounts' |
        ForEach-Object { "Unity/Assets/Scripts/$_.cs" }
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /nowarn:0649 /target:exe /main:Gladiators.RivalTable "/out:$dir/Balance.dll" "@$dir/refs.rsp" @sources "$PSScriptRoot/ExpansionTest.cs" "$PSScriptRoot/RivalTable.cs"
    if($LASTEXITCODE){throw 'Trial harness compilation failed'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII "$dir/Balance.runtimeconfig.json"
    & "$sdk/dotnet.exe" "$dir/Balance.dll" "$dir/picks.csv"
    if($LASTEXITCODE){throw 'Rival table failed'}
    $controls=Get-Content 'Unity/Assets/Scripts/DesktopControls.cs' -Raw
    $values=[regex]::Match($controls,'trialPeers=\{([^}]+)').Groups[1].Value -replace '\s',''
    if($values -ne ((Get-Content "$dir/picks.csv") -join ',')){throw "Trial recommendations stale. See $dir/picks.csv"}
    Write-Output 'All 114 recommendations match the live trial engine.'
} finally { Pop-Location }
