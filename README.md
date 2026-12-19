<div align="center">

<img src="assets/SpeedGate.png" width="76" alt="SpeedGate">

# SpeedGate

**Windows에서 앱별 네트워크 사용량을 확인하고 대역폭을 관리하세요.**

[**SpeedGate.exe 다운로드 ↓**](https://github.com/u987412365/SpeedGate/releases/latest/download/SpeedGate.exe) · [릴리즈 노트](https://github.com/u987412365/SpeedGate/releases/latest) · [변경 기록](CHANGELOG.md)

Windows 10 · 11 x64 &nbsp; / &nbsp; 단일 실행 파일 &nbsp; / &nbsp; .NET 런타임 포함

![SpeedGate 대시보드에서 제한된 앱과 실시간 트래픽을 확인하는 화면](assets/dashboard.png)

<sub>v0.5.10 · 예시 데이터로 캡처한 Windows 화면</sub>

</div>

## 빠른 시작

1. **실행** — `SpeedGate.exe`를 열고 관리자 권한을 승인하세요. 시작 시 업데이트를 확인하므로 인터넷 연결이 필요합니다.
2. **찾기** — 기본 화면은 **즐겨찾기**입니다. **전체** 탭에서 이름이나 PID로 검색한 뒤 행을 우클릭해 **즐겨찾기 등록** 또는 **즐겨찾기 해제**를 선택하세요. 실행 파일명과 표시 이름을 로컬에 저장합니다. 같은 실행 파일명의 모든 PID에 노란 별이 표시됩니다. 그룹을 펼치면 개별 프로세스를 선택할 수 있습니다.
3. **제한** — **제한 설정** 또는 **그룹 제한**에서 방향별로 1~1000 Mbps를 입력하세요. 제한하지 않을 방향은 **무제한**으로 둡니다.
4. **관리** — 새로 제한한 항목은 표 맨 위에 표시됩니다. **편집**에서 값을 바꾸거나 **제한 해제**를 누르세요. 앱을 종료하면 모든 제한이 풀립니다.

아이콘 이미지는 저장하지 않습니다. 실제 아이콘을 읽기 전에는 공통 앱 아이콘을 표시합니다. 기존 즐겨찾기는 표시 이름이 확인되면 자동으로 저장합니다.

즐겨찾기에는 종료한 앱도 **미실행**으로 남습니다. 실행 중이지만 아직 통신이 관측되지 않은 앱은 **실행 중 · 통신 대기**로 표시됩니다. 실행 여부는 약 5초마다 확인합니다. 두 상태 모두 우클릭으로 즐겨찾기를 해제할 수 있습니다.

## 화면 읽기

| 위치 | 확인할 내용 |
| --- | --- |
| 실시간 그래프 | 선택한 어댑터의 최근 60초 · Mbps, MB/s, Kbps 전환 |
| 프로세스 표 | 전체 어댑터 합산 · 민트색은 다운로드, 보라색은 업로드 |
| 속도 열 제목 | 클릭해 속도순 정렬 · 제한 중인 항목은 상단 유지 |
| 제한값 | 마우스를 올려 TCP 연결, UDP 포트 및 경유 속도 확인 |

첫 측정값은 약 3초 뒤에 나타납니다. 그래프와 표는 측정 범위가 달라 합계가 다를 수 있습니다. 표시 단위와 관계없이 제한값은 Mbps로 입력합니다.

<details>
<summary><strong>드라이버와 속도 제한 범위</strong></summary>

속도 제한을 처음 적용하면 포함된 WinDivert 드라이버와 DLL을 Program Files 아래 `SpeedGate.WinDivert.2.2.2-A` 폴더에 풀고 드라이버를 로드합니다. 보안 정책이 드라이버를 차단하면 보호 기능을 유지하고 모니터링만 사용하세요. 제한을 해제한 뒤에도 파일은 남으며 드라이버는 재부팅까지 남을 수 있습니다.

- 제한은 대상 PID의 모든 어댑터에 걸쳐 적용되며 같은 프로세스의 다른 전송에도 영향을 줍니다. 그룹에는 적용 당시 실행 경로가 일치하는 PID만 포함됩니다. 나중에 시작한 프로세스는 자동으로 추가되지 않습니다.
- 현재 사용자 세션의 일반 앱은 TCP와 단독 소유 UDP 포트의 원격 443 트래픽을 지원합니다. 공유 UDP 포트, 루프백, IPv6 링크 로컬, 식별할 수 없는 대상과 `svchost.exe`는 제외합니다.
- Xbox 다운로드는 실제 전송을 담당하는 서비스가 표시될 수 있습니다. 서비스 소유가 확인된 GamingServicesNet은 TCP만 제한합니다. 모든 Xbox 다운로드에 적용되지는 않습니다.
- 규칙은 최대 4개이며 규칙당 TCP 연결과 UDP 포트는 각각 최대 256개입니다. 대상 종료, 30초간 대상 연결·포트 부재, 연결 상한 초과 또는 오류로 규칙이 해제될 수 있습니다. 실제 처리량은 연결 전환, 재전송, 회선과 CPU 상태에 따라 달라집니다.

</details>

<details>
<summary><strong>자동 업데이트 및 연결 문제</strong></summary>

시작할 때 GitHub의 최신 정식 버전을 확인합니다. 새 버전이 있으면 변경 내용을 읽고 **업데이트**를 누르세요. 전자서명, SHA-256, 파일 크기와 버전을 검증한 후 새 버전을 실행합니다. 기존 실행 파일은 유지됩니다. 업데이트용 전자서명과 별개로 EXE에는 Windows 게시자 서명이 없습니다.

업데이트 확인이나 검증에 실패하면 메인 화면에 진입할 수 없습니다. 인터넷 연결과 GitHub 접근 상태를 확인하고 다시 시도하거나 최신 실행 파일을 직접 받으세요.

</details>

<details>
<summary><strong>개발 환경 및 빌드</strong></summary>

C#과 .NET 10, WPF, CommunityToolkit.Mvvm을 사용합니다. 네트워크 측정에는 ETW와 어댑터 카운터를, 속도 제한에는 WinDivert를 사용합니다. Windows 빌드와 배포는 GitHub Actions에서 수행합니다.

Windows x64에서 .NET 10 SDK를 설치한 뒤 저장소 루트에서 PowerShell로 실행하세요. 최초 복원에는 NuGet.org 접근 또는 패키지 캐시가 필요합니다.

```powershell
dotnet restore SpeedGate.slnx
dotnet build SpeedGate.slnx -c Release --no-restore
dotnet test SpeedGate.slnx -c Release --no-build
dotnet run --project src/SpeedGate.Desktop -c Release --no-build
```

[변경 기록](CHANGELOG.md) · [로드맵](ROADMAP.md) · [구조](docs/ARCHITECTURE.md) · [검증 절차](docs/TESTING.md)

</details>

## 라이선스

SpeedGate 자체에 적용되는 별도의 라이선스 파일은 현재 저장소에 없습니다. 외부 구성 요소에는 각 라이선스가 적용됩니다.

- [WinDivert 2.2.2-A 고지 및 대응 소스](src/SpeedGate.Network/Native/README.md) · [LGPL v3](src/SpeedGate.Network/Native/LICENSE.txt)
- [Microsoft.Diagnostics.Tracing.TraceEvent 저작권 및 MIT 라이선스](src/SpeedGate.Network/TraceEvent.LICENSE.txt)
- [CommunityToolkit.Mvvm 라이선스 정보](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.0)
