@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo [아갤 뭐해] 시험 빌드를 시작해요...
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "build\build.ps1"
if errorlevel 1 (
  echo.
  echo 빌드에 실패했어요. 위에 나온 오류 줄을 복사해서 ChatGPT에 보여 주세요.
  pause
  exit /b 1
)
echo.
echo 다 됐어요! 빌드결과 폴더의 "아갤 뭐해.exe"로 시험해 보세요.
echo (시험만 할 때는 이걸로 충분해요. 사람들에게 배포하려면 배포하기.cmd)
start "" "%~dp0빌드결과"
pause
