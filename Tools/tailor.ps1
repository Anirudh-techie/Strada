param([string]$Blender='D:/blender/blender.exe')
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
& $Blender -b --python-exit-code 1 -P Tools/tailor.py
if ($LASTEXITCODE) { throw 'Cockpit modelling failed' }
& $Blender -b --python-exit-code 1 -P Tools/greenhouse.py
if ($LASTEXITCODE) { throw 'Exterior cabins failed' }
foreach ($code in 'c7','nsx','c110') {
  & .cache/py/Scripts/python.exe Tools/interior_bake.py "Greenhouse$code"
  if ($LASTEXITCODE) { throw "Exterior occlusion bake failed for $code" }
}
foreach ($code in 'r35','c7','nsx','c110') {
  & .cache/py/Scripts/python.exe Tools/interior_bake.py "Cabin$code"
  if ($LASTEXITCODE) { throw "Occlusion bake failed for $code" }
  & .cache/py/Scripts/python.exe Tools/dash_return.py $code
  if ($LASTEXITCODE) { throw "Glass projection failed for $code" }
}
