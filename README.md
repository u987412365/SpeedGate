# SpeedGate

Windows 10/11 x64에서 앱별 네트워크 사용량을 확인하고 다운로드와 업로드 대역폭을 각각 제한하는 경량 데스크톱 프로그램을 목표로 합니다. 첫 제어 실험은 100 Mbps 회선에서 Xbox 다운로드를 50 Mbps로 유지하는 것입니다.

**Phase 1 · v0.1.0** — 현재 실행 화면에는 프로그램명, 버전, 단계만 표시됩니다. SI 속도 변환, Worker 호스트, 단위 테스트와 CI 구성을 마련했습니다. 모니터링, 속도 제한, 서비스 설치, 자동 업데이트는 [향후 계획](ROADMAP.md)에 포함됩니다.

[릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.1.0)에서 Windows x64용 단일 EXE를 받을 수 있습니다. .NET 런타임이 포함된 실행 파일이며 별도의 서비스 설치가 필요 없습니다.

## 구성

C#과 .NET 10을 사용합니다. [SpeedGate.slnx](SpeedGate.slnx)에 다음 프로젝트가 있습니다.

| 위치 | 역할 |
| --- | --- |
| src/SpeedGate.App | 한국어 WPF 화면과 CommunityToolkit.Mvvm |
| src/SpeedGate.Core | 플랫폼 독립 속도 변환 |
| src/SpeedGate.Network | Windows 네트워크 엔진을 위한 프로젝트 |
| src/SpeedGate.Contracts | 향후 UI와 서비스의 통신 계약 |
| src/SpeedGate.Service | Microsoft.Extensions.Hosting 기반 Worker와 기본 로깅 |
| tests/SpeedGate.Core.Tests | xUnit 단위 변환 검증 |
| tests/SpeedGate.Network.Tests | Windows 대상 엔진의 의존성 검사 |

## 개발 시작

Windows x64용 .NET 10 SDK 안정 버전을 설치하고 VS Code에서 저장소 루트를 엽니다. 선택 사항으로 C# 확장을 사용할 수 있습니다. Visual Studio IDE는 필요 없습니다. 최초 복원에는 NuGet.org 접근 또는 패키지 캐시가 필요합니다.

```powershell
dotnet --info
dotnet restore SpeedGate.slnx
dotnet build SpeedGate.slnx -c Release --no-restore
dotnet test SpeedGate.slnx -c Release --no-build
dotnet run --project src/SpeedGate.App -c Release --no-build
```

Worker는 별도 터미널에서 `dotnet run --project src/SpeedGate.Service -c Release --no-build`로 시작하고 Ctrl+C로 종료합니다. 화면 실행에 Worker가 필요하지 않습니다. Linux에서는 빌드와 현재 자동 테스트가 가능합니다. WPF 실행은 Windows에서 확인합니다.

[진행 상황](PROGRESS.md) · [변경 기록](CHANGELOG.md) · [구조](docs/ARCHITECTURE.md) · [검증 절차](docs/TESTING.md) · [개발 규칙](AGENTS.md)
