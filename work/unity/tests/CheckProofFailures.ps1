# Exercise evidence failures on private copies. The source log and player images stay intact.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$cast=(Resolve-Path -LiteralPath $Folder).Path
$t=$PSScriptRoot
$time=(Get-Item "$cast/player.log").CreationTimeUtc.AddSeconds(-1)
& "$t/CheckCastEvidence.ps1" -Folder $cast -StartedUtc $time -RequireFaces
'Baseline PASS'
$proofs=Join-Path ([IO.Path]::GetTempPath()) ("Gladiators-Proofs-"+[guid]::NewGuid().ToString('N'))
$null=New-Item $proofs -ItemType Directory -Force
Copy-Item "$cast/player.log" $proofs
foreach($dir in 'CastProof','FaceProof'){
 $null=New-Item "$proofs/$dir" -ItemType Directory -Force
 Copy-Item "$cast/$dir/*.jpg" "$proofs/$dir" -Force
}
function Confirm-Failure([string]$message){
 try{& "$t/CheckCastEvidence.ps1" -Folder $proofs -StartedUtc $time -RequireFaces}catch{
   if($_.Exception.Message -notmatch $message){throw};"Caught $($_.Exception.Message)";return
 }
 throw "Missed $message"
}
# A body hidden during a side swap used to pass file, hash and renderer checks.
foreach($group in 'CastProof','FaceProof'){
    $dark=[Drawing.Bitmap]::new(480,270)
    try{$dark.Save("$proofs/$group/017.jpg",[Drawing.Imaging.ImageFormat]::Jpeg)}finally{$dark.Dispose()}
    Confirm-Failure "Empty or incorrectly sized $group render for fighter 17"
    Copy-Item "$cast/$group/017.jpg" "$proofs/$group/017.jpg" -Force
}
Rename-Item -LiteralPath "$proofs/FaceProof/038.jpg" -NewName '038.held'
Confirm-Failure 'fighter 38'
Rename-Item -LiteralPath "$proofs/FaceProof/038.held" -NewName '038.jpg'
(Get-Item "$proofs/CastProof/051.jpg").LastWriteTimeUtc=$time.AddMinutes(-5)
Confirm-Failure 'fighter 51'
Copy-Item "$cast/CastProof/051.jpg" "$proofs/CastProof" -Force
$bad=[IO.File]::OpenWrite("$proofs/FaceProof/074.jpg")
try{$bad.SetLength(1536)}finally{$bad.Dispose()}
Confirm-Failure 'fighter 74'
Copy-Item "$cast/FaceProof/074.jpg" "$proofs/FaceProof" -Force
Copy-Item "$cast/FaceProof/054.jpg" "$proofs/FaceProof/055.jpg" -Force
Confirm-Failure 'Duplicate FaceProof render for fighter 55 and fighter 54'
Copy-Item "$cast/FaceProof/055.jpg" "$proofs/FaceProof/055.jpg" -Force
Get-Content "$cast/player.log" |Where-Object {$_ -notmatch '^CAST_OK 24 '}|Set-Content "$proofs/player.log"
Confirm-Failure 'fighter 24'
Copy-Item "$cast/player.log" "$proofs/player.log" -Force
& "$t/CheckCastEvidence.ps1" -Folder $proofs -StartedUtc $time -RequireFaces
'Restored PASS'
Write-Output "Diagnostic copies in $proofs"
