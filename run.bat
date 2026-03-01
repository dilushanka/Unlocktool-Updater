@echo off
title UnlockTool Updater
echo Starting the update process...
PowerShell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Update-UnlockTool.ps1"