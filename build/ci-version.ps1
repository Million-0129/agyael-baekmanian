# 배포 전에 버전 숫자를 올렸는지 확인한다. 안 올리면 앱이 새 버전으로 알아보지 못한다.
$ErrorActionPreference = "Stop"
$src = Split-Path $PSScriptRoot -Parent
$m = Select-String -Path "$src\개발자료\코드\launcher.cs" -Pattern 'const string Version="([0-9.]+)"'
if (-not $m) { throw "launcher.cs에서 Version을 찾지 못했어요." }
$now = $m.Matches[0].Groups[1].Value
$last = gh api repos/Million-0129/agyael-baekmanian/releases/latest --jq .tag_name
if ($LASTEXITCODE -ne 0) { throw "최신 릴리스를 확인하지 못했어요." }
$last = $last.TrimStart("v")
"소스 버전 $now / 배포된 버전 $last"
if ([version]$now -le [version]$last) {
  $msg = "소스 버전이 $now 인데 이미 $last 까지 배포됐어요. ChatGPT에게 버전을 올려 달라고 한 뒤 다시 올려 주세요."
  if ($env:DRY_RUN -eq "true") { "::warning::$msg (연습이라 계속해요)" }
  else { "## ❌ 배포 안 함`n$msg" >> $env:GITHUB_STEP_SUMMARY; "::error::$msg"; exit 1 }
}
