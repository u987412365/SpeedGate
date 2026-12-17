# SpeedGate

Windows 10/11 x64에서 앱별 네트워크 사용량을 확인하고 다운로드와 업로드 대역폭을 각각 제한하는 경량 데스크톱 프로그램을 목표로 합니다. 첫 제어 실험은 100 Mbps 회선에서 Xbox 다운로드를 50 Mbps로 유지하는 것입니다.

**Phase 2 · v0.2.2** — [Windows x64용 EXE](https://github.com/u987412365/SpeedGate/releases/tag/v0.2.2)를 실행하면 약 1초마다 어댑터 속도와 통신 중인 프로세스의 이름, PID, 다운로드·업로드 속도(Mbps)를 확인할 수 있습니다. .NET 런타임이 포함되어 있습니다.

상단의 **측정 어댑터**는 자동 모드에서 Windows의 인터넷 경로와 게이트웨이를 우선하며, 연결 중에는 트래픽 순위가 바뀌어도 유지됩니다. 알려진 WFP·NDIS 필터를 제외합니다. 이더넷 또는 Wi-Fi를 직접 선택하면 해당 어댑터 ID만 사용자별 로컬 설정에 저장합니다. 연결이 끊기면 임시로 자동 선택하고 재연결 시 복원합니다. 자동을 선택하면 저장한 ID를 지웁니다. 아래 표는 전체 어댑터의 프로세스별 수치입니다. 늦게 전달되는 이벤트를 반영하므로 첫 결과는 약 3초 후에 나타나고, 약 2초 전의 구간을 매초 표시합니다.

ETW 권한이 부족하면 어댑터 속도만 표시합니다. 프로세스 표가 필요하면 창을 닫고 EXE를 우클릭해 **관리자 권한으로 실행**하세요. 브라우저나 Xbox 다운로드를 시작하고 작업 관리자의 세부 정보 탭에서 PID를 대조하세요. 공유 서비스가 대신 전송하면 해당 서비스가 표시될 수 있습니다. [측정 범위와 검증 방법](docs/TESTING.md)을 참고하세요.

네트워크 설정을 변경하지 않으며 속도 제한, 서비스 설치, 업데이트는 [향후 계획](ROADMAP.md)에 포함됩니다.

## 구성

C#과 .NET 10을 사용합니다. [SpeedGate.slnx](SpeedGate.slnx)에 다음 프로젝트가 있습니다.

| 위치 | 역할 |
| --- | --- |
| src/SpeedGate.Desktop | 단일 EXE 진입점 및 Worker 수명 관리 |
| src/SpeedGate.App | 한국어 WPF 화면과 CommunityToolkit.Mvvm |
| src/SpeedGate.Core | 플랫폼 독립 속도 변환 |
| src/SpeedGate.Network | Windows ETW 및 어댑터 카운터 |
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
