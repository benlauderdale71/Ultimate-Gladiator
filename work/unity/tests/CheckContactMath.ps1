# Compare the exact contact solver against the earlier Jade Gate checkpoint.
# Use the same Unity vectors and Mono runtime. No scene or GPU is necessary.
param([string]$Reference='867487bd72584b9358e5a65e13558c632d23975d',
      [string]$Data='C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Data')
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    $root='Unity/Logs/ContactMath'
    $null=New-Item -Type Directory -Path $root -Force
    $src='Unity/Assets/Scripts/FilmContact.cs'
    $previous=(git show "${Reference}:$src") -join "`n"
    if($LASTEXITCODE){throw "Cannot read reference solver $Reference"}
    function Select-SurfaceCode([string]$raw){
        $start=$raw.IndexOf('internal sealed class FilmSurface')
        $end=$raw.IndexOf('internal Vector3 Mark(')
        if($start -lt 0 -or $end -le $start){throw 'Missing contact solver'}
        return 'using UnityEngine; namespace Gladiators {'+$raw.Substring($start,$end-$start)+'}}'
    }
    (Select-SurfaceCode $previous).Replace('FilmSurface','ReferenceSurface') | Set-Content -Encoding utf8 "$root/Reference.cs"
    Select-SurfaceCode (Get-Content -Raw $src) | Set-Content -Encoding utf8 "$root/Current.cs"
    Get-ChildItem "$Data/MonoBleedingEdge/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$root/References.rsp"
    $sdk=Join-Path $Data 'DotNetSdk'
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $managed="$Data/Managed/UnityEngine"
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /nowarn:0649 /target:exe "/out:$root/Queries.exe" "@$root/References.rsp" "/reference:$managed/UnityEngine.CoreModule.dll" "/reference:$Data/MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll" "$root/Reference.cs" "$root/Current.cs" "$PSScriptRoot/ContactMathTest.cs"
    if($LASTEXITCODE){throw 'Cannot compile contact test'}
    $oldPath=$env:MONO_PATH
    try{
        $env:MONO_PATH=$managed
        & "$Data/MonoBleedingEdge/bin/mono.exe" "$root/Queries.exe"
        if($LASTEXITCODE){throw 'Contact test failed'}
    }finally{$env:MONO_PATH=$oldPath}
}finally{Pop-Location}
