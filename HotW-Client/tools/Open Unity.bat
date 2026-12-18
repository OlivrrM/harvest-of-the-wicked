@echo off
rem Point Unity's web traffic at an address where nothing is listening, so its online services stay offline.
set HTTP_PROXY=http://127.0.0.1:9
set HTTPS_PROXY=http://127.0.0.1:9
start "" "C:\Program Files\Unity\Editor\Unity.exe" -projectPath "%~dp0.."