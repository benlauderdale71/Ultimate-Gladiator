# Managed regression for the production garment springs, seam solve and
# articulated lames. Use PowerShell 7 with a compiled editor assembly.
# This tests synthetic motions. Use CheckWardrobe.cjs for actual game poses.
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
$field=$type.GetNestedType('FieldBody','NonPublic')
$lame=$type.GetNestedType('Lamellar','NonPublic')
$step=$field.GetMethod('StepDrape',$flags)
$suspend=$lame.GetMethod('Suspend',$flags)
if(!$step -or !$suspend){throw 'Compile the game with the current garment and shoulder rig first.'}
function Set-RigValue($object,[string]$key,$value){
    $object.GetType().GetField($key,$flags).SetValue($object,$value)
}
function New-RigArray($object,[string]$key,[int]$n){
    $member=$object.GetType().GetField($key,$flags)
    $array=[Array]::CreateInstance($member.FieldType.GetElementType(),$n)
    $member.SetValue($object,$array)
    return ,$array
}
function Assert-Garment($condition,[string]$message){
    if(!$condition){throw $message}
}
$view=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)
$fighter=[Activator]::CreateInstance($game.GetType('Gladiators.Fighter'))
$fighter.stats=[Activator]::CreateInstance($game.GetType('Gladiators.Stats'))
Set-RigValue $view fighter $fighter
$cloth=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($field)
$plate=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($lame)
Set-RigValue $plate owner $view
Set-RigValue $plate sign 1
$null=New-RigArray $plate hinge 3
$null=New-RigArray $plate previousAxis 3
$tops=New-RigArray $plate tops 3
$centres=New-RigArray $plate suspended 3
$matrix=New-RigArray $cloth transform 1
$null=New-RigArray $cloth bind 1
$null=New-RigArray $cloth arm 2
$null=New-RigArray $cloth leg 2
Set-RigValue $cloth tunic $true
$nPanels=$field.GetField('Panels','NonPublic,Static').GetRawConstantValue()
$upper=New-RigArray $cloth upperSkirt $nPanels
$lower=New-RigArray $cloth lowerSkirt $nPanels
foreach($name in 'hangers','upperForces','lowerForces'){$null=New-RigArray $cloth $name $nPanels}
$offset=$field.GetNestedType('Swing','NonPublic').GetField('offset',$flags)

