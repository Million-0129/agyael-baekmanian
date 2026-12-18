# 인수인계 문서 · 아갤 뭐해 백마니안 수정판

원작자(ebuls)에게 관리를 넘기기 위해 정리한 문서예요. 1.04 기준.
AI(ChatGPT 등)와 같이 작업한다면 이 문서와 `AGENTS.md`를 먼저 읽히세요.

---

## 1. 한눈에 보기
- 원작 「아갤 뭐해 0.8.0」을 고친 수정판. 원작과 저장 위치·자동 실행 항목이 분리되어 함께 설치해도 섞이지 않음.
- C# 5 / .NET Framework 4.x / WinForms. 외부 라이브러리·NuGet 없음. Windows에 기본으로 있는 `csc.exe`로 빌드.
- 배포: GitHub Releases (`Million-0129/agyael-baekmanian`). 1.02부터 앱이 스스로 새 버전을 확인하고, **서명이 맞을 때만** 교체함.
- 지향점: 지인끼리 쓰는 가벼운 데스크톱 펫. **메모리·CPU를 적게 쓰고 편한 것이 최우선.**

## 2. 처음 세팅 (원작자 PC)
1. Git, GitHub CLI 설치 후 로그인
   ```powershell
   winget install --id Git.Git -e
   winget install --id GitHub.cli -e
   gh auth login --web --git-protocol https
   ```
2. 저장소 받기 (원하는 폴더에서)
   ```powershell
   git clone https://github.com/Million-0129/agyael-baekmanian.git
   ```
3. 글꼴 넣기: 전달받은 `ChosunGu.TTF`를 저장소의 `글꼴` 폴더에 복사 (라이선스 확인 전이라 저장소에는 없음, `.gitignore`로 제외됨)
4. 서명 열쇠 넣기: 전달받은 `sign-private.xml`을 아래 위치에 둠 (폴더 없으면 만들기)
   ```
   %USERPROFILE%\.agyael-baekmanian\sign-private.xml
   ```
   이 파일은 **절대 저장소·채팅·클라우드 공유 폴더에 올리지 말 것.** USB 등 오프라인 백업 권장.
5. 빌드 시험
   ```powershell
   $env:AGYAEL_OUT="$env:TEMP\agyael-test"; .\build\build.ps1
   ```
   `build.ps1`의 기본 출력 폴더는 이전 관리자의 PC 경로(`D:\종합 백업\...\A`)예요. 원작자 PC에 맞게 바꾸거나 `AGYAEL_OUT`을 쓰세요. `release.ps1`도 완성 zip을 같은 기본 폴더에 복사하니 함께 바꾸세요.

## 3. 새 버전 내는 법
1. 코드 수정
2. `개발자료\코드\launcher.cs`의 `const string Version="1.04";` 숫자 올리기 (예 1.05)
3. `개발자료\코드\Oshi.cs`의 `AssemblyVersion("1.0.4.0")`도 같이 올리기 (파일 속성 표시용)
4. `CHANGELOG.md`에 바뀐 점 적기, `사용법\시작하기.txt`도 필요하면 고치기
5. 커밋·푸시
6. 릴리스
   ```powershell
   .\build\release.ps1           # 빌드·서명·zip까지만 (확인용)
   .\build\release.ps1 -Upload   # GitHub 릴리스로 올림
   ```
   - 임시 폴더에서 빌드하므로 앱을 켜 둔 채로도 됨.
   - 올라가는 파일: `Agyael-Baekmanian.exe`, `Agyael-Baekmanian.exe.sig`, `Agyael-Baekmanian-<버전>.zip`
   - **이 세 파일 이름은 앱 코드와 맞물려 있어서 바꾸면 자동 업데이트가 멈춤.**
7. 몇 분 뒤 이전 버전 앱에서 런처 오른쪽 아래 「새 버전」이 뜨는지 확인

