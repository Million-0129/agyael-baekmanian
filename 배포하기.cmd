@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "GH=gh"
where gh >nul 2>nul || set "GH=C:\Program Files\GitHub CLI\gh.exe"
if not exist "%USERPROFILE%\.agyael-baekmanian\sign-private.xml" (
  echo 서명 열쇠가 없어요: %USERPROFILE%\.agyael-baekmanian\sign-private.xml
  echo HANDOFF.md 2번을 보고 열쇠를 그 자리에 넣어 주세요.
  pause
  exit /b 1
)
"%GH%" auth status >nul 2>nul || (
  echo GitHub 로그인이 필요해요. 브라우저가 열리면 로그인해 주세요.
  "%GH%" auth login --web --git-protocol https || (pause & exit /b 1)
)
for /f "tokens=2 delims==" %%v in ('findstr /c:"const string Version=" "개발자료\코드\launcher.cs"') do set "VER=%%v"
set "VER=%VER:"=%"
set "VER=%VER:;=%"
echo.
echo  배포할 버전: %VER%
echo  (버전을 올리지 않았다면 지금 창을 닫고 launcher.cs의 Version부터 올려 주세요)
echo.
set /p OK=이 버전을 모두에게 배포할까요? [y/n] 
if /i not "%OK%"=="y" exit /b 0
powershell -NoProfile -ExecutionPolicy Bypass -File "build\release.ps1" -Upload
if errorlevel 1 (
  echo.
  echo 배포에 실패했어요. 위에 나온 오류 줄을 ChatGPT에 보여 주세요.
  pause
  exit /b 1
)
where git >nul 2>nul && if exist ".git" (
  echo.
  echo 바뀐 소스도 GitHub 저장소에 올려요...
  git add -A
  git commit -m "%VER% 배포"
  git push
)
echo.
echo 배포 완료! 몇 분 뒤 이전 버전 앱에 업데이트 알림이 떠요.
pause
