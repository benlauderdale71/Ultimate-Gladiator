# Runs the actual C# step planner with Unity's managed math library.
# Pass -EditorData to select an installation outside the Unity Hub default.
param([string]$EditorData = $env:UNITY_EDITOR_DATA)
$ErrorActionPreference = 'Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '../../../Unity')).Path
$version=((Get-Content (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -First 1) -split ' ')[1]
if (!$EditorData) {
    $EditorData=if ($IsMacOS) {"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents"}
    elseif ($IsLinux) {"$HOME/Unity/Hub/Editor/$version/Editor/Data"}
    else {"$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"}
}
$sdk=Join-Path $EditorData 'DotNetSdk'
$dotnet=Join-Path $sdk $(if ($IsLinux -or $IsMacOS) {'dotnet'} else {'dotnet.exe'})
$module=Join-Path $EditorData 'Managed/UnityEngine/UnityEngine.CoreModule.dll'
$compiler=Get-ChildItem "$sdk/sdk/8.*/Roslyn/bincore/csc.dll" | Select-Object -Last 1
$referencePack=Get-Item "$sdk/packs/Microsoft.NETCore.App.Ref/8.*/ref/net8.0" | Select-Object -Last 1
if (!$compiler -or !$referencePack -or !(Test-Path $module)) {
    throw 'Pass -EditorData pointing at Unity 6 Editor/Data with its .NET 8 SDK.'
}
$code=Get-Content -Raw -LiteralPath (Join-Path $project 'Assets/Scripts/CinemaFootwork.cs')
$program=$code.Substring(0,$code.IndexOf('        FencingSteps steps;'))+@'
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        // Unity's matrix inverse is native. Supply the planar transform and its
        // analytic inverse here to run the C# planner without launching Unity.
        struct Matrix4x4 {
            public float x,z,yaw,k;
            public Matrix4x4 inverse {
                get { var q=new Matrix4x4{yaw=-yaw,k=1/k};
                    var p=q.MultiplyVector(new Vector3(-x,0,-z));q.x=p.x;q.z=p.z;return q; }
            }
            public Vector3 MultiplyVector(Vector3 p){
                float c=Mathf.Cos(yaw)*k,s=Mathf.Sin(yaw)*k;
                return new Vector3(p.x*c+p.z*s,p.y*k,p.z*c-p.x*s);
            }
            public Vector3 MultiplyPoint3x4(Vector3 p)=>MultiplyVector(p)+new Vector3(x,0,z);
        }
        public static void Main(){
            foreach(int fps in new[]{24,30,60,120,48})foreach(float speed in new[]{.54f,1.17f,1.72f,2.43f}){
                int samples=0,flights=0,stops=0,bad=0,slip=0,first=-1;
                float maxSlip=0,peak=0,delta=1f/fps;
                foreach(float direction in new[]{1f,-1f})foreach(float sign in new[]{1f,-1f})foreach(float scale in new[]{.89f,1.05f})foreach(float tempo in new[]{.86f,1.2f}){
                    FencingSteps steps=default;steps.weight=1;
                    FootPlan[] old=new FootPlan[2];
                    float clock=0;
                    for(int i=0;i<fps*6;++i){
                        if(fps==48)delta=(i%3==0?.6f:i%3==1?1.5f:.9f)/fps;
                        if(i>0)clock+=delta;
                        float t=fps==48?clock:i*delta;
                        float d=speed*direction*(Mathf.Clamp(t,0,2)-Mathf.Clamp(t-2.7f,0,2));
                        var stage=new Matrix4x4{x=sign*d,z=.05f*Mathf.Sin(t*3),yaw=(sign<0?Mathf.PI:0)+.15f*Mathf.Sin(t*2),k=scale};
                        if(t==0)first=-1;
                        var back=new Vector3(-.213f,0,-.14f);var front=new Vector3(.213f,0,.14f);
                        steps.Advance(stage,back,front,tempo,14,delta);
                        if(steps.Foot(0).target.y>0&&steps.Foot(1).target.y>0)throw new System.Exception("double lift");
                        if(steps.Foot(1).target.x-steps.Foot(0).target.x<.108f)throw new System.Exception("crossed");
                        foreach(int s in new[]{0,1}){
                            ++samples;
                            var current=steps.Foot(s);
                            if(!float.IsFinite(current.target.y+current.target.x+current.target.z)||current.target.y<0)
                                throw new System.Exception("invalid foot target");
                            if(current.target.y>.005f){
                                if(first==-1){
                                    first=s;
                                    if(first!=(direction==1?1:0))bad++;
                                }
                                flights++;
                            }
                            if(i>0&&old[s].target.y<.0001f&&current.target.y<.0001f) {
                                ++stops;
                                float travel=Vector3.Distance(current.anchor,old[s].anchor);
                                if(travel>.001f)slip++;
                                maxSlip=Mathf.Max(maxSlip,travel);
                            }
                            old[s]=current;peak=Mathf.Max(peak,current.target.y);
                        }
                        if(i%7==0){
                            steps.Advance(stage,back,front,tempo,14,0);
                            if(Vector3.Distance(steps.Foot(0).anchor,old[0].anchor)>.0001f)throw new System.Exception("paused");
                        }
                    }
                }
                // Sudden full-speed reversals can require a reach correction.
                // Hold those corrections to fewer than 3% of planted samples,
                // and check both direction and amplitude of every first step.
                if(stops<samples/3||flights<samples/8||bad!=0||peak<.025f||peak>.096f||slip>.03f*stops)
                    throw new System.Exception($"Gait regression at {fps} fps, {speed} m/s: {bad} wrong leads, {slip}/{stops} sliding");
                System.Console.WriteLine($"{fps} fps, {speed:F2} m/s: step samples {flights}/{samples}, max height {peak:F3}, planted travel >1mm {slip}/{stops}, max {maxSlip:F3}, incorrect lead {bad}/16");
            }
        }
    }
}
'@
$dir=Join-Path ([System.IO.Path]::GetTempPath()) ('FilmSteps-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dir | Out-Null
try {
    Set-Content -LiteralPath "$dir/GaitSource.cs" -Value $program -Encoding UTF8
    Copy-Item -LiteralPath $module -Destination "$dir/UnityEngine.CoreModule.dll"
    $refs=Get-ChildItem -LiteralPath $referencePack.FullName -Filter '*.dll' | ForEach-Object {'-r:"'+$_.FullName+'"'}
    $refs+='-r:"'+$module+'"'
    $refs | Set-Content -LiteralPath "$dir/check.rsp" -Encoding UTF8
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content -LiteralPath "$dir/GaitSource.runtimeconfig.json" -Encoding ASCII
    & $dotnet $compiler.FullName /nologo "/out:$dir/GaitSource.dll" "@$dir/check.rsp" "$dir/GaitSource.cs"
    if ($LASTEXITCODE) {throw 'Step planner compilation failed.'}
    & $dotnet "$dir/GaitSource.dll"
    if ($LASTEXITCODE) {throw 'Step planner checks failed.'}
} finally {
    foreach ($file in 'GaitSource.cs','UnityEngine.CoreModule.dll','check.rsp','GaitSource.runtimeconfig.json','GaitSource.dll') {
        $path=Join-Path $dir $file
        if (Test-Path -LiteralPath $path) {Remove-Item -LiteralPath $path -Force}
    }
    Remove-Item -LiteralPath $dir
}
