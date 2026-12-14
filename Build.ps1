# Run from this project using PowerShell. A Windows x64 release uses the packaged art.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
New-Item -ItemType Directory -Force .cache,Alta,Reports | Out-Null
if (!(Test-Path Game/Art/Pass.bin) -or !(Test-Path Game/Sound/FlatSix.bin)) {
    python Tools/media.py
    if ($LASTEXITCODE) { throw 'Media restore failed. Check GitHub CLI authentication or supply .cache/Strada-Media.zip.' }
}
$exportPath=(Join-Path $PSScriptRoot 'Alta\Strada.exe')
if(Get-Process -Name Strada -ErrorAction SilentlyContinue | Where-Object Path -eq $exportPath){throw 'Alta is running. Exit this build before exporting again.'}
[IO.File]::WriteAllText("$PSScriptRoot\.cache\Alta.pending",'Export in progress')
$engine = Join-Path $PSScriptRoot '.cache\Godot_v4.6.3-stable_mono_win64\Godot_v4.6.3-stable_mono_win64_console.exe'
if (!(Test-Path -LiteralPath $engine) -or !(Test-Path -LiteralPath '.cache\templates\windows_release_x86_64.exe')) {
    if (!(Test-Path -LiteralPath '.cache\py\Scripts\python.exe')) {
        python -m venv .cache/py
        if ($LASTEXITCODE) { throw 'Python venv setup failed' }
    }
    & .cache\py\Scripts\python.exe -m pip install requests
    & .cache\py\Scripts\python.exe Tools/setup.py
    if ($LASTEXITCODE) { throw 'Godot setup failed' }
}
function Invoke-StradaEngine([string]$Arguments, [string]$Log) {
    $process = Start-Process -FilePath $engine -WindowStyle Hidden -Wait -PassThru -ArgumentList "--headless --path Game $Arguments" -RedirectStandardOutput ".cache/$Log.log" -RedirectStandardError ".cache/$Log.err"
    if ($process.ExitCode -or (Select-String -LiteralPath ".cache/$Log.err" -Pattern '^ERROR:')) {
        Get-Content -LiteralPath ".cache/$Log.err" -Tail 25
        throw "Godot $Log failed"
    }
}
& .\Tools\compile.cmd
if ($LASTEXITCODE) { throw 'Vehicle compilation or validation failed' }
dotnet build Game/Strada.csproj -v:q
if ($LASTEXITCODE) { throw 'Managed build failed' }
function Invoke-ProjectOperation([string]$Arguments,[string]$Log) {
    for($attempt=1;$attempt -le 3;$attempt++){
        try {
            Invoke-StradaEngine $Arguments $Log
            return
        } catch {
            $errors=@(Select-String -LiteralPath ".cache/$Log.err" -Pattern '^ERROR:')
            if ($attempt -ge 3 -or $errors.Count -ne 1 -or $errors[0].Line -notlike '*EditorSettings not instantiated*android_sdk_path*') {throw}
            Write-Warning "Retrying $Log after Android settings initialization failed."
            Copy-Item -LiteralPath ".cache/$Log.err" -Destination ".cache/$Log-attempt-$attempt.err" -Force
        }
    }
}
Invoke-ProjectOperation '--import' 'import-project'
Invoke-ProjectOperation '--export-release Windows ../Alta/Strada.exe' 'windows'
if (!(Test-Path -LiteralPath 'Alta/data_Strada_windows_x86_64/Strada.dll')) {throw 'Missing managed assembly'}
Copy-Item -LiteralPath Game/StradaPhysics.dll -Destination Alta -Force
New-Item -ItemType Directory -Force Alta/Licenses | Out-Null
Copy-Item -Path Licenses/* -Destination Alta/Licenses -Force
Copy-Item -LiteralPath CONTROLS.txt,Rain.cmd,'Time attack.cmd','Mouse test.cmd' -Destination Alta -Force
# One-click road car launches, also usable in the extracted package.
$carNames = [ordered]@{rs='Porsche 911 GT3 RS'; r35='Nissan GT-R R35'; c7='Corvette Stingray C7'; nsx='Honda NSX'; c110='Skyline GT-R C110'}
foreach($entry in $carNames.GetEnumerator()){
    $target = Join-Path "$PSScriptRoot\Alta" ("Drive " + $entry.Value + ".cmd")
    $lines = @('@echo off','setlocal','cd /d "%~dp0"',('start "" "%~dp0Strada.exe" -- --car=' + $entry.Key + ' %*'))
    [IO.File]::WriteAllLines($target, $lines, [Text.Encoding]::ASCII)
}
Remove-Item -LiteralPath .cache/Alta.pending
Write-Output "Ready    $PSScriptRoot\Alta\Strada.exe"
