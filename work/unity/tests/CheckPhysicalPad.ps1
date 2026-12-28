# Raw Windows hardware only. Never sends events or changes game settings.
[CmdletBinding()]
param([ValidateRange(0,180)][int]$Seconds=0,[ValidateRange(0,3)][int]$Port=0,
      [switch]$RequireReconnect,[switch]$RequirePass)
$ErrorActionPreference='Stop'
if(!('Gladiators.PadHardware' -as [type])){
    Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
namespace Gladiators {
    [StructLayout(LayoutKind.Sequential)]
    public struct PadState {
        public uint Packet;
        public ushort Buttons;
        public byte LeftTrigger,RightTrigger;
        public short X,Y,RX,RY;
    }
    public static class PadHardware {
        [DllImport("xinput1_4.dll")]
        public static extern uint XInputGetState(uint index,out PadState state);
    }
}
"@
}
function Read-PhysicalPad([int]$Index){
    $state=[Gladiators.PadState]::new()
    $code=[Gladiators.PadHardware]::XInputGetState($Index,[ref]$state)
    if($code -eq 0){return $state}
    if($code -ne 1167){throw "XInput port $Index returned $code"}
}
$ports=@(0..3|Where-Object {$null -ne (Read-PhysicalPad $_)})
if($Seconds -eq 0 -or $ports -notcontains $Port){
    [pscustomobject]@{Connected=$ports;Port=$Port;Tested=$false}
    if($RequirePass){throw 'Timed controller evidence unavailable'}
    return
}
Write-Host 'Center the left stick, sweep in four directions, then center again.'
Write-Host 'Press A B X Y, both bumpers, Back and Start. Hold Down, press L3 then R3, and release.'
if($RequireReconnect){Write-Host 'Disconnect and reconnect on the same index.'}
$clock=[Diagnostics.Stopwatch]::StartNew()
$seen=0;$directions=0;$centered=$false;$returned=$false;$active=$true
$lost=$false;$back=$false;$chord=$false;$down=$false;$pressed=0
$samples=0;$events=0;$lastPacket=$null
while($clock.Elapsed.TotalSeconds -lt $Seconds){
    $v=Read-PhysicalPad $Port
    if($null -eq $v){
        $lost=$true;$active=$false;$down=$false;$pressed=0
        Start-Sleep -Milliseconds 90
        continue
    }
    if(!$active){$active=$true;$back=$true;$lastPacket=$null}
    $samples++
    if($v.Packet -ne $lastPacket){$lastPacket=$v.Packet;$events++}
    if([Math]::Abs([int]$v.X) -lt 7500 -and [Math]::Abs([int]$v.Y) -lt 7500){
        $centered=$true
        if($directions -eq 15){$returned=$true}
    }
    if($centered){
        if($v.X -gt 16000){$directions=$directions -bor 1}
        if($v.X -lt -16000){$directions=$directions -bor 2}
        if($v.Y -gt 16000){$directions=$directions -bor 4}
        if($v.Y -lt -16000){$directions=$directions -bor 8}
        $seen=$seen -bor $v.Buttons
        if($down -and $v.Y -lt -16000 -and ($v.Buttons -band 192) -eq 192 -and ($pressed -band 128) -eq 0){$chord=$true}
        $down=$v.Y -lt -16000
        $pressed=$v.Buttons
    }
    Start-Sleep -Milliseconds 8
}
$ok=$active -and $returned -and $chord -and ($seen -band 0xF3F0) -eq 0xF3F0 -and (!$RequireReconnect -or $back)
[pscustomobject]@{Port=$Port;Tested=$true;Passed=$ok;InputPackets=$events;Samples=$samples
    DefaultButtons=($seen -band 0xF3F0) -eq 0xF3F0;StickAndCenter=$returned;DefenseChord=$chord
    Disconnected=$lost;Reconnected=$back;OnlineAtEnd=$active}
if($RequirePass -and !$ok){throw 'Physical gamepad coverage incomplete'}
