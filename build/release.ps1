# 아갤 뭐해 · 백마니안 수정판 릴리스
# 1) 빌드  2) 서명  3) 배포 zip  4) GitHub 릴리스 업로드 (-Upload를 붙였을 때만)
#
# 버전은 개발자료\코드\launcher.cs 의 Version 값을 읽는다. 올리기 전에 그 값을 먼저 올려 두자.
# 서명용 비밀 열쇠: %USERPROFILE%\.agyael-baekmanian\sign-private.xml
#   - 절대 저장소에 넣지 말 것. 잃어버리면 기존 사용자의 자동 업데이트가 멈춘다(한 번은 직접 받아야 함).
#   - 안전한 곳(USB, 비밀번호 관리자 등)에 백업해 두자.
#
# 사용:  .\build\release.ps1            빌드·서명·zip까지 (확인용)
#        .\build\release.ps1 -Upload    위 작업 후 GitHub 릴리스로 올림 (gh 로그인 필요)
#  A 폴더에는 배포 zip만 새로 놓인다. A의 exe는 앱의 자동 업데이트로(또는 zip을 풀어) 새 버전이 된다.
param([switch]$Upload, [string]$Notes = "")
$ErrorActionPreference = "Stop"
$src     = Split-Path $PSScriptRoot -Parent
$repo    = "Million-0129/agyael-baekmanian"
$asset   = "Agyael-Baekmanian.exe"
$keyFile = Join-Path $env:USERPROFILE ".agyael-baekmanian\sign-private.xml"
# 배포 폴더(A): 완성된 zip만 여기로 복사한다. exe는 앱을 켜 둔 채로도 릴리스할 수 있게 임시 폴더에서 빌드한다.
$dropDir = if ($env:AGYAEL_OUT) { $env:AGYAEL_OUT } else { "D:\종합 백업\그림들\2026\A" }
$exeName = "아갤 뭐해 백마니안 수정판.exe"

$m = Select-String -Path "$src\개발자료\코드\launcher.cs" -Pattern 'const string Version="([0-9.]+)"'
if (-not $m) { throw "launcher.cs에서 Version을 찾지 못했어요." }
$version = $m.Matches[0].Groups[1].Value
if (-not (Test-Path $keyFile)) { throw "서명 열쇠가 없어요: $keyFile" }

# 1) 빌드 (임시 폴더)
$outDir = Join-Path ([IO.Path]::GetTempPath()) "agyael-build-$version"
Remove-Item $outDir -Recurse -Force -ErrorAction SilentlyContinue
$keep = $env:AGYAEL_OUT; $env:AGYAEL_OUT = $outDir
try { & "$PSScriptRoot\build.ps1" } finally { $env:AGYAEL_OUT = $keep }
if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw "빌드 실패" }
$exe = Join-Path $outDir $exeName

# 2) 서명: "agyael-baekmanian\n<버전>\n<sha256>" 를 RSA-SHA256(PKCS#1)로
$stage = Join-Path ([IO.Path]::GetTempPath()) "agyael-release-$version"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item $exe (Join-Path $stage $asset)
$bytes = [IO.File]::ReadAllBytes($exe)
$sha = [Security.Cryptography.SHA256]::Create()
$hash = ([BitConverter]::ToString($sha.ComputeHash($bytes)) -replace '-', '').ToLowerInvariant(); $sha.Dispose()
$msg = [Text.Encoding]::UTF8.GetBytes("agyael-baekmanian`n$version`n$hash")
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider
$rsa.FromXmlString([IO.File]::ReadAllText($keyFile))
$sig = $rsa.SignData($msg, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
$rsa.Dispose()
[IO.File]::WriteAllText((Join-Path $stage "$asset.sig"), "$version`n" + [Convert]::ToBase64String($sig))

# 3) 배포 zip (처음 받는 사람용: exe + 글꼴·배경·캐릭터·사용법·진단·아이콘)
$pkgName = "아갤 뭐해 백마니안 수정판 $version"
$pkg = Join-Path $stage $pkgName
New-Item -ItemType Directory -Force $pkg | Out-Null
# 출력 폴더 안의 소스(저장소) 폴더나 예전 zip이 섞이지 않게, 실행에 필요한 것만 골라 담는다
Copy-Item $exe $pkg
foreach ($d in "글꼴","배경","캐릭터","아이콘","사용법","진단") { Copy-Item (Join-Path $outDir $d) $pkg -Recurse }
Remove-Item "$pkg\진단\error.txt", "$pkg\진단\check.txt" -ErrorAction SilentlyContinue
$zip = Join-Path $stage "Agyael-Baekmanian-$version.zip"
Compress-Archive -Path $pkg -DestinationPath $zip
Copy-Item $zip (Join-Path $dropDir "$pkgName.zip") -Force

"버전 $version"
"exe SHA-256 $hash"
"준비 완료: $stage"

# 4) 업로드
if ($Upload) {
  $gh = (Get-Command gh -ErrorAction SilentlyContinue).Source
  if (-not $gh) { $gh = "C:\Program Files\GitHub CLI\gh.exe" }
  if (-not $Notes) { $Notes = "아갤 뭐해 백마니안 수정판 $version`n`n처음 받는 분: Agyael-Baekmanian-$version.zip 을 받아 압축을 풀고 실행하세요.`n이미 1.02 이상을 쓰는 분: 앱이 자동으로 알려 줘요." }
  & $gh release create "v$version" --repo $repo --title "백마니안 수정판 $version" --notes $Notes `
      (Join-Path $stage $asset) (Join-Path $stage "$asset.sig") $zip
  if ($LASTEXITCODE -ne 0) { throw "릴리스 업로드 실패" }
  "업로드 완료: https://github.com/$repo/releases/tag/v$version"
}
