# Run once per Windows GPU model, using a byte-for-byte copy of the same build.
# Each directory retains its own unedited traces and package manifests.
[CmdletBinding()]
param([string[]]$OtherRuns=@(),[ValidateSet('Q27c','Q28')][string]$Preview='Q28')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../Unity").Path
$variant="QualityPreview$Preview"
$stamp="QualityPreview / $Preview-29Dec"
$build="$root/Builds/$variant"
$output="$root/Logs/Hardware-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
$null=New-Item -ItemType Directory -Path $output
Write-Host "Hardware evidence in $output"
function Save-PreviewIdentity([string]$name){
    node "$PSScriptRoot/CheckPackageIdentity.cjs" capture $build $stamp |
        Set-Content -LiteralPath "$output/$name.json" -Encoding utf8
    if($LASTEXITCODE){throw "Unable to verify $name package"}
}
$arcade=$null
$film=$null
Save-PreviewIdentity before
& "$PSScriptRoot/MeasureRoster.ps1" -Variant $variant -ExpectedBuild $stamp -Samples 96 -EvidencePath ([ref]$arcade)
& "$PSScriptRoot/MeasurePlayer.ps1" -Variant $variant -Api D3D12 -MotionUhd -Pairs Viking -DurationSeconds 90 -EvidencePath ([ref]$film)
Save-PreviewIdentity after
Copy-Item -LiteralPath "$arcade/player.log" -Destination "$output/Arcade.log"
Copy-Item -LiteralPath "$film/Viking.log" -Destination "$output/Simulation.log"
foreach($sample in @("$arcade/host.json","$film/Viking.host.json")){
    if(Test-Path -LiteralPath $sample){Copy-Item -LiteralPath $sample -Destination $output}
}
$files=foreach($run in (@($output)+$OtherRuns)){
    foreach($file in 'before.json','after.json','Arcade.log','Simulation.log'){
        (Resolve-Path -LiteralPath (Join-Path $run $file)).Path
    }
}
node "$PSScriptRoot/CheckPreviewEvidence.cjs" @files |
    Set-Content -LiteralPath "$output/result.json" -Encoding utf8
if($LASTEXITCODE -notin 0,2){throw "Invalid hardware evidence in $output"}
$report=Get-Content -LiteralPath "$output/result.json" -Raw | ConvertFrom-Json
foreach($row in $report.results){
    [pscustomobject]@{GPU=$row.config.gpu;ArcadeFPS=$row.arcade.fps;ArcadeLate=$row.arcade.late;
        FilmFPS=$row.simulation.fps;FilmLate=$row.simulation.late}
}
if(!$report.multipleModels){Write-Warning 'Another physical GPU model is required.'}
if(!$report.allTracesOnTime){Write-Warning 'Frame deadlines missed.'}
if(!$report.pass){throw "Production gate still open. See $output/result.json"}
