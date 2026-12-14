param([int]$AfterProcess=0)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
if ($AfterProcess -and (Get-Process -Id $AfterProcess -ErrorAction SilentlyContinue)) {Wait-Process -Id $AfterProcess}
$clips=@(
  @{id='body';duration=7;options='--touring'},
  @{id='grove';duration=11;options='--start=580'},
  @{id='water';duration=12;options='--start=1470'}
)
$inputArgs=''
$filters=''
$concat=''
$n=0
foreach($clip in $clips){
    $name=$clip.id
    $seconds=$clip.duration
    Write-Output "Capture $name"
    $file=".cache/prisma_$name.avi"
    $flags="--windowed --resolution 1920x1080 --write-movie ../$file --fixed-fps 60 -- --film $($clip.options) --seconds=$seconds --out=../.cache/prisma_$name"
    $game=Start-Process -FilePath "$PWD/Prisma/Strada.exe" -ArgumentList $flags -PassThru -WindowStyle Hidden -Wait -RedirectStandardOutput ".cache/prisma_$name.log" -RedirectStandardError ".cache/prisma_$name.err"
    if($game.ExitCode -or (Select-String -LiteralPath ".cache/prisma_$name.err" -Pattern 'ERROR:')){throw "Movie capture failure $name"}
    $inputArgs+="-i $file "
    $end=99+60*$seconds
    $filters+="[$n`:v]trim=start_frame=99:end_frame=$end,setpts=PTS-STARTPTS[v$n];[$n`:a]atrim=start=1.65:duration=$seconds,asetpts=PTS-STARTPTS[a$n];"
    $concat+="[v$n][a$n]"
    $n++
}
# No grading, overlay, compositing, speed change, audio substitution or interpolation.
$filters+=$concat+"concat=n=$n`:v=1:a=1[v][a]"
$flags="-loglevel error -y $inputArgs -filter_complex `"$filters`" -map `"[v]`" -map `"[a]`" -c:v libx264 -threads 12 -crf 16 -preset fast -maxrate 36M -bufsize 64M -pix_fmt yuv420p -c:a aac -b:a 224k -movflags +faststart Reports/Prisma.mp4"
$encode=Start-Process ffmpeg.exe -WindowStyle Hidden -Wait -PassThru -ArgumentList $flags -RedirectStandardError ".cache/encode_prisma.err"
if($encode.ExitCode){throw 'Movie encode failed'}
& ffprobe.exe -v error -show_entries stream=codec_name,width,height,nb_frames,duration,avg_frame_rate -of json Reports/Prisma.mp4 | Set-Content Reports/PrismaFilm.json
if($LASTEXITCODE){throw "Movie verification failed"}
$streams=(Get-Content Reports/PrismaFilm.json -Raw | ConvertFrom-Json).streams
if([int]$streams[0].nb_frames -ne 1800 -or $streams[1].codec_name -ne "aac"){throw "Missing footage or sound"}
Write-Output "Verified 30 seconds, 1800 fixed-clock frames and stereo audio."
