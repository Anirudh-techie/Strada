@echo off
setlocal
cd /d "%~dp0.."
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
cl /nologo /std:c++17 /O2 /MT /EHsc /W4 /LD Tools\crown_views.cpp /Fo.cache\CrownViews.obj /Fe.cache\CrownViews.dll /link /IMPLIB:.cache\CrownViews.lib || exit /b 1
.cache\py\Scripts\python.exe Tools\crown_views.py
