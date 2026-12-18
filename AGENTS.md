# AI 작업 규칙 (ChatGPT / Codex / Claude 등)

이 저장소에서 AI와 함께 작업할 때 지킬 것. 먼저 `HANDOFF.md`를 읽을 것.

## 프로젝트
- Windows 데스크톱 펫 「아갤 뭐해」. C# 5, .NET Framework 4.x, WinForms. 외부 패키지 없음.
- 관리자(원작자)는 ChatGPT로 코드를 받아 GitHub 사이트에 올리고, Actions의 「1. 시험 빌드」와 「2. 배포하기」 버튼으로 빌드·배포한다(`처음부터_설명서.md`). 너(AI)는 빌드·실행·배포를 할 수 없다고 가정하고, **소스 파일만** 만들어 준다.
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
10. 버전 올릴 때: `launcher.cs`의 `Version`, `Oshi.cs`의 `AssemblyVersion`, `CHANGELOG.md`, `사용법/시작하기.txt` 첫 줄.
12. 내부 이름 `OshiPocket_Baekmanian`, `Agyael_Baekmanian`, `agyael-baekmanian`, `Agyael-Baekmanian`은 바꾸지 말 것(데이터·자동 실행·자동 업데이트가 이 이름에 묶여 있음). 화면에 보이는 앱 이름은 「아갤 뭐해」.

11. 투명색 `MaskColor`는 빨강=파랑 값을 유지(그래야 투명 부분 클릭이 통과함).

## 답변 형식 (ChatGPT 웹에서 작업할 때)
- 바꾼 파일은 **파일 전체**를 빠짐없이 준다. `// ...생략`, `// 기존 코드 그대로` 같은 빈칸을 남기지 않는다(덮어쓰면 기능이 사라짐). 파일이 길면 여러 답변에 나눠서라도 전부 준다.
- 바뀐 파일만 **저장소와 같은 폴더 구조의 zip**으로 묶어 준다(zip을 열면 바로 `개발자료/코드/xxx.cs`가 보이게, 바깥에 다른 폴더를 씌우지 않기). 관리자가 폴더째 사이트에 끌어다 놓는다.
- 코드를 바꿨으면 10번대로 버전도 하나 올린다. 안 올리면 배포가 멈춘다.
- `.github/`와 `build/`는 바꾸지 않는다(서명·배포 장치). 꼭 필요하면 이유를 먼저 설명하고 허락을 받는다.
- 처음에 무엇을 어떻게 바꿀지 짧게 설명하고, 끝에 "직접 확인할 것"을 적는다.
- **기존 코드 스타일을 유지**: 이 프로젝트는 한 줄에 여러 문장을 촘촘히 쓰는 형식이다. 고치지 않는 부분의 줄바꿈·이름을 정리하거나 다시 포맷하지 않는다(무엇이 바뀌었는지 알아보기 어려워짐).
- 요청받지 않은 기능·파일은 건드리지 않는다.
- exe·zip을 직접 만들어 주지 않는다. 서명된 exe는 GitHub의 「2. 배포하기」에서 만들어진다.
- 빌드 오류를 받으면 오류 줄의 파일·줄 번호를 보고 그 부분만 고친다.

## 작업 끝에 확인
- 「1. 시험 빌드」가 초록 체크로 끝나는지.
- 그룹 기능을 건드렸다면 `--profile=A`, `--profile=B`로 두 개 띄워 서로 보이는지.
- 쉬는 동안 CPU가 크게 늘지 않았는지.
