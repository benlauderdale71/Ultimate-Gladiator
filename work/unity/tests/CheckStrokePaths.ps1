# Run from PowerShell 7 after opening Unity, or supply a compiled game assembly.
# Evaluates the game's managed choreography methods using Unity's own vector math.
# No scene, rendering, animation blending or collision simulation is performed here.
param(
    [string]$Assembly = "$PSScriptRoot/../../../Unity/Library/ScriptAssemblies/Assembly-CSharp.dll",
    [string]$Editor = '',
    # Supply the previous build's assembly to measure its repetition rate.
    [switch]$Baseline
)
$ErrorActionPreference='Stop'
if(!$Editor){
    $version=(Get-Content "$PSScriptRoot/../../../Unity/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
    $Editor="C:/Program Files/Unity/Hub/Editor/$version/Editor"
}
Add-Type -Path "$Editor/Data/Managed/UnityEngine/UnityEngine.CoreModule.dll"
$game=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Assembly)))
$type=$game.GetType('Gladiators.FighterView',$true)
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$balance=$game.GetType('Gladiators.WarriorPosture').GetMethod('For',[Reflection.BindingFlags]'Static,NonPublic')
$track=$type.GetMethod('TrackExchange',$flags)
$strike=$type.GetMethod('IndividualStrike',$flags)
$pass=$type.GetField('strokePass',$flags)
$take=$type.GetNestedType('BodyTake','NonPublic')
if(!$Baseline -and !$track){throw 'Assembly predates TrackExchange. Recompile the project or use -Baseline for an older DLL.'}
$minimum=1.0
$repeated=0
$count=0
$protected=0
foreach($n in 1..114){
    # Only the managed fields read by the two methods below are needed.
    $view=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)
    $fighter=[Activator]::CreateInstance($game.GetType('Gladiators.Fighter'))
    $fighter.number=$n
    $type.GetField('fighter',$flags).SetValue($view,$fighter)
    $type.GetField('balance',$flags).SetValue($view,$balance.Invoke($null,@($n)))
    $type.GetField('blendIn',$flags).SetValue($view,[single]1)
    foreach($slot in 0..2){
        $command=[Activator]::CreateInstance($game.GetType('Gladiators.Attack'))
        $command.key='asd'[$slot]
        $command.path=[string]$command.key
        $paths=@()
        foreach($repetition in 0..2){
            $line=@()
            foreach($phase in 0,0.23,0.33,0.51,0.65,0.89,0.9,1,1.07,1.36,1.57,1.74,2){
                $time=[single]($phase*17)
                if($track){
                    $track.Invoke($view,@($command,$time))
                    $track.Invoke($view,@($command,$time))
                    if($pass.GetValue($view) -ne $repetition){throw "Unstable stroke index for $n"}
                }
                $gain=[single]([UnityEngine.Mathf]::SmoothStep(0,1,($phase/0.4))*[UnityEngine.Mathf]::SmoothStep(0,1,((2-$phase)/0.4)))
                $inputs=@([Activator]::CreateInstance($take),$command,$slot,0,[single]$phase,$gain)
                $strike.Invoke($view,$inputs)
                $pose=$inputs[0]
                if(!$phase -or $phase -eq 2 -or ($phase -ge 0.9 -and $phase -le 1.07)){
                    if($pose.shoulder -or $pose.hip){throw "Contact rotation $n"}
                    foreach($part in 'root','chest','gaze','weapon','guard','elbow','offElbow','front','rear','knee','backKnee'){
                        if($pose.$part.sqrMagnitude){throw "Contact offset on $part for $n"}
                    }
                    $protected++
                }
                foreach($part in 'weapon','guard'){
                    $point=$pose.$part
                    if(!($point.sqrMagnitude -lt 0.04)){throw "Hand excursion over 200 mm for $n"}
                    $line+=$point
                }
            }
            foreach($prior in $paths){
                $difference=0.0
                for($j=0;$j -lt $line.Count;$j++){
                    $difference=[Math]::Max($difference,[double]($line[$j]-$prior[$j]).magnitude)
                }
                if(!($difference -gt 0.005)){
                    $repeated++
                    if(!$Baseline){throw "Nearly identical hand targets on repeat for $n $slot"}
                }
                $minimum=[Math]::Min($minimum,$difference)
                $count++
            }
            $paths+=,$line
            if($track){$track.Invoke($view,@($null,[single]0))}
        }
    }
}
"114 performers, $count pairwise hand-path checks, $repeated repeats within 5 mm, minimum peak separation {0:N1} mm, $protected zero-offset checks." -f ($minimum*1000)
