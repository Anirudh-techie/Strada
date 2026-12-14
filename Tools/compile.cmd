@echo off
setlocal
cd /d "%~dp0.."
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
if not exist .cache\haptic-sdk\ready .cache\py\Scripts\python.exe Tools\haptic_sdk.py || exit /b 1
cl /nologo /std:c++20 /O2 /MT /EHsc /W3 /I.cache\haptic-sdk /c Native\mouse.cpp /Fo.cache\mouse.obj || exit /b 1
cl /nologo /std:c++20 /O2 /MT /EHsc /W4 /c Native\magspeed.cpp /Fo.cache\magspeed.obj || exit /b 1
cl /nologo /std:c++20 /O2 /MT /EHsc /W4 Native\magspeed_test.cpp /Fo.cache\magspeed_test.obj /Fe.cache\magspeed_test.exe || exit /b 1
.cache\magspeed_test.exe > Reports\MagSpeed-tests.txt || exit /b 1
type Reports\MagSpeed-tests.txt
cl /nologo /std:c++17 /O2 /fp:precise /MT /EHsc /W4 /LD Native\vehicle.cpp .cache\mouse.obj .cache\magspeed.obj /Fo.cache\vehicle.obj /FeGame\StradaPhysics.dll /link /IMPLIB:.cache\vehicle.lib || exit /b 1
cl /nologo /std:c++17 /O2 /fp:precise /MT /EHsc /W4 Native\test.cpp /Fo.cache\test.obj /Fe.cache\test.exe || exit /b 1
.cache\test.exe > Reports\physics.txt
if errorlevel 1 exit /b 1
type Reports\physics.txt
