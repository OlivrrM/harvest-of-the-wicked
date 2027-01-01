@echo off
setlocal
title Harvest of the Wicked - Build designs
cd /d "%~dp0"
echo Checking the current designer catalogue...
dotnet run --project HotW-Server\tools\HotW.Designer -c Release --no-launch-profile -- --check
if errorlevel 1 goto fail
echo Building server...
dotnet build HotW-Server\src\HotW.Server\HotW.Server.csproj -nologo -v q
if errorlevel 1 goto fail
echo Building Windows client...
set "HTTP_PROXY=http://127.0.0.1:9"
set "HTTPS_PROXY=http://127.0.0.1:9"
if not exist "HotW-Client\Builds" mkdir "HotW-Client\Builds"
"%ProgramFiles%\Unity\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "%CD%\HotW-Client" -executeMethod HotW.EditorTools.BuildTools.BuildWindows -logFile "%CD%\HotW-Client\Builds\Designer-Windows.log"
if errorlevel 1 goto fail
findstr /c:"HotW: build finished:" "HotW-Client\Builds\Designer-Windows.log" >nul
if errorlevel 1 goto fail
echo Ready. Use Start Server and Start Client.
pause
exit /b 0
:fail
echo Build failed. Close the server, client and Unity editor before retrying.
echo For Unity errors see HotW-Client\Builds\Designer-Windows.log.
pause
exit /b 1
