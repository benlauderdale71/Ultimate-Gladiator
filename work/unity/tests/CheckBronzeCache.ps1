# Compare the original per-frame formulas and the production cached cut.
# Measures only the small CPU geometry kernel, without drawing a frame.
param([string]$Reference='d9d3c352a750176682f41bbfb57188552d301fc0')
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try{
    $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
    $data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    $root='Unity/Logs/BronzeCache'
    $null=New-Item -ItemType Directory -Force -Path $root
    $before=(git show "${Reference}:Unity/Assets/Scripts/SpartanBronze.cs") -join "`n"
    if($LASTEXITCODE){throw 'Missing Q11e reference'}
    $after=Get-Content -Raw -LiteralPath Unity/Assets/Scripts/SpartanBronze.cs
    function Get-BronzeSection([string]$code,[string]$start,[string]$stop){
        $i=$code.IndexOf($start)
        $j=$code.IndexOf($stop,$i)
        if($i -lt 0 -or $j -le $i){throw "Missing section $start"}
        $code.Substring($i,$j-$i)
    }
    $layout=Get-BronzeSection $after 'const int GreaveRows' 'Mesh bronzeMesh'
    $legacy=(Get-BronzeSection $before 'void PoseBronze(' "`n    }").Replace('void PoseBronze(','void ReferencePose(')
    $current=Get-BronzeSection $after 'Vector4[] greaveCut' "`n    }"
    $plane=Get-BronzeSection (Get-Content -Raw Unity/Assets/Scripts/SpartanGrasp.cs) 'static Vector3 OnPlane(' 'Vector3 SetElbowPlane('
    @"
using System;
using System.Diagnostics;
using UnityEngine;
class BronzeTest {
    $layout
    $plane
    readonly Vector3[] armRoots=new Vector3[2],elbows=new Vector3[2];
    readonly Vector3[] bronzePoints=new Vector3[2*(LegCount+CapCount)];
    static float Bell(float x)=>Mathf.Exp(-x*x);
    $legacy
    $current
    static void Main()=>new BronzeTest().Run();
    void Run(){
        CutBronze();
        var r=new System.Random(192);
        float X()=>.3f*(float)r.NextDouble()-.15f;
        Vector3 V()=>new Vector3(X(),X(),X());
        var expected=new Vector3[bronzePoints.Length];
        double[] a=new double[96],b=new double[96];
        for(int frame=-16;frame<a.Length;frame++){
            for(int s=0;s<2;s++){
                armRoots[s]=new Vector3(0,1.2f,s==0?-.18f:.18f)+V();
                elbows[s]=armRoots[s]+V()+Vector3.down*.26f;
            }
            var ankle=V();var knee=ankle+Vector3.up*.42f+V();var rim=knee+V();
            for(int pass=0;pass<2;pass++){
                bool cached=((frame+pass)&1)==0;
                long start=Stopwatch.GetTimestamp();
                for(int s=0;s<2;s++){
                    if(cached)PoseBronze(s,ankle,knee,rim);
                    else ReferencePose(s,ankle,knee,rim);
                }
                double ms=(Stopwatch.GetTimestamp()-start)*1000d/Stopwatch.Frequency;
                if(frame>=0)(cached?b:a)[frame]=ms;
                if(pass==0){
                    Array.Copy(bronzePoints,expected,expected.Length);
                    Array.Clear(bronzePoints,0,expected.Length);
                }else for(int k=0;k<expected.Length;k++)
                    if(!expected[k].Equals(bronzePoints[k]))throw new Exception("Bronze mismatch "+frame+" "+k);
            }
        }
        Array.Sort(a);Array.Sort(b);
        Console.WriteLine("{0} matching bronze positions. CPU median {1:F4} -> {2:F4} ms, P95 {3:F4} -> {4:F4} ms.",
            expected.Length*(a.Length+16),a[48],b[48],a[91],b[91]);
    }
}
"@ | Set-Content -Encoding utf8 "$root/Compare.cs"
    $sdk="$data/DotNetSdk"
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $managed="$data/Managed/UnityEngine"
    $mono="$data/MonoBleedingEdge"
    Get-ChildItem "$mono/lib/mono/4.8-api/*.dll" |
        ForEach-Object {'/reference:"'+$_.FullName+'"'} | Set-Content -Encoding utf8 "$root/refs.rsp"
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /target:exe "/out:$root/Study.exe" "@$root/refs.rsp" "/reference:$managed/UnityEngine.CoreModule.dll" "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll" "$root/Compare.cs"
    if($LASTEXITCODE){throw 'Could not compile bronze comparison'}
    $previous=$env:MONO_PATH
    try{
        $env:MONO_PATH=$managed
        & "$mono/bin/mono.exe" "$root/Study.exe"
        if($LASTEXITCODE){throw 'Bronze comparison failed'}
    }finally{$env:MONO_PATH=$previous}
}finally{Pop-Location}
