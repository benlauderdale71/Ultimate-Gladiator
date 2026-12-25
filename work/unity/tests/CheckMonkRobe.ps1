# Load the game's own scan into its real seam and tension solver without
# creating a Unity scene. Compare matched synthetic knee excursions with and
# without layer separation. This measures penetration into the fitted thigh
# proxies. It is independent of camera, animation timing and pixel coverage.
param([string]$Assembly="$PSScriptRoot/../../../Unity/Library/ScriptAssemblies/Assembly-CSharp.dll",
      [string]$EditorData=$env:UNITY_EDITOR_DATA,
      [string]$Measurements,
      [switch]$RuntimeWinding)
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
# A kick performed by either side must move the front panel the same
# amount, including when the facing vector lies along the camera axis.
$support=$field.GetMethod('KneeSupport',[Reflection.BindingFlags]'Static,NonPublic')
if(!$support){throw 'Compile the updated garment solver before running this check.'}
foreach($heading in 0,45,90,135,180,225,270,315){
    $angle=$heading*[Math]::PI/180
    $facing=[UnityEngine.Vector3]::new([Math]::Sin($angle),0,[Math]::Cos($angle))
    $knee=[UnityEngine.Vector3]::new(.8660254*$facing.x,-.5,.8660254*$facing.z)
    $weight=$support.Invoke($null,@([single]60,$knee,$facing))
    if(!$heading){$expected=$weight}
    if($weight -lt .5 -or [Math]::Abs($weight-$expected) -gt .00001){throw "Lost robe support at $heading degrees"}
    $vertical=[UnityEngine.Vector3]::new(0,1,0)
    $rear=[UnityEngine.Vector3]::new(-$knee.x,$knee.y,-$knee.z)
    foreach($other in $rear,$vertical){
        if($support.Invoke($null,@([single]60,$other,$facing)) -ne 0){throw "Unexpected robe support at $heading degrees"}
    }
}
"Matching front knee support in eight directions. Rear and vertical support zero."
$panel=$field.GetMethod('FallPanel',[Reflection.BindingFlags]'Static,NonPublic')
if(!$panel){throw 'Rebuild scripts for the falling panel check.'}
$right=[UnityEngine.Vector3]::new(1,0,0)
$hipA=[UnityEngine.Vector3]::new(-.1,0,0)
$hipB=[UnityEngine.Vector3]::new(.1,0,0)
$zero=[UnityEngine.Vector3]::zero
foreach($angle in 0,15,35,50,75,90,110,140){
    $theta=$angle*[Math]::PI/180
    $axis=[UnityEngine.Vector3]::new(0,-[Math]::Cos($theta),-[Math]::Sin($theta))
    $normal=[UnityEngine.Vector3]::new(0,(-$axis.z),$axis.y)
    foreach($s in 0,.25,.5,.75,1){
        $kneeA=$hipA+$axis*[single]0.42;$kneeB=$hipB+$axis*[single]0.42
        $v=$panel.Invoke($null,@($zero,$hipA,$kneeA,$hipB,$kneeB,$right,[single]$s,[single]0.42,[single]0.15,[single]1))
        $d=$v-($kneeA+($kneeB-$kneeA)*[single]$s)
        if([Math]::Abs($normal.y*$d.y+$normal.z*$d.z-.15) -gt .0001){throw "Panel turned inward at angle $angle"}
    }
}
"40 belt-relative landing samples held their clearance."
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
    # Preserve the historical scan-order comparison by default. Reversing
    # each triangle as FieldBody does also changes the order of seam visits.
    $triangles=[int[]]::new($size)
    for($i=0;$i -lt $size;$i+=3){
        $triangles[$i]=$r.ReadUInt16()
        $triangles[$i+1]=$r.ReadUInt16()
        $triangles[$i+2]=$r.ReadUInt16()
        if($RuntimeWinding){
            $triangles[$i+1],$triangles[$i+2]=$triangles[$i+2],$triangles[$i+1]
        }
    }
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
        $maximum=[Math]::Max($maximum,$depth)
        if($depth -gt .002){$total+=$depth;$intrusions++}
    }
    return @($total,$maximum,$intrusions)
}
if(!$measure -or !$clear){throw 'Compile the Unity editor scripts with Monk layer separation before running this check.'}
# The empty array disables only per-vertex contact while keeping the
# robe-specific seam relief and pass budget enabled in both runs.
$emptyRobe=[Array]::CreateInstance($outer.GetType().GetElementType(),0)
$unprotected=$separated=$maxStretch=$maxDepth=0.0
$hits=$samples=0
$rows=[Collections.Generic.List[object]]::new()
$loads=0,.25,.5,.8,1
$depthByLoad=[double[]]::new($loads.Length)
$hitsByLoad=[int[]]::new($loads.Length)
$peakByLoad=[double[]]::new($loads.Length)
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
        for($index=0;$index -lt $loads.Length;$index++){
            $argsForSolve=@([single]$loads[$index])
            Set-RobeField robe $emptyRobe
            [array]::Copy($initial,$world,$count)
            $solve.Invoke($body,$argsForSolve)
            $before=Measure-Intrusion $j $active $bind[$leg[$j]]
            Set-RobeField robe $outer
            [array]::Copy($initial,$world,$count)
            $clear.Invoke($body,@([single]0.039));$solve.Invoke($body,$argsForSolve)
            $after=Measure-Intrusion $j $active $bind[$leg[$j]]
            $result=@([single]0,[single]0);$measure.Invoke($body,$result)
            $maxStretch=[Math]::Max($maxStretch,[double]$result[0])
            if($after[0] -ge $before[0]){throw "Penetration did not improve on side $j at $travel m and load $($loads[$index])"}
            $unprotected+=$before[0];$separated+=$after[0]
            $depthByLoad[$index]+=$after[0];$hitsByLoad[$index]+=$after[2]
            $peakByLoad[$index]=[Math]::Max($peakByLoad[$index],[double]$after[1])
            $maxDepth=[Math]::Max($maxDepth,[double]$after[1])
            $hits+=$after[2];$samples++
            if($Measurements){
                $rows.Add([pscustomobject]@{
                    Leg=@('Right','Left')[$j]
                    KneeTravelM=$travel
                    SolverLoad=$loads[$index]
                    SamplesOver2mm=$after[2]
                    SumDepthOver2mmM=$after[0]
                    PeakDepthMm=1000*$after[1]
                    MaxEdgeRatio=$result[0]
                })
            }
        }
    }
}

