@echo off
"%~dp0DScursor.exe" --restore
if errorlevel 1 start "" main.cpl
