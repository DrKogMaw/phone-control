@echo off
setlocal EnableExtensions EnableDelayedExpansion
title Phone Control
set "toolDir=%~dp0tools\scrcpy-win64-v5.0.1"
set "ADB=%toolDir%\adb.exe"
if not exist "!ADB!" goto missing
if not exist "!toolDir!\scrcpy.exe" goto missing
echo Phone Control
echo On Android, turn on Developer options ^> Wireless debugging.

:menu
echo.
echo [P] Pair   [C] Control   [L] Low-delay control   [Q] Quit
set "selection="
set "streamOptions="
set /p "selection=Choose P, C, L, or Q: "
if not defined selection exit /b 0
if /i "!selection!"=="Q" exit /b 0
if /i "!selection!"=="P" goto pair
if /i "!selection!"=="C" goto control
if /i "!selection!"=="L" (
    set "streamOptions=--max-size=960 --video-bit-rate=1500K --max-fps=60 --video-codec-options=latency=1"
    goto control
)
goto menu

:pair
echo On the phone, tap Pair device with pairing code. Leave the dialog open.
call :address "Pairing IPv4 address and port"
if errorlevel 1 goto menu
"!ADB!" pair !phoneEndpoint!
goto menu

:control
echo Use the IP address and port from the main Wireless debugging screen.
call :address "Connection IPv4 address and port"
if errorlevel 1 goto menu
"!ADB!" connect !phoneEndpoint!
if errorlevel 1 goto failed
"!ADB!" -s !phoneEndpoint! get-state | "%SystemRoot%\System32\findstr.exe" /x "device" >nul
if errorlevel 1 goto failed
echo Click to tap and drag to swipe. Close the phone window to end this session.
"!toolDir!\scrcpy.exe" --serial=!phoneEndpoint! "--window-title=Phone Control - !phoneEndpoint!" !streamOptions!
"!ADB!" disconnect !phoneEndpoint!
goto menu

:address
set "phoneEndpoint="
set /p "phoneEndpoint=%~1: "
if not defined phoneEndpoint goto invalid
rem Validate as data before passing the address to a program.
set phoneEndpoint | "%SystemRoot%\System32\findstr.exe" /r /x "phoneEndpoint=[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*:[0-9][0-9]*" >nul
if errorlevel 1 goto invalid
for /f "tokens=1-5 delims=.:" %%a in ("!phoneEndpoint!") do (
    for %%n in (%%a %%b %%c %%d) do (
        set "part=%%n"
        if not "!part:~3!"=="" goto invalid
        set "padded=000!part!"
        if 1!padded:~-3! GTR 1255 goto invalid
    )
    set "port=%%e"
)
if not "!port:~5!"=="" goto invalid
set "padded=00000!port!"
if 1!padded:~-5! LEQ 100000 goto invalid
if 1!padded:~-5! GTR 165535 goto invalid
exit /b 0

:invalid
echo Enter a valid IPv4 address and port, for example 192.168.1.24:37123.
exit /b 1

:failed
echo Check pairing, the current connection port, and the local network.
goto menu

:missing
echo Keep the tools folder beside Start Phone Control.cmd.
pause
exit /b 1
