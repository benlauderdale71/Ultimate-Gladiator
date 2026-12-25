# Sample the center of the actual rendered frames, excluding letterboxing.
# A lost body shader can give a valid timing result and no Unity errors.
param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
$failed=@()
foreach($who in "Viking","Sumo","Monk","Seal"){
    foreach($mode in "arcade","simulation","native"){
        $name="$who.$mode.png"
        $image=[System.Drawing.Bitmap]::new((Get-Item -LiteralPath (Join-Path $Folder $name)).FullName)
        try{
            $black=0
            $run=0
            for($y=20;$y -lt 100;$y++){
                $streak=0
                for($x=46;$x -lt 166;$x++){
                    $color=$image.GetPixel([int]($x*$image.Width/212),[int]($y*$image.Height/120))
                    if($color.R -le 16 -and $color.G -le 16 -and $color.B -le 16){
                        $black++
                        $streak++
                        $run=[Math]::Max($run,$streak)
                    }else{$streak=0}
                }
            }
            Write-Output "$name dark=$black/9600 longest=$run"
            # Fixed FrameTest cameras only. Flag a contiguous dark
            # area covering more than three percent of the sampled region.
            if($black -gt 300 -and $run -gt 10){$failed+=$name}
        }finally{$image.Dispose()}
    }
}
if($failed.Count){throw "Inspect possible shader loss in $($failed -join ', ')"}
