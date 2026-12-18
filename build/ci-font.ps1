# GitHub에서 빌드할 때: 저장소에 없는 글꼴을 최신 배포 zip에서 꺼내 글꼴 폴더에 넣는다.
$ErrorActionPreference = "Stop"
$src  = Split-Path $PSScriptRoot -Parent
$font = "$src\글꼴\ChosunGu.TTF"
$want = "d6fab61a754bc7bfd0e5e4259b3ab4156f0386a0ada0679329a31d130f38da81"
if (-not (Test-Path $font)) {
  $tmp = Join-Path ([IO.Path]::GetTempPath()) "agyael-font"
  New-Item -ItemType Directory -Force $tmp | Out-Null
  gh release download --repo Million-0129/agyael-baekmanian --pattern "Agyael-Baekmanian-*.zip" --dir $tmp --clobber
  if ($LASTEXITCODE -ne 0) { throw "최신 배포 zip을 받지 못했어요." }
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $zip = [IO.Compression.ZipFile]::OpenRead((Get-ChildItem "$tmp\*.zip" | Select-Object -First 1).FullName)
  try {
    $e = $zip.Entries | Where-Object Name -eq "ChosunGu.TTF" | Select-Object -First 1
    if (-not $e) { throw "배포 zip 안에 글꼴이 없어요." }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($e, $font, $true)
  } finally { $zip.Dispose() }
}
if ((Get-FileHash $font -Algorithm SHA256).Hash -ne $want) { throw "글꼴 파일이 예상과 달라요." }
"글꼴 준비 완료"
