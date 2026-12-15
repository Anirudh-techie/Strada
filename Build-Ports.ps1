# Run from Windows after the initial .\Build.ps1 has imported the project.
param([switch]$Web,[switch]$Mac)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$python='.cache/py/Scripts/python.exe'
$engine='.cache/Godot_v4.6.3-stable_mono_win64/Godot_v4.6.3-stable_mono_win64_console.exe'
if(!(Test-Path $engine) -or !(Test-Path $python)){throw 'Run Build.ps1 first'}
if(!$Web -and !$Mac){$Web=$true;$Mac=$true}
function Invoke-PortBuild {
    param([string]$Program,[string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE){throw "$Program $Arguments failed"}
}
Invoke-PortBuild $python @('-m','pip','install','ziglang==0.13.0')
if($Web){
    Invoke-PortBuild $python @('Tools/cross.py','--web')
    Invoke-PortBuild $python @('-m','pip','install','numpy')
    Invoke-PortBuild $python @('Tools/bake_shells.py')
    Invoke-PortBuild $python @('Tools/web_models.py')
    Invoke-PortBuild 'npm.cmd' @('ci','--prefix','Web')
    Invoke-PortBuild 'node' @('Web/build.mjs')
    Invoke-PortBuild 'node' @('Web/tests.mjs')
    Invoke-PortBuild $python @('Tools/web_package.py')
}
if($Mac){
    if(!(Test-Path .cache/templates/macos.zip)){ Invoke-PortBuild $python @('Tools/setup.py') }
    # Godot also checks the platform template in the standard per-user directory.
    $dest=Join-Path $env:APPDATA 'Godot/export_templates/4.6.3.stable.mono'
    New-Item -ItemType Directory -Force $dest | Out-Null
    foreach($name in 'macos.zip','version.txt'){
        if(!(Test-Path (Join-Path $dest $name))){Copy-Item -LiteralPath ".cache/templates/$name" -Destination $dest}
    }
    Invoke-PortBuild $python @('Tools/cross.py','--mac')
    $archive='apple-codesign-0.29.0-x86_64-pc-windows-msvc.zip'
    if(!(Test-Path ".cache/$archive")){
        Invoke-PortBuild 'gh' @('release','download','apple-codesign/0.29.0','-R','indygreg/apple-platform-rs','-p',$archive,'-D','.cache')
    }
    if((Get-FileHash ".cache/$archive").Hash -ne '54BB500E2DA7A8DE02FCAE0F331D1CAC6E6D7173B4281042FF9C528BA3159AAA'){throw 'Unexpected signing tool checksum'}
    Expand-Archive -LiteralPath ".cache/$archive" -DestinationPath .cache/codesign -Force
    Invoke-PortBuild $engine @('--headless','--path','Game','--export-release','macOS','../.cache/Mac/Strada.zip')
    Invoke-PortBuild $python @('Tools/mac_package.py')
}
