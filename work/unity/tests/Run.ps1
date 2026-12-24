param([string]$EditorData = $env:UNITY_EDITOR_DATA)
$ErrorActionPreference = 'Stop'
# Use the compiler shipped with Unity. The Windows Framework compiler
# cannot parse the current Duel class. Keep the desktop serializer for
# compatibility with the browser comparison fixtures.
$project = (Resolve-Path (Join-Path $PSScriptRoot '../../../Unity')).Path
$version = (Get-Content "$project/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
if (!$EditorData) { $EditorData = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data" }
$sdk = Join-Path $EditorData 'DotNetSdk'
$compiler = Get-Item "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Sort-Object FullName | Select-Object -Last 1
$framework = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$refs = 'mscorlib','System','System.Core','System.Web.Extensions' | ForEach-Object { "/r:$framework\$_.dll" }
$null = New-Item -ItemType Directory -Force -Path "$project/Logs"
Push-Location -LiteralPath $PSScriptRoot
try {
    & node .\compare.js
    if ($LASTEXITCODE) { throw 'Browser scenario generation failed.' }
    foreach ($suite in 'Compare','DuelTest') {
        $exe = "$project/Logs/$suite.exe"
        & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /codepage:65001 /nostdlib @refs "/out:$exe" "$project/Assets/Scripts/Duel.cs" "$project/Assets/Scripts/CombatBook.cs" "$project/Assets/Scripts/CombatCommands.cs" "$suite.cs"
        if ($LASTEXITCODE) { throw "Compile failed for $suite" }
        & $exe
        if ($LASTEXITCODE) { throw "Failed checks in $suite" }
    }
} finally { Pop-Location }
