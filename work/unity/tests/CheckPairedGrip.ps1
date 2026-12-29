# Check synchronized pair playback and compare palm fit across pose and size
# variations. Uses Unity's managed assemblies without starting an Editor.
param([string]$EditorData=$env:UNITY_EDITOR_DATA, [string]$ReferenceView,[string]$ReferenceBody,
      [scriptblock]$RunCases)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$EditorData){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    $sdk="$EditorData/DotNetSdk"
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $refs=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
    if(!$compiler -or !$refs){throw 'Unity .NET SDK missing'}
    $output="Unity/Logs/PairedGrip/$PID"
    $null=New-Item -ItemType Directory -Force -Path $output
    $engine="$EditorData/Managed/UnityEngine"
    Get-ChildItem "$($refs.FullName)/*.dll","$engine/UnityEngine.*.dll" |
        ForEach-Object {'/reference:"'+$_.FullName+'"'} | Set-Content -Encoding UTF8 "$output/references.rsp"
    $sources=Get-ChildItem Unity/Assets/Scripts -Filter '*.cs' | ForEach-Object { $_.FullName }
    $defines='/define:UNITY_STANDALONE_WIN'
    if($ReferenceView){
        if(!$ReferenceBody){throw 'Supply FieldBody.cs and FighterView.cs from the same baseline.'}
        $sources=@($sources | Where-Object {[IO.Path]::GetFileName($_) -ne 'FieldBody.cs'})+@($ReferenceBody)
        $defines+=',REFERENCE_VIEW'
        $sources=@($sources | Where-Object {[IO.Path]::GetFileName($_) -ne 'FighterView.cs'})+@($ReferenceView)
    }
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /nowarn:0649,0414 $defines /target:exe /main:Gladiators.PairedGripTest "/out:$output/Test.dll" "@$output/references.rsp" @sources "$PSScriptRoot/PairedGripTest.cs"
    if($LASTEXITCODE){throw 'Cannot compile contact test'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -Encoding ASCII "$output/Test.runtimeconfig.json"
    # Keep each case in its own process. A single build pins every sweep
    # to the same source and avoids recompiling the game for each angle.
    $run={
        & "$sdk/dotnet.exe" "$output/Test.dll" $engine
        if($LASTEXITCODE){throw 'Contact test failed'}
    }.GetNewClosure()
    if($RunCases){& $RunCases $run}else{& $run}
} finally { Pop-Location }
