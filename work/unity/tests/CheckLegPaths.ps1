# Managed samples of the production foot, pole and toe targets. This never
# opens the game and does not test the final blended surface or floor solver.
param(
    [string]$Assembly="$PSScriptRoot/../../../Unity/Library/ScriptAssemblies/Assembly-CSharp.dll",
    [string]$EditorData=$env:UNITY_EDITOR_DATA
)
$ErrorActionPreference='Stop'
if(!$EditorData){
    $version=(Get-Content "$PSScriptRoot/../../../Unity/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
    $EditorData=if($IsMacOS){"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents"}
        elseif($IsLinux){"/opt/Unity/Hub/Editor/$version/Editor/Data"}
        else{"$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"}
}
Add-Type -Path "$EditorData/Managed/UnityEngine/UnityEngine.CoreModule.dll"
$game=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Assembly)))
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$type=$game.GetType('Gladiators.FighterView',$true)
$book=$game.GetType('Gladiators.CombatBook',$true)
$lookup=$book.GetMethod('Get',[type[]]@([int],[int]))
$view=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)
$current=$type.GetField('currentMove',$flags)
$time=$type.GetField('moveTime',$flags)
$sample=$type.GetMethod('StrikeLeg',$flags)
$hip=[UnityEngine.Vector3]::new(.023,1.01,-.032)
$length=[single]0.935
$count=$legs=0
$maximum=$jump=0.0
$paths=[Collections.Generic.HashSet[string]]::new()
foreach($n in 1..114){
    foreach($slot in 0..55){
        $move=$lookup.Invoke($null,@($n,$slot))
        if(!$move.lower){continue}
        $legs++
        $null=$paths.Add([string]$move.legPath)
        $current.SetValue($view,$move)
        $side=[single](2*$move.leg-3)
        $prev=$null
        foreach($tick in 0..40){
            $time.SetValue($view,[single]($tick*.05))
            $points=@($hip,$side,$length,$null,$null,$null)
            $sample.Invoke($view,$points)
            $knee=$points[3]-$hip
            $tip=($points[4]-$hip)
            $reach=$tip.magnitude/$length
            $maximum=[Math]::Max($maximum,[double]$reach)
            if(!($reach -gt .19 -and $reach -le .961 -and $knee.x -gt .3 -and
                [Math]::Abs($points[5].magnitude-1) -lt .00001)){
                throw "Invalid target $n/$slot at $tick ($reach)"
            }
            if($null -ne $prev){
                $delta=($tip-$prev).magnitude/$length
                $jump=[Math]::Max($jump,[double]$delta)
                if(!($delta -lt .21)){throw "Foot target jump $n/$slot at $tick ($delta)"}
            }
            $prev=$tip
            $count++
        }
    }
}
if($paths.Count -ne 13){throw "Leg paths changed: $($paths.Count)"}
"{0} paths, {1} leg techniques, {2} target samples. Peak extension {3:P2}, largest change {4:P2} of leg length per 0.05 phase." -f $paths.Count,$legs,$count,$maximum,$jump
