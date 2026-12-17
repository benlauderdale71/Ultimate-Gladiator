$ErrorActionPreference = 'Stop'
$compiler = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Push-Location -LiteralPath $PSScriptRoot
try {
    & node .\compare.js
    if ($LASTEXITCODE) { throw 'Browser scenario generation failed.' }
    foreach ($suite in 'Compare','DuelTest') {
        & $compiler /nologo /optimize+ /codepage:65001 /r:System.Web.Extensions.dll "/out:$suite.exe" '..\..\..\Unity\Assets\Scripts\Duel.cs' "$suite.cs"
        if ($LASTEXITCODE) { throw "Compile failed for $suite" }
        & (Join-Path $PSScriptRoot "$suite.exe")
        if ($LASTEXITCODE) { throw "Failed checks in $suite" }
    }
} finally { Pop-Location }
