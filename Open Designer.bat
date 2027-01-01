@echo off
setlocal
title Harvest of the Wicked - Content designer
cd /d "%~dp0HotW-Server\tools\HotW.Designer"
echo Opening the local designer...
dotnet run --no-launch-profile
if errorlevel 1 pause
