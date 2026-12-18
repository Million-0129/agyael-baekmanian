# 인수인계 문서 · 아갤 뭐해

원작자(ebuls)에게 관리를 다시 넘기기 위해 정리한 문서예요. 1.06 기준.
ChatGPT와 같이 작업한다면 이 문서와 `AGENTS.md`를 먼저 읽히세요(소스 zip을 통째로 올리면 GPT가 직접 읽어요).

---

## 1. 한눈에 보기
- 원작 「아갤 뭐해 0.8.0」을 1.01~1.05에서 고치고 기능을 더한 버전. 1.06부터 이름에서 "백마니안 수정판"을 빼고 원작 이름으로 돌아옴.
- C# 5 / .NET Framework 4.x / WinForms. 외부 라이브러리·NuGet 없음. Windows에 기본으로 있는 `csc.exe`로 빌드 → **Visual Studio 필요 없음.**
- 배포: GitHub Releases (`Million-0129/agyael-baekmanian`). 1.02부터 앱이 스스로 새 버전을 확인하고, **서명이 맞을 때만** 교체함.
- 지향점: 지인끼리 쓰는 가벼운 데스크톱 펫. **메모리·CPU를 적게 쓰고 편한 것이 최우선.**

## 2. 고치고 배포하는 법 (GitHub 사이트만 사용)
설치 없이 하는 자세한 순서는 **`처음부터_설명서.md`**. 요약:
1. Code → Download ZIP을 ChatGPT에 첨부하고 `ChatGPT_시작_프롬프트.txt`를 붙여 넣기
2. GPT가 준 파일을 Add file → Upload files로 올리기 (폴더째 끌어다 놓기)
3. Actions → **1. 시험 빌드** → 결과 exe로 시험
4. Actions → **2. 배포하기** → 빌드·서명·릴리스까지 자동

GPT가 자주 하는 실수: C# 6 이상 문법을 씀(`$"..."` 등) → 빌드 오류. 파일 일부만 주면서 나머지를 "...생략"으로 비움 → 기능이 사라짐. 예전 소스를 바탕으로 만들어 최근 변경을 되돌림 → 매번 최신 zip으로 시작하기.

### 버전을 올릴 때 같이 바꾸는 곳
- `개발자료/코드/launcher.cs`의 `const string Version` (예 1.07). **이 값이 안 올라가면 배포가 멈춤.**
- `개발자료/코드/Oshi.cs`의 `AssemblyVersion` (예 1.0.7.0)
- `CHANGELOG.md`, `사용법/시작하기.txt` 첫 줄

## 3. 자동 배포가 도는 방식
- `.github/workflows/test-build.yml`(시험 빌드, 열쇠 안 씀), `release.yml`(배포, main에서만). 둘 다 버튼을 눌러야만 돌아감.
- `build/ci-*.ps1`: 버전 확인, 글꼴 준비(최신 배포 zip에서 꺼내고 해시 확인), 빌드, 서명·배포.
- 서명 열쇠는 저장소 Settings → Secrets and variables → Actions의 **`SIGN_KEY`** (원작자 전용 열쇠 XML 전체). 저장소 주인이 넣음. 저장 후에는 다시 볼 수 없으니 원본 백업은 저장소 주인이 오프라인으로 보관.
- 배포 직전에 `UpdateKeys`의 공개 열쇠로 서명을 다시 확인함. 안 맞으면 배포하지 않음.
- 쓰기 권한이 있는 사람은 워크플로를 바꿔 열쇠를 빼낼 수도 있음 → 협업자는 믿는 사람만, 모두 2단계 인증.

## 4. PC에서 직접 하기 (선택)
- `빌드하기.cmd`: `빌드결과` 폴더에 exe 생성. 글꼴 `ChosunGu.TTF`는 배포 zip에서 꺼내 `글꼴` 폴더에 넣어 두기.
- `배포하기.cmd`: GitHub CLI(`winget install --id GitHub.cli -e`)와 `%USERPROFILE%\.agyael-baekmanian\sign-private.xml`이 있는 PC에서만 동작. Git이 있으면 소스 커밋·푸시도 함.
- 열쇠 파일은 **저장소 파일·채팅·ChatGPT에 절대 올리지 않기.** 공개 저장소라 누구나 받을 수 있게 됨. (`SIGN_KEY` Secrets만 예외)
- 릴리스 파일 이름 `Agyael-Baekmanian.exe`, `Agyael-Baekmanian.exe.sig`, `Agyael-Baekmanian-<버전>.zip`은 앱 코드와 맞물려 있어서 바꾸면 자동 업데이트가 멈춤.

