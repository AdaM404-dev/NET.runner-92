@echo off
rem NET.runner-92 Phase 11: Direct3D 11 against Direct3D 12 (#97 step 1).
rem Put this file next to NETRunner92_Hospital.exe of the comparison build
rem (Builds\Phase_11_Direct3D12, which carries both APIs) and double-click it.
rem Every measurement runs twice: once as the game starts normally (Direct3D 11,
rem plain software scaling on Low and Medium) and once with -force-d3d12
rem (Direct3D 12, where HDRP upscales with STP). The first line of each CSV
rem names the API the run actually used.
rem Takes about 12 minutes. Do not touch the mouse or keyboard while it runs,
rem and keep other programs (Task Manager too) closed: they share the GPU.
rem Runs 1-2 measure the five views on Low with pictures of each view, runs 3-4
rem Low at its 30 FPS limit (GpuBusyPct shows the load), runs 5-6 Medium,
rem runs 7-8 turn the camera into each view and save the frame that arrives
rem while turning, to check STP for smearing.
rem Each run starts from the menu, loads the hospital itself and skips the
rem studio intro; a fresh profile folder per run keeps saved settings out.

cd /d "%~dp0"
rem Inside the subroutines %~dp0 no longer names this folder, so keep it here.
set "here=%~dp0"
if not exist "NETRunner92_Hospital.exe" (
  echo NETRunner92_Hospital.exe was not found. Put this file next to the game and try again.
  pause
  exit /b 1
)
if exist "api-comparison" rd /s /q "api-comparison"
mkdir "api-comparison"

call :run 1 "Five views on Low, Direct3D 11" Low "views-low-d3d11" "-net92-screenshots"
call :run 2 "Five views on Low, Direct3D 12" Low "views-low-d3d12" "-net92-screenshots -force-d3d12"
call :run 3 "Low at 30 FPS, Direct3D 11" Low "views-low-30fps-d3d11" "-net92-frame-limit 30"
call :run 4 "Low at 30 FPS, Direct3D 12" Low "views-low-30fps-d3d12" "-net92-frame-limit 30 -force-d3d12"
call :run 5 "Five views on Medium, Direct3D 11" Medium "views-medium-d3d11" ""
call :run 6 "Five views on Medium, Direct3D 12" Medium "views-medium-d3d12" "-force-d3d12"
call :turn 7 "Turning on Low, Direct3D 11" "turn-low-d3d11" ""
call :turn 8 "Turning on Low, Direct3D 12" "turn-low-d3d12" "-force-d3d12"

rem Only the hardware names, nothing that identifies the computer or its user.
powershell -NoProfile -Command "$c=(Get-CimInstance Win32_Processor).Name; $g=Get-CimInstance Win32_VideoController | ForEach-Object { $_.Name + ' (driver ' + $_.DriverVersion + ')' }; $m=[math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory/1GB); 'CPU: ' + $c; 'GPU: ' + ($g -join '; '); 'RAM: ' + $m + ' GB'" > "%~dp0api-comparison\system.txt"

echo.
echo Done. Please zip the "api-comparison" folder and attach it to issue #97
echo on GitHub, or send it to Samuel.
explorer "%~dp0api-comparison"
pause
exit /b 0

rem One view benchmark: number, what it measures, quality level, result name, extra options.
rem The profile folder holds only the settings that run used, so it is removed afterwards.
:run
echo [%~1/8] %~2 (about a minute and a half)...
start "" /wait "%here%NETRunner92_Hospital.exe" -net92-benchmark -net92-quality %~3 %~5 -net92-profile "%here%api-comparison\profile-%~4" -net92-output "%here%api-comparison\%~4.csv"
rd /s /q "%here%api-comparison\profile-%~4" 2>nul
exit /b 0

rem One smearing check on Low: number, what it measures, result folder, extra options.
:turn
echo [%~1/8] %~2 (about a minute)...
start "" /wait "%here%NETRunner92_Hospital.exe" -net92-turn-check -net92-quality Low %~4 -net92-profile "%here%api-comparison\profile-%~3" -net92-output "%here%api-comparison\%~3"
rd /s /q "%here%api-comparison\profile-%~3" 2>nul
exit /b 0
