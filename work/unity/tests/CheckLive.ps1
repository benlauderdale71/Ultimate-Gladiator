$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    $sdk='C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Data\DotNetSdk'
    $dlls=Get-ChildItem "$sdk\shared\Microsoft.NETCore.App\8.0.21\*.dll" | Where-Object { $_.BaseName -notlike "*.Native" -and $_.BaseName -match '^(System\.|netstandard)' } | ForEach-Object { '/reference:"'+$_.FullName+'"' }
    $dlls | Set-Content -Encoding UTF8 Unity/Logs/LiveTest.rsp
    & "$sdk\dotnet.exe" "$sdk\sdk\8.0.318\Roslyn\bincore\csc.dll" /nologo /optimize+ /nowarn:0649 /target:exe /main:Gladiators.LiveTest /out:Unity/Logs/LiveTest.dll '@Unity/Logs/LiveTest.rsp' Unity/Assets/Scripts/Duel.cs Unity/Assets/Scripts/CombatBook.cs Unity/Assets/Scripts/CombatCommands.cs Unity/Assets/Scripts/MatchTrials.cs Unity/Assets/Scripts/Bloodlines.cs Unity/Assets/Scripts/FieldAccounts.cs work/unity/tests/ExpansionTest.cs work/unity/tests/LiveTest.cs
    if($LASTEXITCODE){ throw 'Test compilation failed' }
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.21"}}}' | Set-Content -Encoding ASCII Unity/Logs/LiveTest.runtimeconfig.json
    & "$sdk\dotnet.exe" Unity/Logs/LiveTest.dll @args
    if($LASTEXITCODE){throw 'Roster test failed'}
} finally { Pop-Location }
