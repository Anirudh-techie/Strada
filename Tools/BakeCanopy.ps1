param([string]$Blender="D:/blender/blender.exe")
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path '.cache/opticTrees' -Force|Out-Null
function Invoke-Canopy([string]$Model,[string]$Key,[string]$Name,[string]$Size){
    $start=Get-Date
    $base=".cache/optics/"+$Model+"_"+$Key
    while(!(Test-Path ($base+"_alpha_"+$Size+".png")) -or !(Test-Path ($base+"_diff_"+$Size+".jpg"))){
        if(((Get-Date)-$start).TotalSeconds -gt 480){throw "Need $Model twig textures"}
        Start-Sleep -Seconds 3
    }
    & $Blender -b -t 14 --python-exit-code 1 -P Tools/bake_canopy.py -- $Model ($Key+"_alpha") $Name
    if($LASTEXITCODE){throw "Cycles render failed for $Name"}
}
Invoke-Canopy fir_tree_01 twig Fir 4k
Invoke-Canopy fir_sapling_medium twigs Spruce 2k
Invoke-Canopy pine_sapling_medium twig Pinus 2k
Invoke-Canopy pine_tree_01 twig Scots 2k
