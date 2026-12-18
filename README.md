# 아갤 뭐해 · 백마니안 수정판

지인들과 함께 쓰는 Windows 데스크톱 펫이에요. 작업표시줄 위를 캐릭터가 걸어 다니고, 그룹을 만들면 친구 캐릭터도 내 화면에서 함께 걸어요.

원작 「아갤 뭐해 0.8.0」을 바탕으로 백마니안이 고쳐 만든 수정판입니다. 1.04부터는 원작자(ebuls)가 관리해요. 원작과 설정·저장 위치가 분리되어 있어 함께 써도 섞이지 않아요.

## 받기
[Releases](https://github.com/Million-0129/agyael-baekmanian/releases/latest)에서 `Agyael-Baekmanian-<버전>.zip`을 받아 압축을 풀고 `아갤 뭐해 백마니안 수정판.exe`를 실행하세요.
사용법은 압축 안의 `사용법/시작하기.txt`에 있어요.

- Windows 10/11, .NET Framework 4.8 권장
- 1.02부터는 새 버전이 나오면 앱이 알려 주고, 누르면 자동으로 업데이트돼요.
  받은 파일은 배포자 서명을 확인한 뒤에만 교체해요.

## 직접 빌드하기
Windows에 기본으로 있는 C# 컴파일러만 있으면 돼요.

```powershell
.\build\build.ps1
```

- 출력 폴더는 환경 변수 `AGYAEL_OUT`으로 바꿀 수 있어요.
- 글꼴 파일(`글꼴/ChosunGu.TTF`)은 저장소에 없어요. 배포 zip에서 꺼내 `글꼴` 폴더에 넣어 주세요.
- 릴리스(빌드·서명·zip·업로드)는 `build/release.ps1 -Upload`로 해요. 서명 열쇠가 있는 배포자 PC에서만 동작해요.

## 폴더
- `개발자료/코드` C# 소스
- `build` 빌드·릴리스 스크립트와 내장 그림
- `캐릭터`, `배경`, `아이콘`, `사용법`, `진단` 배포 zip에 함께 들어가는 파일

## 관리·개발 문서
- [HANDOFF.md](HANDOFF.md) 인수인계: 세팅, 릴리스, 서명, 구조, 프로토콜
- [AGENTS.md](AGENTS.md) AI와 작업할 때 규칙
- [CHANGELOG.md](CHANGELOG.md) 버전별 바뀐 점
