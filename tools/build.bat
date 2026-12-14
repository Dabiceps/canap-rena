@echo off
rem Windows build of IlotTest. Usage: tools\build.bat [outputFolder]  (default Builds/J1_P4 under game/)
node "%~dp0build.mjs" %*
exit /b %errorlevel%
