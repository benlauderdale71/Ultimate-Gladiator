# Verify a finished MP4. Supply paths to local FFmpeg tools if they are not on PATH.
param(
    [Parameter(Mandatory)][string]$Movie,
    [string]$Probe='ffprobe',
    [string]$Decoder='ffmpeg',
    [ValidateSet(30,60)][int]$Rate=60,
    [switch]$Silent
)
$ErrorActionPreference='Stop'
$path=(Resolve-Path -LiteralPath $Movie).Path
$metadata=& $Probe -v error -show_entries stream=codec_type,codec_name,width,height,r_frame_rate,duration,nb_frames,channels,sample_rate -of json $path
if($LASTEXITCODE){throw 'Cannot read the movie container. Check whether recording has finished.'}
$streams=($metadata|ConvertFrom-Json).streams
$v=@($streams | Where-Object codec_type -eq 'video')
$a=@($streams | Where-Object codec_type -eq 'audio')
if($v.Count -ne 1){throw 'Expected a single video track.'}
if($Silent -and $a.Count -ne 0){throw 'Found unexpected audio in a silent review.'}
if(!$Silent -and $a.Count -ne 1){throw 'Expected one sound track. For a silent review pass -Silent.'}
$v=$v[0]
if($v.width -ne 3840 -or $v.height -ne 2160 -or $v.r_frame_rate -ne "$Rate/1"){
    throw "Expected a native 3840 x 2160 track at $Rate fps."
}
if(!$Silent){
    $a=$a[0]
    if($a.channels -ne 2 -or $a.sample_rate -ne '48000'){throw 'Expected 48 kHz stereo.'}
    if([Math]::Abs([double]$v.duration-[double]$a.duration) -gt .05){
        throw 'Picture and audio differ by more than 50 milliseconds.'
    }
}
if([Math]::Abs([double]$v.duration*$Rate-[double]$v.nb_frames) -gt 1){
    throw 'Frame count differs from the stated frame rate and duration.'
}
# Decode the requested streams to completion. This also detects incomplete frames.
& $Decoder -nostdin -hide_banner -loglevel error -xerror -threads 3 -i $path -map 0:v:0 -map '0:a:0?' -f null -
if($LASTEXITCODE){throw 'Frame or audio decode failed.'}
[pscustomobject]@{
    Movie=[IO.Path]::GetFileName($path)
    Video="$($v.codec_name) $($v.width) x $($v.height) $Rate fps"
    Frames=[int]$v.nb_frames
    Seconds=[double]$v.duration
    Audio=if($Silent){'Silent review'}else{"$($a.codec_name) $($a.sample_rate) Hz stereo"}
    DurationDifferenceMs=if(!$Silent){[Math]::Round([Math]::Abs([double]$v.duration-[double]$a.duration)*1000,1)}
}