# A draped rectangular patch with no seam across its side openings.
$w=18
$h=20
$size=$w*$h
$source=New-RigArray $cloth source $size
$world=New-RigArray $cloth world $size
$normal=New-RigArray $cloth normal $size
$hems=New-RigArray $cloth hems $size
$null=New-RigArray $cloth weights (4*$size)
$null=New-RigArray $cloth joints (4*$size)
$tri=[Collections.Generic.List[int]]::new()
for($row=0;$row -lt $h;$row++){
    for($col=0;$col -lt $w;$col++){
        $i=$row*$w+$col
        $source[$i]=[UnityEngine.Vector3]::new(($col-8.5)*.018,.8-$row*.021,.16)
        $normal[$i]=[UnityEngine.Vector3]::forward
        $hems[$i]=$row/($h-1)
        if($row -and $col){$tri.AddRange([int[]]@(($i-$w-1),($i-$w),$i,($i-$w-1),$i,($i-1)))}
    }
}
$field.GetMethod('Tailor',$flags).Invoke($cloth,@(,$tri.ToArray()))
$solve=$field.GetMethod('LimitStretch',$flags)
$measure=$field.GetMethod('ReadStretch',$flags)
if(!$measure){throw 'Use an editor assembly for the fabric measurements.'}
$total=0
foreach($sign in -1,1){
    foreach($load in 0,.5,1){
        for($i=0;$i -lt $size;$i++){
            $sourcePoint=$source[$i]
            $r2=($sourcePoint.x-.025)*($sourcePoint.x-.025)+($sourcePoint.y-.58)*($sourcePoint.y-.58)
            $world[$i]=$sourcePoint+[UnityEngine.Vector3]::forward*([single]($sign*.135*[Math]::Exp(-$r2/.004)))
        }
        $start=@([single]0,[single]0)
        $end=@([single]0,[single]0)
        $measure.Invoke($cloth,$start)
        $solve.Invoke($cloth,@([single]$load))
        $measure.Invoke($cloth,$end)
        Assert-Garment ($start[1] -gt 0 -and $end[1] -lt $start[1]*.5) 'Excess tension remained on the loaded patch.'
        Assert-Garment ($end[0] -lt $start[0]) 'Worst seam did not improve.'
        Assert-Garment ([Math]::Abs($world[188].z-.16) -gt .025) 'Constraint removed the fold.'
        Assert-Garment (!$field.GetField('pending',$flags).GetValue($cloth).Contains($true)) 'Dirty seam queue.'
        $total++
    }
}
# Uneven scans often have a narrow column of millimetre-wide stitches
# next to far larger triangles. A sudden load must be redistributed
# without leaving a tiny edge carrying all the remaining tension.
for($row=0;$row -lt $h;$row++){
    for($col=0;$col -lt $w;$col++){
        $i=$row*$w+$col
        $x=($col-8)*.024
        if($col -eq 9){$x=.00325}
        $source[$i]=[UnityEngine.Vector3]::new($x,1.045-$row*.044,.16)
    }
}
$field.GetMethod('Tailor',$flags).Invoke($cloth,@(,$tri.ToArray()))
foreach($sign in -1,1){
    foreach($load in .5,1){
        for($i=0;$i -lt $size;$i++){
            $p=$source[$i]
            $world[$i]=$p+[UnityEngine.Vector3]::forward*([single]($sign*.68/(1+[Math]::Exp(($p.y-.55)*64))))
        }
        $start=@([single]0,[single]0)
        $end=@([single]0,[single]0)
        $measure.Invoke($cloth,$start)
        $solve.Invoke($cloth,@([single]$load))
        $measure.Invoke($cloth,$end)
        Assert-Garment ($start[0] -gt 8 -and $end[0] -lt 2) 'A dense seam carried too much of a large load.'
        Assert-Garment ($end[1] -lt $start[1]*.5) 'Excess tension remained on the anchored patch.'
        Assert-Garment ([Math]::Abs($world[0].z-.16) -lt .0001) 'The waistband slipped.'
        Assert-Garment ([Math]::Abs($world[-1].z-.16-.68*$sign) -lt .0001) 'The cuff slipped.'
        Assert-Garment (!$field.GetField('pending',$flags).GetValue($cloth).Contains($true)) 'Dirty seam queue.'
        $total++
    }
}
$frames=0
foreach($fps in 24,30,60,120){
    foreach($armor in 10,90){
        $fighter.stats.armor=$armor
        $dt=[single](1/$fps)
        Set-RigValue $view skinDelta $dt
        Set-RigValue $cloth warm $false
        $lame.GetMethod('Reset',$flags).Invoke($plate,$null)
        $peak=0
        $articulation=0
        for($i=0;$i -lt $fps*3;$i++){
            $t=$i/$fps
            $m=[UnityEngine.Matrix4x4]::identity
            $m.m03=if($t -lt 1){.08*[Math]::Sin(2*[Math]::PI*$t)}else{0}
            $matrix[0]=$m
            $step.Invoke($cloth,@($view,$dt))
            Set-RigValue $cloth warm $true
            $tip=$offset.GetValue($lower[0])
            $peak=[Math]::Max($peak,[double]$tip.magnitude)
            Assert-Garment ($offset.GetValue($upper[0]).magnitude -lt .02301 -and $tip.magnitude -lt .04701) "Runaway hem at $fps fps."
            $step.Invoke($cloth,@($view,[single]0))
            Assert-Garment (($offset.GetValue($lower[0])-$tip).sqrMagnitude -eq 0) 'A pose correction advanced cloth time.'
            $angle=.65*[Math]::Sin(6*$t)
            $axis=[UnityEngine.Vector3]::new([Math]::Cos($angle),[Math]::Sin($angle),0)
            foreach($k in 0,1,2){
                $tops[$k]=$axis*([single]($k*(.068+.015*[Math]::Cos($t*9))))
                $inputFrame=@($k,$axis,[UnityEngine.Vector3]::forward,[single].068)
                $suspend.Invoke($plate,$inputFrame)
                Assert-Garment ([Math]::Abs($inputFrame[1].magnitude-1) -lt .0001) 'Plate lost its unit frame.'
                $articulation=[Math]::Max($articulation,[double]($axis-$inputFrame[1]).magnitude)
                if($k){Assert-Garment (($centres[$k]-$centres[$k-1]).magnitude -le .07236) 'Disconnected shoulder lames.'}
            }
            Set-RigValue $plate live $true
            $frames++
        }
        Assert-Garment ($peak -gt .002 -and $tip.magnitude -lt .0005) 'Pinned or undamped hem.'
        Assert-Garment ($articulation -gt .001) 'No movement on the shoulder hinges.'
    }
}
"Passed $total loaded patches and $frames garment frames at 24, 30, 60 and 120 fps, with light and heavy armor."

