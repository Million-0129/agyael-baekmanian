# GitHub에서 빌드하고, 오류가 나면 ChatGPT에 붙여 넣기 좋게 요약 화면에 보여 준다.
$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$log = & "$PSScriptRoot\build.ps1" 2>&1 | Out-String
$ok = $LASTEXITCODE -eq 0
$log
if ($ok) { "## ✅ 빌드 성공" >> $env:GITHUB_STEP_SUMMARY }
else {
  "## ❌ 빌드 실패`n아래 내용을 복사해서 ChatGPT에 보여 주세요.`n``````text`n$log`n``````" >> $env:GITHUB_STEP_SUMMARY
  exit 1
}
