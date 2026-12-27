param(
    [ValidateRange(0,2000000000)][int]$SeedBase=111111,
    [string]$EditorData='C:/Program Files/Unity/Hub/Editor/6000.5.7f1/Editor/Data',
    [ValidateRange(1,114)][int[]]$StudyPair,
    [ValidateRange(1,2000)][int]$Repetitions=300
)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    $dir="Unity/Logs/Balance-$SeedBase-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
    $null=New-Item $dir -ItemType Directory
    $sdk=Join-Path $EditorData 'DotNetSdk'
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -First 1
    $refs=Get-ChildItem "$sdk/shared/Microsoft.NETCore.App/8.*" -Directory | Select-Object -First 1
    Get-ChildItem "$($refs.FullName)/*.dll" | Where-Object {
        $_.BaseName -notlike '*.Native' -and $_.BaseName -match '^(System\.|netstandard)'
    } | ForEach-Object {'/reference:"'+$_.FullName+'"'} | Set-Content -Encoding UTF8 "$dir/refs.rsp"
    $sources='Duel','CombatBook','CombatCommands','MatchTrials','Bloodlines','FieldAccounts' |
        ForEach-Object { "Unity/Assets/Scripts/$_.cs" }
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /nowarn:0649 /target:exe /main:Gladiators.RosterBalance "/out:$dir/Balance.dll" "@$dir/refs.rsp" @sources "$PSScriptRoot/ExpansionTest.cs" "$PSScriptRoot/RosterBalance.cs"
    if($LASTEXITCODE){throw 'Balance harness compilation failed'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII "$dir/Balance.runtimeconfig.json"
    Write-Output "Seed base $SeedBase. Output in $dir"
    if($PSBoundParameters.ContainsKey('StudyPair')){
        if($StudyPair.Count -ne 2 -or $StudyPair[0] -eq $StudyPair[1]){throw 'Specify two different publication IDs'}
        & "$sdk/dotnet.exe" "$dir/Balance.dll" $dir $SeedBase $StudyPair[0] $StudyPair[1] $Repetitions
    }else{
        & "$sdk/dotnet.exe" "$dir/Balance.dll" $dir $SeedBase
    }
    if($LASTEXITCODE){throw "See $dir for balance regression details"}
} finally { Pop-Location }
