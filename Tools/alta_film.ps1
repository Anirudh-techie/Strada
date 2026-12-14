param([int]$AfterProcess=0)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
if ($AfterProcess -and (Get-Process -Id $AfterProcess -ErrorAction SilentlyContinue)) {Wait-Process -Id $AfterProcess}
$clips=@(
  @{id='coupe';duration=9;options='--touring --car=rs'},
  @{id='forest';duration=14;options='--car=c7 --start=2420'},
  @{id='rain';duration=12;options='--car=r35 --start=1430'}
)
$inputArgs=''
$filters=''
$concat=''
$n=0
foreach($clip in $clips){
    $name=$clip.id
    $seconds=$clip.duration
    Write-Output "Capture $name"
    $file=".cache/alta_film_$name.avi"
    $flags="--windowed --resolution 1920x1080 --write-movie ../$file --fixed-fps 60 -- --film $($clip.options) --seconds=$seconds --out=../.cache/alta_film_$name"
    $game=Start-Process -FilePath "$PWD/Alta/Strada.exe" -ArgumentList $flags -PassThru -WindowStyle Hidden -Wait -RedirectStandardOutput ".cache/alta_film_$name.log" -RedirectStandardError ".cache/alta_film_$name.err"
    if($game.ExitCode -or (Select-String -LiteralPath ".cache/alta_film_$name.err" -Pattern 'ERROR:')){throw "Movie capture failure $name"}
    $inputArgs+="-i $file "
    $end=99+60*$seconds
    $filters+="[$n`:v]trim=start_frame=99:end_frame=$end,setpts=PTS-STARTPTS[v$n];[$n`:a]atrim=start=1.65:duration=$seconds,asetpts=PTS-STARTPTS[a$n];"
    $concat+="[v$n][a$n]"
    $n++
}
# No grading, overlay, compositing, speed change, audio substitution or interpolation.
$filters+=$concat+"concat=n=$n`:v=1:a=1[v][a]"
$flags="-loglevel error -y $inputArgs -filter_complex `"$filters`" -map `"[v]`" -map `"[a]`" -c:v libx264 -threads 12 -crf 18 -preset fast -maxrate 25M -bufsize 34M -pix_fmt yuv420p -c:a aac -b:a 224k -movflags +faststart .cache/alta_preview.mp4"
$encode=Start-Process ffmpeg.exe -WindowStyle Hidden -Wait -PassThru -ArgumentList $flags -RedirectStandardError ".cache/encode_alta.err"
if($encode.ExitCode){throw 'Movie encode failed'}
Copy-Item -LiteralPath '.cache/alta_preview.mp4' -Destination 'Reports/Alta.mp4' -Force
Write-Output 'Capture complete'
