# Compile the current game sources against the last imported HDRP editor
# references, without staging Assets/Shared or starting an editor session.
param([string]$EditorData=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Split-Path $PSScriptRoot)
try {
    $version=(Get-Content -LiteralPath ../Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
    if(!$EditorData){$EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"}
    $sdk="$EditorData/DotNetSdk"
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" |Select-Object -Last 1
    $response=Get-ChildItem -LiteralPath Library/Bee -Recurse -Filter Assembly-CSharp.rsp -File |
        Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if(!$response -or !$compiler){throw 'This test requires an imported CinemaHDRP project and the matching Unity SDK.'}
    # Only borrow references and compiler symbols. Do not use editor outputs,
    # stale script paths, analyzer DLLs or any nested command-line switches.
    $flags=Get-Content -LiteralPath $response.FullName |
        Where-Object {$_ -match '^-r:"[^"]+\.dll"$|^-define:[A-Za-z0-9_]+$'}
    if($flags -notcontains '-define:JADE_HDRP' -or $flags -notcontains '-define:UNITY_EDITOR'){
        throw 'Expected the imported Jade Gate editor response file.'
    }
    $scripts=@(Get-ChildItem -LiteralPath ../Unity/Assets/Scripts -File -Recurse -Filter '*.cs') +
             @(Get-ChildItem -LiteralPath Assets -File -Filter '*.cs')
    $out='Logs/JadeLogic'
    $null=New-Item -ItemType Directory -Path $out -Force
    $flags + @($scripts | ForEach-Object {'"'+$_.FullName+'"'}) |
        Set-Content -LiteralPath "$out/Shared.rsp" -Encoding utf8
    & "$sdk/dotnet.exe" $compiler.FullName /target:library /nostdlib /langversion:9 /nologo /nowarn:0649,0414,0169,1701,1702 "/out:$out/JadeShared.dll" "@$out/Shared.rsp"
    if($LASTEXITCODE){throw 'HDRP shared script compilation failed'}
    Write-Host "Compiled $($scripts.Count) game and Jade scripts with JADE_HDRP and imported editor references."
}finally{Pop-Location}
