# Load the game's own scan into its real seam and tension solver without
# creating a Unity scene. Compare matched synthetic knee excursions with and
# without layer separation. This measures penetration into the fitted thigh
# proxies. It is independent of camera, animation timing and pixel coverage.
param([string]$Assembly="$PSScriptRoot/../../../Unity/Library/ScriptAssemblies/Assembly-CSharp.dll",
      [string]$EditorData=$env:UNITY_EDITOR_DATA)
$ErrorActionPreference='Stop'
if(!$EditorData){
    $version=(Get-Content "$PSScriptRoot/../../../Unity/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
    $EditorData="$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data"
}
Add-Type -Path "$EditorData/Managed/UnityEngine/UnityEngine.CoreModule.dll"
$game=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Assembly)))
$field=$game.GetType('Gladiators.FighterView').GetNestedType('FieldBody','NonPublic')
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
$body=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($field)
function Set-RobeField($key,$value){$field.GetField($key,$flags).SetValue($body,$value)}
function Read-RobeField($key){return ,$field.GetField($key,$flags).GetValue($body)}
Set-RobeField identity 49
$r=[IO.BinaryReader]::new([IO.File]::OpenRead((Resolve-Path "$PSScriptRoot/../../../Unity/Assets/StreamingAssets/Expansion/49.bytes")))
try{
    if($r.ReadUInt32() -ne 0x31505247 -or $r.ReadInt32() -ne 49){throw "Wrong scan format or roster number"}
    $count=$r.ReadInt32();$size=$r.ReadInt32();$bones=$r.ReadInt32()
    $names=[string[]]::new($bones);$bind=[UnityEngine.Vector3[]]::new($bones)
    for($i=0;$i -lt $bones;$i++){
        $names[$i]=$r.ReadString()
        $bind[$i]=[UnityEngine.Vector3]::new($r.ReadSingle(),$r.ReadSingle(),-$r.ReadSingle())
    }
    $hips=$names.IndexOf('Hips');$leg=[int[]]@($names.IndexOf('RightUpLeg'),$names.IndexOf('LeftUpLeg'))
    $arm=[int[]]@($names.IndexOf('RightArm'),$names.IndexOf('LeftArm'))
    Set-RobeField hips $hips;Set-RobeField leg $leg;Set-RobeField arm $arm;Set-RobeField chest ($names.IndexOf('Spine2'));Set-RobeField bind $bind
    $source=[UnityEngine.Vector3[]]::new($count);$normals=[UnityEngine.Vector3[]]::new($count)
    $hems=[single[]]::new($count)
    for($i=0;$i -lt $count;$i++){$source[$i]=[UnityEngine.Vector3]::new($r.ReadSingle(),$r.ReadSingle(),-$r.ReadSingle());$hems[$i]=1}
    for($i=0;$i -lt $count;$i++){$normals[$i]=[UnityEngine.Vector3]::new($r.ReadSingle(),$r.ReadSingle(),-$r.ReadSingle())}
    $r.BaseStream.Position+=$count*8
    Set-RobeField joints ($r.ReadBytes(4*$count));Set-RobeField weights ($r.ReadBytes(4*$count))
    $world=$source.Clone()
    Set-RobeField normal $normals; Set-RobeField source $source; Set-RobeField world $world;Set-RobeField hems $hems
    $triangles=[int[]]::new($size);for($i=0;$i -lt $size;$i++){$triangles[$i]=$r.ReadUInt16()}
}finally{$r.Dispose()}
$field.GetMethod('Tailor',$flags).Invoke($body,@(,$triangles))
$outer=Read-RobeField robe;$robe=$outer;$lining=Read-RobeField leggings
$idField=$field.GetNestedType('SkirtPoint','NonPublic').GetField('id',$flags)
$lining=[int[]]($lining | ForEach-Object {$idField.GetValue($_)})
$robe=[int[]]($robe | ForEach-Object {$idField.GetValue($_)})
$bad=0;foreach($v in $lining){if($hems[$v] -ne 0){$bad++}}
if($bad -or !$robe.Length -or !$lining.Length){throw 'The robe and its lining must swing independently'}
"$($robe.Length) apron vertices, $($lining.Length) underlayer vertices, none sharing hem suspension."
$clear=$field.GetMethod('ClearTrousers',$flags)
$solve=$field.GetMethod('LimitStretch',$flags)
$measure=$field.GetMethod('ReadStretch',$flags)
function Measure-Intrusion($j,$axis,$hip){
    [double]$total=0;[double]$maximum=0;$intrusions=0
    foreach($v in $robe){
        $point=$source[$v];if($point.y -gt .88 -or ($point.x -gt 0) -ne ($j -eq 1)){continue}
        $d=$world[$v]-$hip
        [single]$t=[UnityEngine.Mathf]::Clamp01(($d.x*$axis.x+$d.y*$axis.y+$d.z*$axis.z)/$axis.sqrMagnitude)
        [double]$depth=.126-.019*$t-($d-$axis*$t).magnitude
        if($depth -gt .002){
            $total+=$depth;$intrusions++;$maximum=[Math]::Max($maximum,$depth)
        }
    }
    return @($total,$maximum,$intrusions)
}
if(!$measure -or !$clear){throw 'Compile the Unity editor scripts with Monk layer separation before running this check.'}
$unprotected=$separated=$maxStretch=0.0
foreach($j in 0,1){
    foreach($travel in -.22,-.11,.11,.22){
        [array]::Copy($source,$world,$count)
        foreach($s in 0,1){
            $id=$leg[$s];$hip=$bind[$id]
            $knee=$bind[$id+1];if($s -eq $j){$knee.z+=$travel;$knee.x+=(2*$s-1)*.036}
            $axis=($knee-$hip).normalized*($bind[$id+1]-$hip).magnitude
            if($s -eq $j){$active=$axis}
            $name=@('rightThigh','leftThigh')[$s]
            $volume=Read-RobeField $name
            $volume.GetType().GetMethod('Fit',$flags).Invoke($volume,@($hip,($hip+$axis)))
            Set-RobeField $name $volume
        }
        [double]$rotation=[Math]::Atan2(-$active.z,-$active.y)*.87
        foreach($v in $robe){
            $pt=$source[$v]
            $dir=[UnityEngine.Mathf]::SmoothStep(0,1,(.044-$pt.z)/.038)
            $open=[UnityEngine.Mathf]::SmoothStep(0,1,(.948-$pt.y)/.20)
            [double]$a=$rotation*$open*$(if($travel -gt 0){1-$dir}else{$dir})
            $y=$pt.y-.84;$z=$pt.z-(.044-.088*$dir)
            $pt.y+=([Math]::Cos($a)-1)*$y-[Math]::Sin($a)*$z
            $pt.z+=([Math]::Cos($a)-1)*$z+[Math]::Sin($a)*$y
            $world[$v]=$pt
        }
        # Keep the same panel shape, knee position, tension and stretch
        # budget. Disable only the layer volume pass in the reference pose.
        $initial=$world.Clone()
        Set-RobeField robe $null
        $solve.Invoke($body,@([single].8))
        $before=Measure-Intrusion $j $active $bind[$leg[$j]]
        Set-RobeField robe $outer
        [array]::Copy($initial,$world,$count)
        $clear.Invoke($body,@([single].039));$solve.Invoke($body,@([single].8))
        $after=Measure-Intrusion $j $active $bind[$leg[$j]]
        $result=@([single]0,[single]0);$measure.Invoke($body,$result)
        $maxStretch=[Math]::Max($maxStretch,[double]$result[0])
        if($after[0] -ge $before[0]){throw "Penetration did not improve on side $j at $travel m"}
        $unprotected+=$before[0];$separated+=$after[0]
    }
}

"Eight synthetic poses, summed penetration above 2 mm {0:F3} m to {1:F3} m ({2:P1} reduction), largest edge ratio {3:F3}." -f $unprotected,$separated,(1-$separated/$unprotected),$maxStretch
if($separated -gt $unprotected*.50 -or $maxStretch -gt 1.2){throw 'Robe separation or strain limit regressed.'}
