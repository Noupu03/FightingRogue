# FightingRogue

철권식 커맨드 공격에 로그라이크식 기술 강화를 더한 **2인 로컬 대전 격투 게임**입니다. 라운드에서 진 쪽이 상점에서 새 기술을 얻습니다.

| 구분 | 팀크리 겨울합숙 프로젝트 · 팀 프로젝트 |
|---|---|
| 기간 | 2025.12 ~ |
| 상태 | v1.0.0 배포, 코드 개편 진행 중 |

## 실행 화면

![타이틀 화면](docs/images/title.jpg)

| 필살기 맞대결 | 불꽃과 전격의 난타전 |
|---|---|
| ![두 캐릭터가 동시에 필살기를 쓰는 장면](docs/images/clash.jpg) | ![화염권과 풍신권이 맞부딪치는 장면](docs/images/exchange.jpg) |
| **패자의 상점** | **승패 결과** |
| ![상점에서 기술을 고르는 화면](docs/images/shop.jpg) | ![결과 화면](docs/images/result.jpg) |

<sub>대전과 상점 화면은 개편 중인 `refactor` 브랜치에서 찍었습니다.</sub>

## 기술 스택

Unity 6 (6000.2.15f1) · URP 2D · C# · Input System · Cinemachine · ScriptableObject (기술 데이터) · Position Based Dynamics 스틱맨 리그

## 주요 구현

- **커맨드 전투**: 방향과 버튼 조합 판정, 콤보, 가드와 가드 브레이크, 궁극기와 버스트
- **로그라이크 상점**: 라운드에서 진 쪽이 코스트로 기술을 사서 다음 라운드에 사용
- **절차적 캐릭터**: Position Based Dynamics 로 움직이는 스틱맨
- **게임 흐름**: 타이틀, 설정, 일시정지, 승패 결과, Windows 빌드 스크립트

## 진행 상황

| 범위 | 내용 |
|---|---|
| [v1.0.0](https://github.com/Noupu03/FightingRogue/releases/latest) | 타이틀부터 결과까지 한 판이 돌아가는 배포본 |
| [`refactor`](../../tree/refactor) | 전투 코드 분리와 버그 수정, 원래 커맨드 복원, 잡기, 키 설정, 상점·라운드 연출 개선. 플레이 확인 후 병합 예정 |
| 지원하지 않음 | 게임패드, 온라인 대전 |

## 실행

[Releases](https://github.com/Noupu03/FightingRogue/releases/latest)의 Windows용 ZIP을 풀고 `FightingRogue.exe` 를 실행합니다(배포본에는 배경음악이 없습니다). 직접 빌드는 Unity 메뉴의 **FightingRogue → Windows 빌드**를 사용합니다.

<sub>글꼴, 음원 등 외부 에셋의 권리는 각 저작권자에게 있습니다.</sub>