# A supported apron must follow a rising knee immediately. On withdrawal
# its free end falls back independently of render cadence and never reverses.
$ventType=$field.GetNestedType('ApronRelease','NonPublic')
$follow=$ventType.GetMethod('Follow',$flags)
foreach($fps in 24,30,60,120){
    $vent=[Activator]::CreateInstance($ventType)
    $dt=[single](1/$fps)
    $rise=$follow.Invoke($vent,@([single]45,$dt,$false))
    Assert-Garment ($rise -eq 0) 'Apron lagged behind the advancing knee.'
    $corrected=$follow.Invoke($vent,@([single]0,[single]0,$false))
    Assert-Garment ($corrected -le 9) 'Zero-time pose correction exceeded the arc limit.'
    $null=$follow.Invoke($vent,@([single]75,[single]0,$false))
    Assert-Garment ($follow.Invoke($vent,@([single]45,[single]0,$false)) -eq 0) 'Pose correction changed stored support.'
    $last=9.0
    for($i=1;$i -le $fps;$i++){
        $gap=$follow.Invoke($vent,@([single]0,$dt,$false))
        Assert-Garment ($gap -ge 0 -and $gap -le $last) "Unstable apron at $fps fps."
        if($i -eq $fps/6){
            Assert-Garment ($gap -gt .6 -and $gap -lt 1.1) 'Abrupt release or lingering float.'
            $paused=$follow.Invoke($vent,@([single]0,[single]0,$false))
            Assert-Garment ($paused -eq $gap) 'Apron advanced on a repeated sample.'
        }
        $last=$gap
    }
    Assert-Garment ($last -lt .001) 'The apron did not settle.'
    $null=$follow.Invoke($vent,@([single]50,$dt,$false))
    Assert-Garment ($follow.Invoke($vent,@([single]0,$dt,$true)) -eq 0) 'Stale release after a reset.'
}

"Passed four apron release cadences including repeated pose samples."

