# Run the production swept-contact detector with Unity's own managed math.
# No Editor launch, project import, asset copy or scene is required.
param([string]$EditorData = $env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$unity=Join-Path (Split-Path $root) 'Unity'
$version=((Get-Content -LiteralPath (Join-Path $unity 'ProjectSettings/ProjectVersion.txt') -First 1) -split ' ')[1]
if (!$EditorData) {
    $EditorData=if ($IsMacOS) {"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents"}
        elseif ($IsLinux) {"$HOME/Unity/Hub/Editor/$version/Editor/Data"}
        else {"$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"}
}
$sdk=Join-Path $EditorData 'DotNetSdk'
$dotnet=Join-Path $sdk $(if ($IsLinux -or $IsMacOS) {'dotnet'} else {'dotnet.exe'})
$module=Join-Path $EditorData 'Managed/UnityEngine/UnityEngine.CoreModule.dll'
$compiler=Get-Item -Path "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" -ErrorAction SilentlyContinue | Select-Object -Last 1
$refs=Get-Item -Path "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" -ErrorAction SilentlyContinue | Select-Object -Last 1
if (!$compiler -or !$refs -or !(Test-Path -LiteralPath $module) -or !(Test-Path -LiteralPath $dotnet)) {
    throw 'Pass -EditorData pointing to the Unity 6 Editor/Data directory with the bundled .NET 8 SDK.'
}

# Add only the partial modifier to a disposable copy. This exposes the private
# detector to a second class declaration without changing its implementation.
$source=Get-Content -Raw -LiteralPath (Join-Path $root 'Assets/JadeSteel.cs')
$pattern='\binternal sealed class JadeSteel\b'
if ([regex]::Matches($source,$pattern).Count -ne 1) {throw 'Cannot identify the JadeSteel implementation.'}
$source=$source -replace $pattern,'internal sealed partial class JadeSteel'
$work=Join-Path $PSScriptRoot ('JadeSteel-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $work
try {
    Set-Content -LiteralPath "$work/Steel.cs" -Value $source -Encoding UTF8
    Copy-Item -LiteralPath $module -Destination "$work/UnityEngine.CoreModule.dll"
    $argsFile=Get-ChildItem -LiteralPath $refs.FullName -Filter '*.dll' | ForEach-Object {'-r:"'+$_.FullName+'"'}
    $argsFile+='-r:"'+$module+'"'
    $argsFile | Set-Content -Encoding UTF8 -LiteralPath "$work/Steel.rsp"
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII -LiteralPath "$work/Steel.runtimeconfig.json"
    & $dotnet $compiler.FullName /nologo /nowarn:0649 /optimize+ /target:exe /define:JADE_HDRP "/out:$work/Steel.dll" "@$work/Steel.rsp" "$work/Steel.cs" "$PSScriptRoot/JadeSteelTest.cs"
    if ($LASTEXITCODE) {throw 'JadeSteel test compilation failed.'}
    & $dotnet "$work/Steel.dll"
    if ($LASTEXITCODE) {throw 'JadeSteel detector test failed.'}
} finally {
    foreach ($name in 'Steel.cs','Steel.rsp','Steel.dll','Steel.runtimeconfig.json','UnityEngine.CoreModule.dll') {
        $file=Join-Path $work $name
        if (Test-Path -LiteralPath $file) {Remove-Item -LiteralPath $file -Force}
    }
    Remove-Item -LiteralPath $work
}
