@echo off
chcp 65001 >nul
cd /d "%~dp0"
ver > check.txt
reg query "HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" /v Release >> check.txt 2>&1
start "" /wait "..\아갤 뭐해.exe" >> check.txt 2>&1
echo Exit=%errorlevel% >>check.txt
type check.txt
pause
