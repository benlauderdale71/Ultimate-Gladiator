# CPU reference tests for posed tangent frames and the mantle capsule broad phase.
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '../../..')
try{
    $version=(Get-Content Unity/ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
    $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
    $root='Unity/Logs/FittedSurface'
    $null=New-Item -ItemType Directory -Force -Path $root
    function Select-FitSnippet([string]$name,[string]$from,[string]$to){
        $data=Get-Content -Raw -LiteralPath "Unity/Assets/Scripts/$name.cs"
        $a=$data.IndexOf($from);$b=$data.IndexOf($to,$a)
        if($a -lt 0 -or $b -le $a){throw "Missing $name section"}
        $data.Substring($a,$b-$a)
    }
    $basis=Select-FitSnippet SpartanFit 'sealed class FittedTangents' '// The visible foot'
    $bounds=Select-FitSnippet Mantle 'struct ClothCollider' 'readonly ClothCollider'
    $plain=$bounds.Replace('ClothCollider','Unbounded') -replace '(?m)^\s*if\(p\.x<min\.x\|\|.*return 0;', ''
    if($plain.Contains('p.x<min.x')){throw 'Reference still contains box test'}
    @"
using System.Collections.Generic;
using UnityEngine;
class CheckFit {
    class Mesh {
        public Vector4[] t;
        public void GetNormals(List<Vector3> n){throw new System.Exception("missing normals");}
        public void SetTangents(Vector4[] u){t=u;}
    }
    static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    $basis
    $bounds
    $plain
    static System.Random rng=new System.Random(42);
    static float F()=>2*(float)rng.NextDouble()-1;
    static Vector3 V()=>new Vector3(F(),F(),F());
    static void Main(){
        var proxy=new Mesh();int contacts=0;
        for(int i=0;i<200000;i++){
            Vector3 a=V(),b=i%9==0?a:V(),p=i%2==0?V():Vector3.Lerp(a,b,.5f+.5f*F())+V()*.093f;
            float radius=.01f+.28f*Mathf.Abs(F());
            float wanted=new Unbounded(a,b,radius).Limit(p),found=new ClothCollider(a,b,radius).Limit(p);
            if(wanted!=found)throw new System.Exception("Capsule result changed "+i+" "+wanted.ToString("R")+" vs "+found.ToString("R")+" p="+p+" a="+a+" b="+b+" r="+radius);
            if(wanted<0)contacts++;
        }
        if(contacts<1000)throw new System.Exception("Too few contacts");
        for(int mode=0;mode<3;mode++){
            int sign=mode==1?-1:1;
            var uv=new[]{Vector2.zero,new Vector2(sign,0),new Vector2(0,1),new Vector2(sign,1)};
            if(mode==2)System.Array.Clear(uv,0,uv.Length);
            var frame=new FittedTangents(uv,new[]{0,1,2,1,3,2});
            for(int k=0;k<3000;k++){
                var n=V().normalized;var tangent=Vector3.Cross(n,V()).normalized;
                var axis=Vector3.Cross(n,tangent);
                var origin=V();Vector3 u=tangent*(1.3f+F()),v=axis*(1.3f+F())+tangent*F();
                frame.Update(proxy,new[]{origin,origin+u,origin+v,origin+u+v},new[]{n,n,n,n});
                foreach(var val in proxy.t){
                    Vector3 t=val;
                    if(!(Mathf.Abs(t.sqrMagnitude-1)<.0001f&&Mathf.Abs(Vector3.Dot(t,n))<.0001f&&val.w==sign))throw new System.Exception("Invalid frame");
                    if(mode!=2&&Vector3.Dot(t,tangent)*sign<.9999f)throw new System.Exception("Wrong derivative");
                }
            }
        }
        System.Console.WriteLine("200000 projections, "+contacts+" contacts unchanged. 36000 normal, mirrored and degenerate UV frames passed.");
    }
}
"@ | Set-Content -Encoding utf8 "$root/Sample.cs"
    Get-ChildItem "$Data/MonoBleedingEdge/lib/mono/4.8-api/*.dll" | ForEach-Object { '/reference:"'+$_.FullName+'"' } |
        Set-Content -Encoding utf8 "$root/References.rsp"
    $sdk=Join-Path $Data 'DotNetSdk'
    $compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
    $managed="$Data/Managed/UnityEngine"
    & "$sdk/dotnet.exe" $compiler.FullName /nologo /optimize+ /target:exe "/out:$root/Study.exe" "@$root/References.rsp" "/reference:$managed/UnityEngine.CoreModule.dll" "/reference:$Data/MonoBleedingEdge/lib/mono/4.8-api/Facades/netstandard.dll" "$root/Sample.cs"
    if($LASTEXITCODE){throw 'Cannot compile fit test'}
    $prior=$env:MONO_PATH
    try{
        $env:MONO_PATH=$managed
        & "$Data/MonoBleedingEdge/bin/mono.exe" "$root/Study.exe"
        if($LASTEXITCODE){throw 'Fit test failed'}
    }finally{$env:MONO_PATH=$prior}
}finally{Pop-Location}
