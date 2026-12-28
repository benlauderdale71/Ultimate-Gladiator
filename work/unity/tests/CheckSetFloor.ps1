# Generate the 18 venue layouts and check their floor contact maps without
# opening a scene. Use managed equivalents of Unity's native angle constructors.
param([string]$Data=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
$unity=Resolve-Path "$PSScriptRoot/../../../Unity"
if(!$Data){
    $version=(Get-Content "$unity/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
    $Data="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
}
$engine="$Data/Managed/UnityEngine/UnityEngine.CoreModule.dll"
Add-Type -Path $engine
$code=Get-Content "$unity/Assets/Scripts/CinemaSets.cs" -Raw
$code=$code.Substring($code.IndexOf('internal sealed class CinemaSetBuilder'))
$code=$code.Substring(0,$code.IndexOf('var mesh=new Mesh'))
$code=$code.Replace('internal sealed class','public sealed class').Replace('public Mesh Build()', 'void Place()')
$code=$code.Replace('Quaternion.AngleAxis(', 'TurnAround(').Replace('Quaternion.Euler(', 'Euler(')
$code=$code.Replace('Debug.Log("SET_RELIEF', 'Console.WriteLine("SET_RELIEF')
$code='using System; using System.Collections.Generic; using UnityEngine; '+$code+@'
    }
    static Quaternion TurnAround(float degrees,Vector3 axis) {
        float a=degrees*Mathf.Deg2Rad*.5f;
        var p=axis.normalized*Mathf.Sin(a);
        return new Quaternion(p.x,p.y,p.z,Mathf.Cos(a));
    }
    static Quaternion Euler(float x,float y,float z)=>TurnAround(y,Y)*TurnAround(x,X)*TurnAround(z,Z);
    public static void Run() {
        for(int v=0;v<18;v++){
            var set=new CinemaSetBuilder(v);
            set.Place();
            for(int j=0;j<set.indices.Count;j+=3){
                var a=set.points[set.indices[j]];
                var b=set.points[set.indices[j+1]];
                var c=set.points[set.indices[j+2]];
                float area=Vector3.Cross(b-a,c-a).sqrMagnitude;
                if(!(area>=1e-15f&&float.IsFinite(area)))throw new Exception("Degenerate triangle "+v+" / "+j);
            }
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var map=set.FloorSamples();
            timer.Stop();
            int shaded=0,lit=0;
            for(int i=0;i<map.Length;i++){
                var c=map[i];
                float x=(i%floorSize+.5f)/floorScale-13;
                float z=(i/floorSize+.5f)/floorScale-13;
                if(c.r>0)shaded++;
                if(c.g>0)lit++;
                if(c.b>c.g||c.a>c.g)throw new Exception("Invalid light phase");
                if(x*x+z*z<16 && (c.r!=0||c.g!=0))throw new Exception("Lighting leaked into the fight in venue "+v);
            }
            Console.WriteLine($"Venue {v} contacts {shaded}, illuminated {lit}, sources {set.practicals.Count}, bake {timer.Elapsed.TotalMilliseconds:F1} ms");
            if(shaded<150||(set.practicals.Count>0)!=(lit>0))
                throw new Exception("Missing contacts or stray lights in venue "+v);
        }
    }
}
'@
Add-Type -TypeDefinition $code -ReferencedAssemblies $engine,System.Collections,System.Runtime,System.Console,System.Diagnostics.TraceSource,System.Runtime.Extensions,netstandard
[CinemaSetBuilder]::Run()