# Fit and weld the actual Sumo garment before testing it. Only the arena
# root moves. Measure only vertices in the cleaned draw list, after seam
# projection, before portrait subdivision and shading.
$roster=Get-Content "$PSScriptRoot/../../../Unity/Assets/Resources/Bloodlines.json" -Raw | ConvertFrom-Json
$sumo=$roster.entries | Where-Object { $_.number -eq 51 }
Assert-Garment ($null -ne $sumo.armor) 'Missing Sumo armor rating.'
$fighter.stats.armor=$sumo.armor
Set-RigValue $cloth identity 51
Set-RigValue $cloth tunic $false
$r=[IO.BinaryReader]::new([IO.File]::OpenRead((Resolve-Path "$PSScriptRoot/../../../Unity/Assets/StreamingAssets/Expansion/51.bytes")))
try{
    if($r.ReadUInt32() -ne 0x31505247 -or $r.ReadInt32() -ne 51){throw "Wrong scan format or roster number"}
    $count=$r.ReadInt32();$size=$r.ReadInt32();$bones=$r.ReadInt32()
    $names=[string[]]::new($bones);$bind=[UnityEngine.Vector3[]]::new($bones)
    for($i=0;$i -lt $bones;$i++){
        $names[$i]=$r.ReadString()
        $bind[$i]=[UnityEngine.Vector3]::new($r.ReadSingle(),$r.ReadSingle(),-$r.ReadSingle())
    }
    $hips=$names.IndexOf('Hips');$leg=[int[]]@($names.IndexOf('RightUpLeg'),$names.IndexOf('LeftUpLeg'))
    $arm=[int[]]@($names.IndexOf('RightArm'),$names.IndexOf('LeftArm'))
    Set-RigValue $cloth hips $hips;Set-RigValue $cloth leg $leg;Set-RigValue $cloth arm $arm;Set-RigValue $cloth chest ($names.IndexOf('Spine2'));Set-RigValue $cloth bind $bind
    $source=[UnityEngine.Vector3[]]::new($count);$normals=[UnityEngine.Vector3[]]::new($count)
    $hems=[single[]]::new($count)
    for($i=0;$i -lt $count;$i++){$source[$i]=[UnityEngine.Vector3]::new($r.ReadSingle(),$r.ReadSingle(),-$r.ReadSingle())}
    for($i=0;$i -lt $count;$i++){$normals[$i]=[UnityEngine.Vector3]::new($r.ReadSingle(),$r.ReadSingle(),-$r.ReadSingle())}
    $r.BaseStream.Position+=$count*8
    Set-RigValue $cloth joints ($r.ReadBytes(4*$count));Set-RigValue $cloth weights ($r.ReadBytes(4*$count))
    $world=$source.Clone()
    Set-RigValue $cloth normal $normals; Set-RigValue $cloth source $source; Set-RigValue $cloth world $world;Set-RigValue $cloth hems $hems
    $triangles=[int[]]::new($size)
    for($i=0;$i -lt $size;$i+=3){
        $triangles[$i]=$r.ReadUInt16();$triangles[$i+2]=$r.ReadUInt16();$triangles[$i+1]=$r.ReadUInt16()
    }
}finally{$r.Dispose()}
Set-RigValue $cloth spine ($names.IndexOf('Spine'))
Set-RigValue $cloth spine1 ($names.IndexOf('Spine1'))
Set-RigValue $cloth head ($names.IndexOf('Head'))
Set-RigValue $cloth direction $normals.Clone()
$triangles=$field.GetMethod('CleanShells',$flags).Invoke($cloth,@(,$triangles))
$field.GetMethod('FitRikishi',$flags).Invoke($cloth,@(,$triangles))
$field.GetMethod('FitWrap',$flags).Invoke($cloth,$null)
$field.GetMethod('Tailor',$flags).Invoke($cloth,@(,$triangles))
$matrix=New-RigArray $cloth transform $bones
foreach($i in 0..($bones-1)){$matrix[$i]=[UnityEngine.Matrix4x4]::identity}
foreach($name in 'trailing','previous','filtered','speed'){$null=New-RigArray $cloth $name 3}
$reset=$field.GetMethod('ResetDrape',$flags)
$settle=$field.GetMethod('SettleFolds',$flags)
$dt=[single](1/60)
$drawn=[Collections.Generic.HashSet[int]]::new([int[]]$triangles)
Set-RigValue $cloth warm $true
$reset.Invoke($cloth,$null)
$step.Invoke($cloth,@($view,$dt))
[array]::Copy($source,$world,$count)
$settle.Invoke($cloth,@([UnityEngine.Matrix4x4]::identity))
$still=$world.Clone()
foreach($sign in -1,1){
    $reset.Invoke($cloth,$null)
    Set-RigValue $view floorX ([single]0)
    Set-RigValue $view floorY ([single]0)
    $step.Invoke($cloth,@($view,$dt))
    $peak=0.0;$countActive=0
    for($frame=1;$frame -le 60;$frame++){
        $d=[Math]::Min(6,$frame)
        Set-RigValue $view floorX ([single]($sign*.042*$d))
        Set-RigValue $view floorY ([single](.023*$d))
        $step.Invoke($cloth,@($view,$dt))
        [array]::Copy($source,$world,$count)
        $settle.Invoke($cloth,@([UnityEngine.Matrix4x4]::identity))
        # Compare the solved surface against the same motionless local rig.
        $ms=0.0;$active=0
        foreach($i in $drawn){
            $n=($world[$i]-$still[$i]).sqrMagnitude
            if($n -gt $ms){$ms=$n}
            if($n -gt .00000001){
                $active++
                Assert-Garment ($source[$i].y -gt .53 -and $source[$i].y -lt .84) 'Wrap displaced the upper binding or skin.'
                if($frame -eq 1){
                    Assert-Garment (($world[$i].x-$still[$i].x)*$sign -le .000001 -and $world[$i].y -le $still[$i].y+.000001) 'Inverted root inertia.'
                }
            }
        }
        $countActive=[Math]::Max($countActive,$active)
        $peak=[Math]::Max($peak,$ms)
    }
    Assert-Garment ($countActive -gt 300 -and $peak -gt .001*.001 -and $peak -lt .009*.009) 'Wrap failed to move or came loose.'
    Assert-Garment ($ms -lt .0001*.0001) 'Persistent oscillation at rest.'
    Set-RigValue $view floorX ([single]2)
    $step.Invoke($cloth,@($view,$dt))
    Assert-Garment ($offset.GetValue($lower[0]).sqrMagnitude -eq 0) 'Teleport retained wrap momentum.'
    "Sumo impulse {0}, {1} rendered vertices moved over 0.1 mm. Peak {2:F3} mm, remaining offset at one second {3:F3} mm." -f $sign,$countActive,(1000*[Math]::Sqrt($peak)),(1000*[Math]::Sqrt($ms))
}
