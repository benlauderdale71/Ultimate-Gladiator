# Verify that each proof came from this run, with the right publication ID.
param([Parameter(Mandatory)][string]$Folder,
      [Parameter(Mandatory)][datetime]$StartedUtc,
      [switch]$RequireFaces)
$ErrorActionPreference='Stop'
$log=Join-Path $Folder 'player.log'
if((Get-Item -LiteralPath $log).LastWriteTimeUtc -lt $StartedUtc){throw 'Stale player log'}
$lines=Get-Content -LiteralPath $log
$ids=@($lines|ForEach-Object {if($_ -match '^CAST_OK (\d+) hits=[1-9]\d* winner=-?\d+$'){[int]$Matches[1]}})
$groups=@('CastProof')
if($RequireFaces -or (Test-Path (Join-Path $Folder 'FaceProof'))){$groups+='FaceProof'}
# Repeated screenshots can have valid headers, lengths and timestamps.
# Check every complete file per view and report the two implicated slots.
$seen=@{}
foreach($id in 1..114){
    if(@($ids|Where-Object {$_ -eq $id}).Count -ne 1){throw "Missing or repeated result for fighter $id"}
    foreach($group in $groups){
        $proof=Join-Path $Folder ("$group/{0:D3}.jpg" -f $id)
        $item=Get-Item -LiteralPath $proof -ErrorAction SilentlyContinue
        if(!$item -or $item.Length -lt 1000 -or $item.LastWriteTimeUtc -lt $StartedUtc){
            throw "Missing, stale or short $group render for fighter $id"
        }
        $image=[IO.File]::OpenRead($item.FullName)
        try{
            if($image.ReadByte() -ne 255 -or $image.ReadByte() -ne 216){throw "Invalid $group JPEG for fighter $id"}
            $null=$image.Seek(-2,[IO.SeekOrigin]::End)
            if($image.ReadByte() -ne 255 -or $image.ReadByte() -ne 217){throw "Truncated $group JPEG for fighter $id"}
        }finally{$image.Dispose()}
        $fingerprint=$group+'-'+(Get-FileHash -LiteralPath $proof -Algorithm SHA256).Hash
        if($seen.ContainsKey($fingerprint)){
            throw "Duplicate $group render for fighter $id and fighter $($seen[$fingerprint])"
        }
        $seen[$fingerprint]=$id
    }
}
if($ids.Count -ne 114 -or !($lines -match '^CAST_COMPLETE count=114 errors=0$')){throw 'Incomplete cast run'}
