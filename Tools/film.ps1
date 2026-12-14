param([int]$AfterProcess=0)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
if ($AfterProcess -and (Get-Process -Id $AfterProcess -ErrorAction SilentlyContinue)) {Wait-Process -Id $AfterProcess}
$clips=@(
  @{id='tour';duration=8;options='--touring'},
  @{id='day';duration=13;options=''},
  @{id='drift';duration=6;options='--start=1475 --touring'},
  @{id='rain';duration=24;options='--start=1300'},
  @{id='rail';duration=9;options='--crash'},
  @{id='rig';duration=4;options='--crash --rig'}
)
$inputArgs=''
$filters=''
$concat=''
$n=0
foreach($clip in $clips){
    $name=$clip.id
    $seconds=$clip.duration
    Write-Output "Capture $name"
    $file=".cache/film_$name.avi"
    $flags="--windowed --resolution 1920x1080 --write-movie ../$file --fixed-fps 60 -- --film $($clip.options) --seconds=$seconds --out=../.cache/film_$name"
    $game=Start-Process -FilePath "$PWD/Prisma/Strada.exe" -ArgumentList $flags -PassThru -WindowStyle Hidden -Wait -RedirectStandardOutput ".cache/film_$name.log" -RedirectStandardError ".cache/film_$name.err"
    if($game.ExitCode -or (Select-String -LiteralPath ".cache/film_$name.err" -Pattern 'ERROR:')){throw "Movie capture failure $name"}
    $inputArgs+="-i $file "
    $end=99+60*$seconds
    $filters+="[$n`:v]trim=start_frame=99:end_frame=$end,setpts=PTS-STARTPTS[v$n];[$n`:a]atrim=start=1.65:duration=$seconds,asetpts=PTS-STARTPTS[a$n];"
    $concat+="[v$n][a$n]"
    $n++
}
# No grading, overlay, compositing, speed change, audio substitution or interpolation.
$filters+=$concat+"concat=n=$n`:v=1:a=1[v][a]"
$flags="-loglevel error -y $inputArgs -filter_complex `"$filters`" -map `"[v]`" -map `"[a]`" -c:v libx264 -threads 12 -crf 18 -preset fast -maxrate 15M -bufsize 22M -pix_fmt yuv420p -c:a aac -b:a 224k -movflags +faststart .cache/final.mp4"
$encode=Start-Process ffmpeg.exe -WindowStyle Hidden -Wait -PassThru -ArgumentList $flags -RedirectStandardError ".cache/encode_final.err"
if($encode.ExitCode){throw 'Movie encode failed'}
# Three native-size crops for the droplet-motion check, each 10 frames apart.
& ffmpeg.exe -loglevel error -y -ss 11.9 -i .cache/film_rain.avi -vf "select='eq(n,0)+eq(n,10)+eq(n,20)',crop=278:202:298:0,tile=3x1" -frames:v 1 Reports/Droplets.png
if($LASTEXITCODE){throw 'Droplet capture failed'}
Copy-Item -LiteralPath '.cache/final.mp4' -Destination 'Reports/Strada.mp4' -Force
Write-Output 'Capture complete'