## 5. 자동 업데이트·서명 구조 (중요)
- 앱(`updater.cs`)이 시작 15초 뒤, 이후 12시간마다 `api.github.com/repos/Million-0129/agyael-baekmanian/releases/latest`를 확인 (로그인·토큰 없음).
- 새 버전이면 알림 → 사용자가 누르면 exe와 `.sig`를 받아 검증 후 교체·재실행.
- `.sig` 형식: 첫 줄 버전, 둘째 줄 base64 서명. 서명 대상 문자열은
  `agyael-baekmanian\n<버전>\n<exe의 SHA-256 소문자 16진수>` (RSA-SHA256, PKCS#1 v1.5)
  → 예전 버전 파일을 새 버전인 척 올려도 통과 못 함.
- 앱이 믿는 공개 열쇠는 `updater.cs`의 `UpdateKeys` 배열:
  - `[0]` 1.02~1.05를 배포한 열쇠 (이전 관리자 PC에만 있음, 비상용)
  - `[1]` 원작자 전용 열쇠 (1.04에서 추가, 저장소 Secrets의 `SIGN_KEY`)
- **열쇠를 바꾸고 싶으면**: 새 공개 열쇠를 `UpdateKeys`에 추가한 버전을 *기존 열쇠로* 서명해 배포 → 모두 업데이트된 뒤 예전 열쇠를 빼면 됨.
- **열쇠를 잃어버리면**: 기존 사용자는 자동 업데이트가 안 됨 → 새 zip을 직접 받아야 함. 백업 필수.
- **열쇠가 유출되면**: 누군가 가짜 업데이트를 만들 수 있음 → 즉시 새 열쇠로 바꾸는 버전을 배포하고 유출된 열쇠를 `UpdateKeys`에서 빼기.
- 업데이트 교체 방식: 실행 중 exe를 `.old`로 이름 바꾸고 새 exe를 넣은 뒤 `--updated` 인자로 재실행, 다음 실행 때 `.old` 삭제. 사용자의 exe 파일 이름은 그대로 유지됨(1.05 이전에 받은 사람은 `아갤 뭐해 백마니안 수정판.exe` 이름 그대로 업데이트됨, 정상).
- Program Files처럼 쓰기 막힌 폴더면 교체 대신 릴리스 페이지를 열어 줌.

## 6. 이름에 대해 (바꾸면 안 되는 내부 이름)
1.06에서 화면·파일에 보이는 이름만 "아갤 뭐해"로 바꿨어요. 아래 내부 이름은 **그대로 둬야 해요.**

| 내부 이름 | 바꾸면 |
|---|---|
| 데이터 폴더 `%LOCALAPPDATA%\OshiPocket_Baekmanian` | 모두의 이름·인사말·칭찬스티커·그룹 연결·설정 초기화 |
| 릴리스 파일 `Agyael-Baekmanian.exe(.sig)`, 서명 문구 `agyael-baekmanian` | 기존 사용자 자동 업데이트 끊김 |
| `updater.cs`의 `UpdateRepo` (저장소 주소) | 위와 같음 |
| 자동 실행 등록 이름 `Agyael_Baekmanian` | "Windows 시작 시 자동 실행"이 꺼진 것처럼 보임 |

데이터 폴더가 원작 0.8.0과 달라서 0.8.0과 같이 깔려 있어도 섞이지 않아요.

## 7. 폴더 구조
```
README.md / HANDOFF.md / AGENTS.md / CHANGELOG.md
ChatGPT_시작_프롬프트.txt   ChatGPT에 처음 붙여 넣을 글
처음부터_설명서.md   사이트만으로 고치고 배포하는 순서
.github/workflows/   GitHub의 시험 빌드·배포 버튼
build/ci-*.ps1       위 버튼이 쓰는 스크립트
빌드하기.cmd / 배포하기.cmd   PC에서 직접 할 때 쓰는 더블클릭용
build/build.ps1      빌드 (csc.exe), 실행용 폴더 복사 → 빌드결과\
build/release.ps1    빌드·서명·zip·업로드
build/res/           exe에 내장되는 그림 (기본 고양이, 방 배경 등)
개발자료/코드/*.cs    소스 (아래 표)
개발자료/그림/*.py    기본 고양이 픽셀 그림 생성 스크립트 (원작)
글꼴/ 배경/ 캐릭터/ 아이콘/ 사용법/ 진단/   배포 zip에 함께 들어가는 폴더
빌드결과/            빌드하기.cmd 결과 (저장소에는 안 올라감)
```

## 8. 소스 파일 지도 (`개발자료/코드`)
모두 `partial class Oshi`(메인 폼) 또는 작은 보조 클래스예요. 빌드는 이 폴더의 `*.cs`를 전부 넣으니 새 파일을 만들어도 자동으로 포함돼요.

| 파일 | 하는 일 |
|---|---|
| `startup.cs` | `Main`, 실행 인자(`--safe`, `--profile=이름`, `--updated`), 오류 기록, 캐릭터 팩·글꼴 준비 |
| `Oshi.cs` | 메인 폼 생성, 바탕화면 펫 창(`PetWindow`), 30fps 이동 루프 `Frame()`, 프로필 저장/불러오기(`info`), Google 로그인, 트레이 |
| `launcher.cs` | 런처 화면 배치, 버전 문자열 `Version`, 방 안 말풍선 `RoomSay`, 걷기 미리보기, 캐릭터 설정 페이지 |
| `settings.cs` | 시스템 설정 탭들, 그룹 탭, **`Network()` (그룹 상태를 화면에 반영하는 중심 루프)**, 설정 저장/불러오기, 전역 단축키 |
| `style.cs` | 말풍선 모양·색, 소리 탭, 알림음 재생 |
| `net.cs` | 그룹 프로토콜(같은 공유기 UDP), 멤버 행 형식, 암호화 |
| `internet.cs` | 인터넷 그룹(공개 MQTT 중계 broker.emqx.io:8883 TLS) |
| `discover.cs` | 같은 공유기 그룹 찾기·참여 요청(UDP 43768) |
| `remember.cs` | 마지막 그룹 저장·자동 재접속(DPAPI 암호화) |
| `friends.cs` | 친구 캐릭터 창, 그림 전송용 PNG 만들기, 친구 산책, 잡아 던지기 |
| `toss.cs` | 던지기 비행(내 펫·친구 펫) |
| `quick.cs` | 채팅창(Ctrl+Alt+I) |
| `chatlog.cs` | 채팅 내역 창(Ctrl+Alt+R), 입장·퇴장 안내 줄 |
| `danmaku.cs` | 티비플 효과(흐르는 채팅, 모니터 주사율 동기 60fps) |
| `boss.cs` | 입장 연출(보스 등장 띠·효과음), 입장/퇴장 감지 |
| `pixel.cs` | 픽셀 펫 그리기, 투명색 `MaskColor` |
| `updater.cs` | 자동 업데이트·서명 검증 |

## 9. 그룹 프로토콜 요약 (호환성 주의)
- 멤버 한 명 = 탭으로 나뉜 한 줄: `id  이름  상태  seq  메시지  확장`
- 확장 칸 = `toss~allow.sprite.target.greet`
  - `toss`: 던지기 정보 (0.8.0부터)
  - `allow`: 남에게 던져지기 허용 1/0 (1.01)
  - `sprite`: 캐릭터 그림 해시 (1.01)
  - `target`: 던진 대상 id (1.01)
  - `greet`: 인사말 UTF-8 base64url (1.03)
- **새 정보는 반드시 확장 칸 뒤에 `.`로 덧붙이기.** 이전 버전은 모르는 칸을 무시하므로 연결이 유지됨. 칸 수(탭 개수)를 바꾸면 이전 버전과 연결이 깨짐.
- 메시지 종류: `P`(참여자→방장 내 행), `G`(방장→전원 전체 행), `I`(캐릭터 그림, 최대 18000자)
- 같은 공유기: UDP + AES + HMAC. 인터넷: MQTT 중계, 같은 키로 암호화.
- 방 정원 12명.

## 10. 사용자 데이터 위치
- `%LOCALAPPDATA%\OshiPocket_Baekmanian\` (실행 인자 `--profile=X`면 `_X`가 붙음)
  - `guest\` 또는 계정별 폴더: `info`(이름·칭찬스티커·방 테마·인사말), `pet.cfg`, `settings.txt`, `group.dat`
- `settings.txt`: 정수 17개, 순서대로
  `edge, screen, seconds, volume, opacity, scale, quiet, pixels, chatBubble, chatSound, share, allowThrow, tagsAlways, chatAvatars, danmaku, autoUpdate, bossIntro`
  → 항목을 늘릴 때는 **맨 뒤에 추가**하고 `InitSettings()`의 길이 검사에 새 길이를 넣기(예전 파일도 읽히게).
- 오류 기록: 실행 폴더 `진단\error.txt` 또는 `%TEMP%\Agyael_Baekmanian\error.txt` → 오류가 나면 이 파일을 GPT에 보여 주기

## 11. 시험하는 법
- 한 PC에서 두 개 띄워 그룹 시험 (빌드결과 폴더에서):
  ```powershell
  & ".\아갤 뭐해.exe" --profile=A
  & ".\아갤 뭐해.exe" --profile=B
  ```
  B에서 방을 만들고, A에서 초대 코드로 참여. 프로필 폴더(`OshiPocket_Baekmanian_A/_B`)는 시험 뒤 지우기.
- CPU 확인: 작업 관리자. 쉬는 동안 한 코어 기준 약 2% 안팎이 정상(대부분 펫이 걸으며 창을 옮기는 비용).

## 12. 알려진 한계·할 일 후보
- 인터넷(다른 집) 그룹, 친구 던지기, 전체 화면 게임 중 입장 연출 건너뛰기는 실제 환경에서 충분히 시험하지 못함.
- 글꼴 `ChosunGu.TTF`: 원작 `글꼴/안내.txt`에 "무료 배포용 원본(수정·판매 금지)"과 출처가 적혀 있었음. 그 안내문과 함께라면 저장소에 넣어도 될 것으로 보임(지금은 제외 중).
- 펫 걷기는 초당 30번 창을 옮기는 방식이라 CPU 대부분을 차지. 더 줄이려면 갱신 횟수를 낮춰야 하는데 움직임이 끊겨 보임.
- 저장소 소유자는 아직 `Million-0129`. 원작자 계정으로 옮기려면(Transfer), 앱 코드의 `UpdateRepo`를 새 주소로 바꾼 버전을 **옮기기 전에** 한 번 배포해 두는 게 안전함.

## 13. 0.8.0에서 바뀐 것
`CHANGELOG.md` 참고.
