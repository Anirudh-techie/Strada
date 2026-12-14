param([string]$Blender="D:/blender/blender.exe",[switch]$PineOnly)
$ErrorActionPreference='Stop'
function Invoke-Bake([string]$model,[string]$map,[string]$stem){
    & $Blender -b -t 10 --python-exit-code 1 -P Tools/bake_summit.py -- $model $map $stem
    if($LASTEXITCODE){throw "Cycles failed for $stem"}
}
if(!$PineOnly){
    Invoke-Bake fir_sapling_medium twigs_alpha Spruce
    Invoke-Bake pine_sapling_medium twig_alpha Pinus
}
Invoke-Bake pine_tree_01 twig_alpha Scots
