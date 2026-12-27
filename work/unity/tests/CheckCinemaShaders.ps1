# Compile the actual HLSL pass bodies against the installed Unity includes.
# This is a D3D shader test. ShaderLab import and frames still need the editor.
param([string]$Data=$env:UNITY_EDITOR_DATA, [string]$Compiler)
$ErrorActionPreference="Stop"
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try {
    if(!$Data){
        $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    }
    if(!$Compiler){
        $Compiler=(Get-ChildItem "C:/Program Files (x86)/Windows Kits/10/bin/*/x64/fxc.exe" | Sort-Object FullName | Select-Object -Last 1).FullName
    }
    if(!$Compiler){throw 'Windows SDK FXC missing'}
    $out="Unity/Logs/PassShaders"
    $src="Unity/Assets/Resources"
    $null=New-Item -ItemType Directory -Path $out -Force
    $tested=0
    foreach($shader in 'FieldPortrait','FilmStage','FilmLens','Faceguard','CinemaScenery','Fibres'){
        $programs=[regex]::Matches((Get-Content "$src/$shader.shader" -Raw),'(?s)CGPROGRAM(.*?)ENDCG')
        if(!$programs.Count){throw "No shader passes in $shader"}
        foreach($part in $programs){
            $code=$part.Groups[1].Value
            foreach($stage in 'vertex','fragment'){
                $entry=[regex]::Match($code,"#pragma $stage (\w+)").Groups[1].Value
                if(!$entry){throw "No $stage stage"}
                $profile=if($stage -eq 'vertex'){'vs_5_0'}else{'ps_5_0'}
                $keywords=@("SHADER_API_D3D11=1","UNITY_VERSION=600050","SHADER_TARGET=45","DIRECTIONAL=1","UNITY_PASS_FORWARDBASE=1","SHADER_STAGE_$($stage.ToUpperInvariant())=1")
                $file="$out/$shader-$entry"
                ($code -replace '(?m)^\s*#pragma[^\n]*','') | Set-Content -Encoding ascii "$file.hlsl"
                $variants=@('plain')
                if($entry -in 'portrait','frag'){$variants+= 'SHADOWS_SCREEN'}
                if($entry -eq 'portrait'){$variants+='GLADIATORS_REVIEW'}
                foreach($variant in $variants){
                    $defs=@($keywords | ForEach-Object {"/D$_"})
                    if($variant -ne 'plain'){$defs+="/D$variant=1"}
                    $result=& $Compiler /nologo /Gec /O3 /T $profile /E $entry @defs /I "$Data/Resources/CGIncludes" /I $src /Fo "$file-$variant.dxbc" /Fc "$file-$variant.asm" "$file.hlsl" 2>&1
                    if($LASTEXITCODE){$result | Select-Object -First 10; throw "Compile failed $entry $variant"}
                    $slots=Get-Content "$file-$variant.asm" -Tail 1
                    Write-Output "$shader $stage $entry $variant $slots"
                    $tested++
                }
            }
        }
    }
    if($tested -ne 20){throw "Unexpected count $tested"}
} finally { Pop-Location }
