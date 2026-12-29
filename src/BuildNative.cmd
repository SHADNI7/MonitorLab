@echo off
setlocal
call "%~3" >nul
if errorlevel 1 exit /b 1
cl.exe /nologo /std:c++17 /EHsc /O2 /MT /utf-8 /DUNICODE /D_UNICODE "%~1" /Fo"%~2.obj" /Fe"%~2.exe" /link /SUBSYSTEM:WINDOWS d3d11.lib dxgi.lib shell32.lib user32.lib
exit /b %errorlevel%