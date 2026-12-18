# SpeedGate

Windows 10/11 x64에서 앱별 네트워크 사용량을 확인하고 다운로드와 업로드 대역폭을 각각 제한하는 경량 데스크톱 프로그램을 목표로 합니다. 첫 제어 실험은 100 Mbps 회선에서 Xbox 다운로드를 50 Mbps로 유지하는 것입니다.

**Phase 5 · v0.5.1** — [Windows x64용 EXE](https://github.com/u987412365/SpeedGate/releases/latest)를 실행하면 약 1초마다 어댑터 속도와 통신 중인 프로세스의 이름, PID, 다운로드·업로드 속도(Mbps)를 확인할 수 있습니다. .NET 런타임이 포함되어 있습니다.

상단의 **측정 어댑터**는 자동 모드에서 Windows의 인터넷 경로와 게이트웨이를 우선하며, 연결 중에는 트래픽 순위가 바뀌어도 유지됩니다. 알려진 WFP·NDIS 필터를 제외합니다. 이더넷 또는 Wi-Fi를 직접 선택하면 해당 어댑터 ID만 사용자별 로컬 설정에 저장합니다. 연결이 끊기면 임시로 자동 선택하고 재연결 시 복원합니다. 자동을 선택하면 저장한 ID를 지웁니다. 아래 표는 전체 어댑터의 프로세스별 수치입니다. 늦게 전달되는 이벤트를 반영하므로 첫 결과는 약 3초 후에 나타나고, 약 2초 전의 구간을 매초 표시합니다.

EXE를 더블클릭하면 Windows가 관리자 권한을 요청합니다. 요청을 취소하면 앱은 실행되지 않습니다. 브라우저나 Xbox 다운로드를 시작하고 작업 관리자의 세부 정보 탭에서 PID를 대조하세요. 공유 서비스가 대신 전송하면 해당 서비스가 표시될 수 있습니다. [측정 범위와 검증 방법](docs/TESTING.md)을 참고하세요.

## 대시보드

![SpeedGate 대시보드 시안](docs/design/SpeedGate-dashboard.png)

[HTML 디자인 시안](docs/design/SpeedGate.html)과 [제한 설정 시안](docs/design/SpeedGate-edit.png)은 예시 데이터를 사용합니다. [원본 앱 아이콘](assets/SpeedGate.ico)은 EXE에 포함되며 같은 디자인이 제목 왼쪽에 표시됩니다.

- 그래프는 선택한 어댑터의 최근 60초를 보여줍니다. 어댑터가 바뀌면 기록을 초기화합니다. 표시 단위는 Mbps, MB/s, Kbps 중 선택할 수 있습니다.
- 기본 **주요 앱**은 최근 45초 내 송수신 합계가 한 번이라도 0.01 Mbps 이상인 PID와 제한 중인 PID를 표시합니다. **전체**에는 최근 60초간 관측한 PID가 남습니다. 같은 실행 파일명의 미제한 PID는 **펼치기**로 구분합니다. 제한 중인 PID는 개별 표시합니다. 속도 열을 세 번 누르면 기본 고정 순서로 돌아갑니다. 통신 중과 제한 중 필터, 이름·실행 파일명·PID 검색, 다운로드·업로드 열 정렬을 지원합니다.
- 전송이 없는 행은 —, 0.01 미만의 양수는 < 0.01로 표시합니다. 그래프와 표의 범위와 측정 방식이 달라 합계가 다를 수 있습니다.

## 프로그램별 TCP 속도 제한

1. 관리자 권한으로 실행하고 대상 행의 **제한 설정**을 누릅니다. Xbox 다운로드는 일반적으로 gamingservicesnet.exe입니다. 보호된 대상에는 **제한 불가**가 표시됩니다.
2. 제한할 방향에 각각 1~1000 Mbps를 입력하고 다른 방향은 **무제한**을 체크합니다. 입력 단위는 화면 표시 단위와 무관하게 Mbps입니다.
3. **제한 적용** 후 대상과 드라이버 안내를 확인합니다. **편집**에서 값을 바꾸거나 **제한 해제**로 중지합니다. 창을 닫으면 모든 제한이 풀립니다.

- 같은 PID의 모든 어댑터에 걸쳐 연결된 TCP 데이터 패킷을 방향별로 합산합니다. 한 앱이 여러 PID를 쓰면 각각 선택해야 합니다. 같은 PID가 담당하는 다른 전송에도 영향을 줍니다. 최대 4개 PID, PID별 256개 연결입니다.
- 현재 사용자 세션의 프로세스와 서비스 소유를 확인한 GamingServicesNet을 지원합니다. svchost, 식별 불가, 루프백, IPv6 링크 로컬은 제외합니다. UDP·QUIC은 표에서만 측정합니다. 대상 종료, 30초간 대상 TCP 연결 없음, 연결 상한 초과 또는 오류가 발생하면 해당 규칙을 해제합니다.
- 경유 속도는 최근 최대 4개 구간의 IP 패킷 평균입니다. 연결 생성·교체, 재전송, 회선과 CPU 여건에 따라 실제 처리량은 목표와 다를 수 있습니다. [검증 절차](docs/TESTING.md)를 참고하세요.
- 제한 시작 시 내장된 [WinDivert 2.2.2-A](src/SpeedGate.Network/Native/README.md) x64 DLL, 드라이버와 라이선스를 Program Files 아래 SpeedGate.WinDivert.2.2.2-A 폴더에 풀고 드라이버를 요청 시 로드합니다. 제한 해제 후에도 파일은 남고 드라이버는 재부팅까지 남을 수 있습니다. 제거하려면 SpeedGate를 종료하고 해당 폴더만 삭제한 뒤 재부팅하세요. 보안 정책이 드라이버를 차단하면 보호 기능을 끄지 말고 모니터링만 사용하세요.
- Windows Service 설치는 [향후 계획](ROADMAP.md)에 포함됩니다.

## 자동 업데이트

v0.5.0 사용자는 v0.5.1을 한 번 직접 내려받으세요. v0.5.1부터 실행 시 GitHub의 최신 정식 버전을 조회합니다. 새 버전의 서명과 SHA-256, 파일 크기, 버전이 모두 맞으면 Program Files 아래 SpeedGate.Updates에 준비합니다. 다음에 기존 EXE를 열면 검증된 최신본이 실행됩니다. 실행 중인 제한을 업데이트 때문에 중단하지 않습니다. 원래 EXE는 그대로 남습니다.

네트워크나 검증 오류 시 기존 버전을 유지합니다. 복구가 필요하면 앱을 닫고 SpeedGate.Updates 폴더 이름을 변경한 뒤 기존 EXE를 실행하세요. 업데이트 서명과 Windows Authenticode는 서로 별개입니다. EXE는 Windows 게시자 미서명 상태입니다.

## 구성

C#과 .NET 10을 사용합니다. [SpeedGate.slnx](SpeedGate.slnx)에 다음 프로젝트가 있습니다.

| 위치 | 역할 |
| --- | --- |
| src/SpeedGate.Desktop | 단일 EXE 진입점 및 Worker 수명 관리 |
| src/SpeedGate.App | 한국어 WPF 화면과 CommunityToolkit.Mvvm |
| src/SpeedGate.Core | 속도 단위 변환 및 합산 전송 일정 |
| src/SpeedGate.Network | ETW, 어댑터 카운터, 소유 연결 검증 및 제한 |
| src/SpeedGate.Contracts | 측정 결과 데이터 계약 |
| src/SpeedGate.Service | Microsoft.Extensions.Hosting 기반 Worker와 기본 로깅 |
| tests/SpeedGate.Core.Tests | xUnit 단위 변환 검증 |
| tests/SpeedGate.Network.Tests | 트래픽 집계, 카운터와 의존성 검사 |

## 개발 시작

Windows x64용 .NET 10 SDK 안정 버전을 설치하고 VS Code에서 저장소 루트를 엽니다. 선택 사항으로 C# 확장을 사용할 수 있습니다. Visual Studio IDE는 필요 없습니다. 최초 복원에는 NuGet.org 접근 또는 패키지 캐시가 필요합니다.

```powershell
dotnet --info
dotnet restore SpeedGate.slnx
dotnet build SpeedGate.slnx -c Release --no-restore
dotnet test SpeedGate.slnx -c Release --no-build
dotnet run --project src/SpeedGate.Desktop -c Release --no-build
```

Worker 단독 시험은 Windows 터미널에서 `dotnet run --project src/SpeedGate.Service -c Release --no-build`로 시작하고 Ctrl+C로 종료합니다. 화면을 실행하면 Worker가 내장되므로 별도로 시작할 필요가 없습니다. Linux에서는 빌드와 현재 자동 테스트가 가능합니다. WPF 실행은 Windows에서 확인합니다.

[진행 상황](PROGRESS.md) · [변경 기록](CHANGELOG.md) · [구조](docs/ARCHITECTURE.md) · [검증 절차](docs/TESTING.md) · [개발 규칙](AGENTS.md)
