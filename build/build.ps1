# 아갤 뭐해 · 백마니안 수정판 빌드
# Windows 기본 C# 컴파일러(.NET Framework 4.x)로 빌드하고, 실행에 필요한 폴더와 함께 출력 폴더에 저장한다.
# 원본(zip, exe)은 건드리지 않는다.
$ErrorActionPreference = "Stop"
$src     = Split-Path $PSScriptRoot -Parent
$code    = "$src\개발자료\코드"
$res     = "$PSScriptRoot\res"
$outDir  = if ($env:AGYAEL_OUT) { $env:AGYAEL_OUT } else { "D:\종합 백업\그림들\2026\A" }
$exeName = "아갤 뭐해 백마니안 수정판.exe"
$out     = Join-Path $outDir $exeName

New-Item -ItemType Directory -Force $outDir | Out-Null
$resArgs = Get-ChildItem $res | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$srcs = Get-ChildItem "$code\*.cs" | ForEach-Object FullName
& C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 /optimize+ `
  "/out:$out" "/win32icon:$src\아이콘\Agyael.ico" `
  /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll `
  @resArgs @srcs
if ($LASTEXITCODE -ne 0) { "빌드 실패"; exit 1 }

# 실행에 필요한 폴더 복사 (exe 옆에 있어야 함)
foreach ($d in "글꼴","배경","캐릭터","아이콘","사용법","진단") {
  Copy-Item "$src\$d" $outDir -Recurse -Force
}
# 진단 스크립트와 안내문이 새 exe 이름을 가리키도록
foreach ($f in "$outDir\진단\Check.cmd","$outDir\진단\SafeStart.cmd","$outDir\사용법\시작하기.txt") {
  $b = [IO.File]::ReadAllBytes($f)
  $bom = $b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF
  $t = [IO.File]::ReadAllText($f).Replace("아갤 뭐해.exe", $exeName)
  [IO.File]::WriteAllText($f, $t, [Text.UTF8Encoding]::new($bom))
}
"빌드 완료: $out"
