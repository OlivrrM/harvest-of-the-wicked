@echo off
rem Builds the server from the latest code, then runs it from its build folder,
rem where it keeps server.json, accounts and saved worlds. "Start Server" at the root points here.
title HotW Server
cd /d "%~dp0src"
echo Building the server...
dotnet build HotW.Server\HotW.Server.csproj -nologo -v q
if errorlevel 1 (
    echo.
    echo The build failed. If a server is already running, close it first.
    pause
    exit /b 1
)
cd /d "%~dp0src\HotW.Server\bin\Debug\net8.0"
"%~dp0src\HotW.Server\bin\Debug\net8.0\HotW.Server.exe" %*
pause
