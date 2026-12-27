# Compare only the post-process on the local GPU. This uses a previously
# captured UHD frame and synthetic depth plates, never a claimed game FPS.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Frame,
    [string]$Base='d6793f9',
    [string]$FFmpeg='ffmpeg.exe',
    [string]$Compiler,
    [string]$DeveloperTools,
    [string]$Data=$env:UNITY_EDITOR_DATA
)
$ErrorActionPreference='Stop'
$inputImage=(Get-Item -LiteralPath $Frame).FullName
$explicitEncoder=$PSBoundParameters.ContainsKey('FFmpeg')
$encoder=Get-Command $FFmpeg -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if(!$encoder -and $explicitEncoder){throw "Missing requested FFmpeg executable: $FFmpeg"}
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$Data){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    if(!$Compiler){$Compiler=(Get-ChildItem 'C:/Program Files (x86)/Windows Kits/10/bin/*/x64/fxc.exe' | Sort-Object FullName | Select-Object -Last 1).FullName}
    if(!$DeveloperTools){$DeveloperTools=(Get-ChildItem 'C:/Program Files/Microsoft Visual Studio/*/*/VC/Auxiliary/Build/vcvars64.bat' | Sort-Object FullName | Select-Object -Last 1).FullName}
    if(!$Compiler -or !$DeveloperTools){throw 'Install Windows SDK and C++ build tools'}
    $dst='Unity/Logs/LensComparison'
    $null=New-Item -ItemType Directory -Path $dst -Force
    $file='Unity/Assets/Resources/FilmLens.shader'
    $rev=(git rev-parse --verify --end-of-options "$Base^{commit}")
    if($LASTEXITCODE){throw 'Unknown comparison revision'}
    foreach($name in 'old','new'){
        $source=if($name -eq 'old'){ (git show ($rev+':'+$file)) -join [Environment]::NewLine }else{Get-Content $file -Raw}
        $code=[regex]::Match($source,'(?s)CGPROGRAM(.*?)ENDCG').Groups[1].Value
        ($code -replace '(?m)^\s*#pragma[^\n]*','') | Set-Content -Encoding ascii "$dst/$name.hlsl"
        & $Compiler /nologo /Gec /O3 /T ps_5_0 /E grade /D SHADER_API_D3D11=1 /D SHADER_STAGE_FRAGMENT=1 /D SHADER_TARGET=40 /I "$Data/Resources/CGIncludes" /Fo "$dst/$name.dxbc" /Fc "$dst/$name.asm" "$dst/$name.hlsl" | Out-Null
        if($LASTEXITCODE){throw 'Cannot compile grade shader'}
        $asm=Get-Content "$dst/$name.asm" -Raw
        $layout=@{_MainTex_TexelSize=32;_Lens=48;_Grade=64;_ZBufferParams=112}
        foreach($k in $layout.Keys){
            if($asm -notmatch "$k;\s+// Offset:\s+$($layout[$k])\s"){throw "Update the GPU harness binding for $k"}
        }
        foreach($binding in '_MainTex +sampler.* s0 ','_CameraDepthTexture +sampler.* s1 ','_CameraDepthTexture +texture.* t0 ','_MainTex +texture.* t1 ','\$Globals +cbuffer.* cb0 ','UnityPerCamera +cbuffer.* cb1 '){
            if($asm -notmatch $binding){throw "Unexpected shader binding $binding"}
        }
    }
    Set-Location -LiteralPath $dst
    if($encoder){
        & $encoder.Source -loglevel error -i $inputImage -frames:v 1 -pix_fmt rgba -f rawvideo -y input.rgba
    }else{
        # Use the already installed project image decoder on machines with
        # no FFmpeg command. Never silently scale a non-UHD benchmark input.
        node -e "require('sharp')(process.argv[1]).toColourspace('srgb').ensureAlpha().raw().toBuffer({resolveWithObject:true}).then(({data,info})=>{if(info.width!==3840||info.height!==2160||info.channels!==4)throw Error('Expected 3840 x 2160 RGBA');require('fs').writeFileSync('input.rgba',data)}).catch(e=>{console.error(e);process.exitCode=1})" $inputImage
    }
    if($LASTEXITCODE){throw 'Frame conversion failed'}
    $build='call "'+$DeveloperTools+'" >NUL && cl.exe /nologo /EHsc /std:c++17 /O2 "'+$PSScriptRoot+'\LensBench.cpp" d3d11.lib d3dcompiler.lib'
    & $env:ComSpec /d /c $build
    if($LASTEXITCODE){throw 'Bench compilation failed'}
    & ./LensBench.exe input.rgba
    if($LASTEXITCODE){throw 'GPU comparison failed'}
} finally {Pop-Location}