## 4. 자동 업데이트·서명 구조 (중요)
- 앱(`updater.cs`)이 시작 15초 뒤, 이후 12시간마다 `api.github.com/repos/Million-0129/agyael-baekmanian/releases/latest`를 확인 (로그인·토큰 없음).
- 새 버전이면 알림 → 사용자가 누르면 exe와 `.sig`를 받아 검증 후 교체·재실행.
- `.sig` 형식: 첫 줄 버전, 둘째 줄 base64 서명. 서명 대상 문자열은
  `agyael-baekmanian\n<버전>\n<exe의 SHA-256 소문자 16진수>` (RSA-SHA256, PKCS#1 v1.5)
  → 예전 버전 파일을 새 버전인 척 올려도 통과 못 함.
- 앱이 믿는 공개 열쇠는 `updater.cs`의 `UpdateKeys` 배열:
  - `[0]` 백마니안(1.02~1.03을 배포한 열쇠, 백마니안 PC에만 있음)
  - `[1]` 원작자 전용 열쇠 (1.04에서 추가, 이번에 전달)
- **열쇠를 바꾸고 싶으면**: 새 공개 열쇠를 `UpdateKeys`에 추가한 버전을 *기존 열쇠로* 서명해 배포 → 모두 업데이트된 뒤 예전 열쇠를 빼면 됨.
- **열쇠를 잃어버리면**: 기존 사용자는 자동 업데이트가 안 됨 → 새 zip을 직접 받아야 함. 백업 필수.
- **열쇠가 유출되면**: 누군가 가짜 업데이트를 만들 수 있음 → 즉시 새 열쇠로 바꾸는 버전을 배포하고 유출된 열쇠를 `UpdateKeys`에서 빼기.
- 업데이트 교체 방식: 실행 중 exe를 `.old`로 이름 바꾸고 새 exe를 넣은 뒤 `--updated` 인자로 재실행, 다음 실행 때 `.old` 삭제.
- Program Files처럼 쓰기 막힌 폴더면 교체 대신 릴리스 페이지를 열어 줌.

## 5. 폴더 구조
```
README.md / HANDOFF.md / AGENTS.md / CHANGELOG.md
build/build.ps1      빌드 (csc.exe), 실행용 폴더 복사
build/release.ps1    빌드·서명·zip·업로드
build/res/           exe에 내장되는 그림 (기본 고양이, 방 배경 등)
개발자료/코드/*.cs    소스 (아래 표)
개발자료/그림/*.py    기본 고양이 픽셀 그림 생성 스크립트 (원작)
글꼴/ 배경/ 캐릭터/ 아이콘/ 사용법/ 진단/   배포 zip에 함께 들어가는 폴더
```

## 6. 소스 파일 지도 (`개발자료/코드`)
모두 `partial class Oshi`(메인 폼) 또는 작은 보조 클래스예요.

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
| `pixel.cs` | 픽셀 펫 그리기(투명 처리) |
| `updater.cs` | 자동 업데이트·서명 검증 |

## 7. 그룹 프로토콜 요약 (호환성 주의)
- 멤버 한 명 = 탭으로 나뉜 한 줄: `id  이름  상태  seq  메시지  확장`
- 확장 칸 = `toss~allow.sprite.target.greet`
  - `toss`: 던지기 정보 (0.8.0부터)
  - `allow`: 남에게 던져지기 허용 1/0 (1.01)
  - `sprite`: 캐릭터 그림 해시 (1.01)
  - `target`: 던진 대상 id (1.01)
  - `greet`: 인사말 UTF-8 base64url (1.03)
- **새 정보는 반드시 확장 칸 뒤에 `.`로 덧붙이기.** 0.8.0은 확장 칸을 모르면 무시하므로 연결이 유지됨. 칸 수(탭 개수)를 바꾸면 이전 버전과 연결이 깨짐.
- 메시지 종류: `P`(참여자→방장 내 행), `G`(방장→전원 전체 행), `I`(캐릭터 그림, 최대 18000자)
- 같은 공유기: UDP + AES + HMAC. 인터넷: MQTT 중계, 같은 키로 암호화.
- 방 정원 12명.

## 8. 사용자 데이터 위치
- `%LOCALAPPDATA%\OshiPocket_Baekmanian\` (실행 인자 `--profile=X`면 `_X`가 붙음)
  - `guest\` 또는 계정별 폴더: `info`(이름·칭찬스티커·방 테마·인사말), `pet.cfg`, `settings.txt`, `group.dat`
- `settings.txt`: 정수 17개, 순서대로
  `edge, screen, seconds, volume, opacity, scale, quiet, pixels, chatBubble, chatSound, share, allowThrow, tagsAlways, chatAvatars, danmaku, autoUpdate, bossIntro`
  → 항목을 늘릴 때는 **맨 뒤에 추가**하고 `InitSettings()`의 길이 검사에 새 길이를 넣기(예전 파일도 읽히게).
- 오류 기록: 실행 폴더 `진단\error.txt` 또는 `%TEMP%\Agyael_Baekmanian\error.txt`

## 9. 시험하는 법
- 한 PC에서 두 개 띄워 그룹 시험:
  ```powershell
  & ".\아갤 뭐해 백마니안 수정판.exe" --profile=A
  & ".\아갤 뭐해 백마니안 수정판.exe" --profile=B
  ```
  B에서 방을 만들고, A에서 초대 코드로 참여. 프로필 폴더(`OshiPocket_Baekmanian_A/_B`)는 시험 뒤 지우기.
- CPU 확인: 작업 관리자 또는 PowerShell `(Get-Process 이름).TotalProcessorTime`을 몇 초 간격으로 비교. 쉬는 동안 한 코어 기준 약 2% 안팎이 정상(대부분 펫이 걸으며 창을 옮기는 비용).

## 10. 지금 알려진 한계·할 일 후보
- 인터넷(다른 집) 그룹, 친구 던지기, 전체 화면 게임 중 입장 연출 건너뛰기는 실제 환경에서 충분히 시험하지 못함.
- 글꼴 `ChosunGu.TTF` 재배포 라이선스 미확인 → 확인되면 저장소에 넣어도 됨.
- 펫 걷기는 초당 30번 창을 옮기는 방식이라 CPU 대부분을 차지. 더 줄이려면 갱신 횟수를 낮춰야 하는데 움직임이 끊겨 보임.
- 저장소 소유자는 아직 `Million-0129`. 저장소를 원작자 계정으로 옮기면(Transfer) GitHub가 주소를 넘겨 주지만, 앱 코드의 `UpdateRepo` 값도 새 주소로 바꾼 버전을 **옮기기 전에** 한 번 배포해 두는 게 안전함.

## 11. 0.8.0에서 바뀐 것
`CHANGELOG.md` 참고.
