@echo off
title KaynVI Port [AMD-RDNA3 Build] - Xbox Series S
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0bin\launch.ps1" -SeriesS %*
pause
