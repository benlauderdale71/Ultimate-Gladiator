# Replay production detection and input clearing with a scripted clock, device
# list and button state. This never polls a physical controller or measures
# button-to-display latency. Run in a fresh PowerShell process.
$ErrorActionPreference='Stop'
$src=Join-Path $PSScriptRoot '../../../Unity/Assets/Scripts'
function Read-GladiatorRegion([string]$File,[string]$From,[string]$To) {
    $text=Get-Content -LiteralPath (Join-Path $src $File) -Raw
    $start=$text.IndexOf($From,[StringComparison]::Ordinal)
    if($start -lt 0){throw "Missing $From"}
    $stop=$text.IndexOf($To,$start,[StringComparison]::Ordinal)
    if($stop -le $start){throw "Missing $To"}
    return $text.Substring($start,$stop-$start)
}
$code=@'
using System;
public class PadReplay {
    class Time { public static float unscaledTime; }
    class Input {
        public static string[] names;
        public static string[] GetJoystickNames(){return names;}
        public static float GetAxisRaw(string name){return 0;}
    }
    class Mathf { public static float Abs(float value){return Math.Abs(value);} }
    enum KeyCode { None, Test }
    struct InputFrame { public bool left,right,jump,guard,dash; }
    class Actor {
        public int mobility=1,evadeRequest=1,deflectTime=1;
        public Queue strokes=new Queue(),buttons=new Queue();
    }
    class Queue {
        public bool active=true;
        public void Release(){active=false;}
        public void Clear(){active=false;}
    }
    class Match { public bool finished,simulation; public Actor left=new Actor(); }
    Match duel=new Match();
    object watched;
    KeyCode click=KeyCode.Test;
    InputFrame input=new InputFrame{left=true,right=true,guard=true,jump=true,dash=true};
    bool paused,advancePose=true,pressed;
    void CancelBrowse(){}
    void ResetPacing(){}
    bool PadPressed(){return pressed;}
    string peerMessage;
    float peerUntil;
'@
$code+=Read-GladiatorRegion DesktopControls.cs 'int padX,padY' 'bool PadPressed()'
$code+=Read-GladiatorRegion DesktopControls.cs 'static int StickAxis(' '// Keep the number pad'
$code+=Read-GladiatorRegion BattleArena.cs 'void SuspendFight()' 'void RecoverDisplay()'
$code+=@'
    static void Require(bool ok,string what){if(!ok)throw new Exception(what);}
    static readonly string[] devices={"Pad A",null," "},gone={"",null};
    void Trace(int rate,int delay,int side,bool button){
        Time.unscaledTime=0;Input.names=devices;
        if(button)pressed=true;else ReadStick(side*.61f,0);
        Require(!PadLost()&&padInUse&&previousPads==1,"bind");
        pressed=false;
        int tick=0;
        while(++tick<=delay){
            Time.unscaledTime=(float)tick/rate;
            Require(!PadLost()&&!paused,"spurious pause");
        }
        int removal=tick;
        Input.names=gone;
        while(true){
            Time.unscaledTime=(float)tick/rate;
            if(PadLost())break;
            Require(++tick-removal<=rate/2+1,"lost controller never detected");
        }
        var f=duel.left;
        Require(paused&&!padInUse&&waitForNeutral&&click==KeyCode.None&&!advancePose&&
            !input.guard&&!input.jump&&!input.dash&&!input.left&&!input.right&&
            !f.strokes.active&&!f.buttons.active&&f.mobility==0&&f.evadeRequest==0&&
            f.deflectTime==0&&peerMessage.Length>0&&peerUntil>Time.unscaledTime,"stale input");
        Input.names=devices;
        for(int i=1;i<=rate;i++){
            Time.unscaledTime=(float)(tick+i)/rate;
            ReadStick(side,-side);
            Require(!PadLost()&&paused&&padX==0&&padY==0&&moveX==0&&moveY==0,"resume on deflection");
        }
        ReadStick(0,0);
        Require(!waitForNeutral&&paused,"rearm");
        paused=false;
        ReadStick(side,-side);
        Require(!PadLost()&&padInUse&&moveX==side&&moveY==-side,"new input");
        ReadStick(side,-side);
        Require(moveX==0&&moveY==0,"duplicate press");
        Input.names=gone;Time.unscaledTime+=1;
        Require(PadLost()&&paused,"second loss");
    }
    public static int Run(){
        int n=0;
        foreach(int rate in new[]{24,30,60,90,120,144,240})
            for(int delay=0;delay<rate;delay++)
                foreach(int side in new[]{-1,1})
                    foreach(bool button in new[]{true,false}){
                        new PadReplay().Trace(rate,delay,side,button);n++;
                    }
        for(int i=0;i<5;i++){
            var p=new PadReplay();p.padInUse=true;p.previousPads=1;Input.names=gone;
            if(i==0)p.duel=null;
            if(i==1)p.duel.simulation=true;
            if(i==2)p.duel.finished=true;
            if(i==3)p.watched=new object();
            if(i==4)p.padInUse=false;
            Require(!p.PadLost()&&!p.paused,"inactive input paused");
        }
        return n;
    }
}
'@
Add-Type -TypeDefinition $code
$count=[PadReplay]::Run()
if($count -ne 2832){throw "Unexpected replay count $count"}
Write-Output "$count simulated two-disconnect sequences passed plus five inactive cases. No physical latency measurement."
