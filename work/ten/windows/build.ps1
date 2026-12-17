param([string] $Sdk = "$env:ProgramFiles\Microsoft Visual Studio\18\Community\Common7\IDE\PrivateAssemblies")
$ErrorActionPreference = 'Stop'
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
Push-Location -LiteralPath $PSScriptRoot
try {
    $env:TEMP = $PSScriptRoot
    $env:TMP = $PSScriptRoot
    $csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $core = "/reference:$Sdk\Microsoft.Web.WebView2.Core.dll"
    $flags = @('/nologo','/platform:x64','/optimize+','/codepage:65001')
    $app = @('/target:winexe','/win32manifest:app.manifest','/win32icon:GladiatorsBloodlinesOfWar.ico')
    New-Item -ItemType Directory -Path dist -Force | Out-Null
    & $csc @flags /out:Icon.exe Icon.cs
    if ($LASTEXITCODE) { throw 'Icon compiler failed' }
    & .\Icon.exe
    if ($LASTEXITCODE) { throw 'Icon generation failed' }
    & $csc @flags @app $core '/out:dist\Gladiators - Bloodlines of War.exe' Host.cs Loopback.cs
    if ($LASTEXITCODE) { throw 'Desktop compiler failed' }
    & $csc @flags @app /out:dist\Install.exe /reference:Microsoft.CSharp.dll Install.cs
    if ($LASTEXITCODE) { throw 'Setup compiler failed' }
    & $csc @flags $core /define:VERIFY /out:verify.exe Host.cs Loopback.cs
    if ($LASTEXITCODE) { throw 'Verification compiler failed' }
    & .\verify.exe
    if ($LASTEXITCODE) { throw 'Desktop self-test failed' }
    Copy-Item -LiteralPath .\Windows.txt -Destination .\dist\Windows.txt
    & $csc @flags /out:Smoke.exe Smoke.cs
    if ($LASTEXITCODE) { throw 'Distribution check compiler failed' }
    & .\Smoke.exe
    if ($LASTEXITCODE) { throw 'Distribution checks failed' }
} finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    Pop-Location
}
