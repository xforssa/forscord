@echo off
rem SPDX-License-Identifier: GPL-3.0-only
rem forscord Kurulum Sihirbazi - Copyright (c) 2026 forscord contributors
rem forscord Kurulum Sihirbazi derleme betigi (PowerShell betigini calistirir)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-installer.ps1" %*
exit /b %ERRORLEVEL%