for($index=0;$index -lt $loads.Length;$index++){
    "Load {0:F2}, {1} vertex samples deeper than 2 mm, sum {2:F4} m, peak {3:F2} mm." -f $loads[$index],$hitsByLoad[$index],$depthByLoad[$index],(1000*$peakByLoad[$index])
}
"{0} synthetic cases, {1} samples exceeding 2 mm, summed depth {2:F3} m without contact and {3:F3} m with contact. Peak {4:F2} mm, largest edge ratio {5:F3}." -f $samples,$hits,$unprotected,$separated,(1000*$maxDepth),$maxStretch
if($Measurements){$rows | Export-Csv -LiteralPath $Measurements -Encoding utf8}
if($hits -ne 0){throw 'A vertex passed more than 2 mm into the fitted thigh.'}
# Use the previous solver on the same set of poses and edge order as
# the reference. Require at least 80% lower intrusion on every metric.
$reference=if($RuntimeWinding){
    @{hits=1904;sum=8.506;peak=.023125}
}else{
    @{hits=2130;sum=9.112;peak=.02415}
}
if($hits -gt .2*$reference.hits -or $separated -gt .2*$reference.sum -or
   $maxDepth -gt .2*$reference.peak -or $maxStretch -gt 1.10){
    throw 'Robe separation or strain limit regressed.'
}
