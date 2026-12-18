# GitHub에서 서명·배포한다. 열쇠는 Secrets(SIGN_KEY)에서 받아 잠깐만 파일로 두고 바로 지운다.
$ErrorActionPreference = "Stop"
$key = $env:SIGN_KEY; $env:SIGN_KEY = $null
if (-not $key) {
  $msg = "서명 열쇠(SIGN_KEY)가 저장소 Secrets에 없어요. 저장소 주인이 넣어야 해요."
  "## ❌ 배포 안 함`n$msg" >> $env:GITHUB_STEP_SUMMARY; "::error::$msg"; exit 1
}
$dir = Join-Path $env:USERPROFILE ".agyael-baekmanian"
$file = Join-Path $dir "sign-private.xml"
New-Item -ItemType Directory -Force $dir | Out-Null
$dry = $env:DRY_RUN -eq "true"
try {
  [IO.File]::WriteAllText($file, $key.Trim())
  & "$PSScriptRoot\release.ps1" -Upload:(-not $dry) -Notes "$env:NOTES"
} finally { Remove-Item $file -Force -ErrorAction SilentlyContinue }
if ($dry) { "## ✅ 연습 성공`n빌드와 서명 확인까지 됐어요. 사람들에게는 보내지 않았어요." >> $env:GITHUB_STEP_SUMMARY }
else { "## ✅ 배포 완료`n사람들 앱에 업데이트 알림이 떠요. (앱은 켤 때와 12시간마다 확인해요)" >> $env:GITHUB_STEP_SUMMARY }
