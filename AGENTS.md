# AI 작업 규칙 (ChatGPT / Codex / Claude 등)

이 저장소에서 AI와 함께 작업할 때 지킬 것. 먼저 `HANDOFF.md`를 읽을 것.

## 프로젝트
- Windows 데스크톱 펫 「아갤 뭐해 백마니안 수정판」. C# 5, .NET Framework 4.x, WinForms. 외부 패키지 없음.
- 빌드: `build\build.ps1` (Windows 기본 `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe`).
- 소스: `개발자료/코드/*.cs`, 모두 `partial class Oshi` 위주.

## 꼭 지킬 것
1. **C# 5 문법만.** `csc.exe` 4.x는 C# 6 이상을 모름: 문자열 보간(`$"..."`), `?.`, `nameof`, `=>` 본문 멤버, 튜플, `out var`, 로컬 함수 사용 금지.
2. **가볍게.** 메모리·CPU를 적게 쓰는 것이 최우선. 상시 도는 타이머를 새로 만들지 말고, 필요할 때만 켰다가 끄기. GDI 객체(Font, Bitmap, Brush, Pen)는 `using`이나 `Dispose`로 해제.
3. **포커스를 뺏지 않기.** 말풍선·오버레이 창은 `PetWindow`(Passive=true) 또는 `WS_EX_NOACTIVATE(0x08000000)`, 알트탭에서 숨기려면 `WS_EX_TOOLWINDOW(0x80)`, 클릭 통과는 `WS_EX_TRANSPARENT(0x20)`. `TopMost` 속성 대신 CreateParams로 `WS_EX_TOPMOST(0x8)`.
4. **그룹 호환성.** 멤버 행의 탭 칸 수를 바꾸지 말 것. 새 정보는 확장 칸 끝에 `.`로 덧붙이고, 받는 쪽은 없을 때도 동작해야 함(이전 버전·0.8.0과 섞여 쓰임).
5. **설정 파일(settings.txt)** 항목은 맨 뒤에만 추가하고 `InitSettings()`의 허용 길이에 새 길이를 추가.
6. **자동 업데이트 관련 이름을 바꾸지 말 것**: `updater.cs`의 `UpdateRepo`, `UpdateAsset`, 릴리스 파일 이름(`Agyael-Baekmanian.exe`, `.exe.sig`, `Agyael-Baekmanian-<버전>.zip`), 서명 대상 문자열 형식.
7. **비밀 정보 금지.** 서명 비밀 열쇠(`sign-private.xml`), `client_secret.json`, 토큰을 코드·커밋·대화에 붙여 넣지 말 것.
8. 사용자에게 보이는 문구는 한국어, 짧고 친근하게.
9. 새 기능은 가능하면 새 `.cs` 파일로(빌드가 `*.cs`를 모두 포함함).
10. 버전 올릴 때: `launcher.cs`의 `Version`, `Oshi.cs`의 `AssemblyVersion`, `CHANGELOG.md`.

11. 투명색 `MaskColor`는 빨강=파랑 값을 유지(그래야 투명 부분 클릭이 통과함).

## 작업 끝에 확인
- `build\build.ps1`이 경고 없이 빌드되는지.
- 그룹 기능을 건드렸다면 `--profile=A`, `--profile=B`로 두 개 띄워 서로 보이는지.
- 쉬는 동안 CPU가 크게 늘지 않았는지.
