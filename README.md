<img src="assets/SpeedGate.png" alt="SpeedGate 로고" width="72">

# SpeedGate

Windows에서 어떤 앱이 네트워크를 사용하는지 확인하고, 프로세스별로 다운로드와 업로드 속도를 제한할 수 있는 데스크톱 프로그램입니다. 대용량 파일을 받는 동안 화상 회의에 쓸 대역폭을 남겨 두거나 백그라운드 전송의 원인을 찾을 때 사용할 수 있습니다.

**[최신 버전 다운로드](https://github.com/u987412365/SpeedGate/releases/latest)** · Windows 10/11 x64 · 개발 버전 v0.5.9

## 다운로드 및 실행

1. [GitHub Releases](https://github.com/u987412365/SpeedGate/releases/latest)에서 **SpeedGate.exe**를 받습니다.
2. 파일을 실행하고 Windows의 관리자 권한 요청을 승인합니다. 별도 설치 프로그램이나 .NET 런타임 설치는 필요하지 않습니다.
3. 인터넷에 연결된 상태에서 업데이트 확인을 마치면 대시보드가 열립니다.

속도 제한을 처음 적용하면 포함된 WinDivert 드라이버와 DLL을 Program Files 아래 `SpeedGate.WinDivert.2.2.2-A` 폴더에 풀고 드라이버를 로드합니다. 보안 정책이 드라이버를 차단하면 보호 기능을 유지하고 모니터링만 사용하세요. 제한을 해제한 뒤에도 파일은 남으며 드라이버는 재부팅까지 남을 수 있습니다.

## 네트워크 사용량 확인

- **그래프**에서 선택한 어댑터의 최근 60초를 확인합니다. 측정 어댑터는 자동으로 선택되며, 직접 선택한 어댑터는 다음 실행에도 기억합니다.
- **프로세스 표**는 모든 어댑터의 트래픽을 합산합니다. 그래프와 합계가 다를 수 있습니다. 첫 결과는 약 3초 뒤에 나타나며 약 2초 전의 구간을 매초 갱신합니다.
- **주요 앱**에는 송수신 합계가 한 번이라도 0.01 Mbps 이상이었던 PID와 제한한 PID가 표시됩니다. **전체**, **통신 중**, **제한 중** 필터를 사용하거나 프로그램 이름, 실행 파일명, PID로 검색하세요.
- 다크 테마에서 다운로드는 민트색, 업로드는 보라색이며 전송이 없으면 회색 대시로 표시됩니다. 속도 열 제목을 눌러 정렬하고 표시 단위를 Mbps, MB/s, Kbps 중에서 선택할 수 있습니다.

## 속도 제한하기

1. 대상 행에서 **제한 설정**을 누릅니다. 같은 실행 파일의 프로세스는 화살표로 펼쳐 개별 PID를 선택하거나 **그룹 제한**으로 한도를 공유할 수 있습니다.
2. 제한할 방향에 **1~1000 Mbps**를 입력하고 나머지 방향은 **무제한**으로 둡니다. 입력 단위는 화면 표시 단위와 관계없이 Mbps입니다.
3. **제한 적용**을 누르고 대상과 드라이버 안내를 확인합니다. 제한값에 마우스를 올리면 연결 수와 경유 속도 등 현재 진단 정보를 볼 수 있습니다.
4. **편집** 또는 **그룹 편집**에서 한도를 바꾸거나 **제한 해제**를 누릅니다. SpeedGate를 종료하면 모든 제한이 풀립니다.

## 알려진 제한 사항

- 제한은 대상 PID의 모든 어댑터에 걸쳐 적용되며 같은 프로세스의 다른 전송에도 영향을 줍니다. 그룹에는 적용 당시 실행 경로가 일치하는 PID만 포함됩니다. 나중에 시작한 프로세스는 자동으로 추가되지 않습니다.
- 현재 사용자 세션의 일반 앱은 TCP와 단독 소유 UDP 포트의 원격 443 트래픽을 지원합니다. 공유 UDP 포트, 루프백, IPv6 링크 로컬, 식별할 수 없는 대상과 `svchost.exe`는 제외합니다.
- Xbox 다운로드는 실제 전송을 담당하는 서비스가 표시될 수 있습니다. 서비스 소유가 확인된 GamingServicesNet은 TCP만 제한합니다. 모든 Xbox 다운로드에 적용되지는 않습니다.
- 규칙은 최대 4개이며 규칙당 TCP 연결과 UDP 포트는 각각 최대 256개입니다. 대상 종료, 30초간 대상 연결·포트 부재, 연결 상한 초과 또는 오류로 규칙이 해제될 수 있습니다. 실제 처리량은 연결 전환, 재전송, 회선과 CPU 상태에 따라 달라집니다.

## 자동 업데이트

시작할 때 GitHub의 최신 정식 버전을 확인합니다. 새 버전이 있으면 변경 내용을 읽고 **업데이트**를 누르세요. 전자서명, SHA-256, 파일 크기와 버전을 검증한 후 새 버전을 실행합니다. 기존 실행 파일은 유지됩니다. 업데이트용 전자서명과 별개로 EXE에는 Windows 게시자 서명이 없습니다.

업데이트 확인이나 검증에 실패하면 메인 화면에 진입할 수 없습니다. 인터넷 연결과 GitHub 접근 상태를 확인하고 다시 시도하거나 최신 실행 파일을 직접 받으세요.

## 소스 코드 빌드

C#과 .NET 10, WPF, CommunityToolkit.Mvvm을 사용합니다. 네트워크 측정에는 ETW와 어댑터 카운터를, 속도 제한에는 WinDivert를 사용합니다. Windows 빌드와 배포는 GitHub Actions에서 수행합니다.

Windows x64에서 .NET 10 SDK를 설치한 뒤 저장소 루트에서 PowerShell로 실행하세요. 최초 복원에는 NuGet.org 접근 또는 패키지 캐시가 필요합니다.

```powershell
dotnet restore SpeedGate.slnx
dotnet build SpeedGate.slnx -c Release --no-restore
dotnet test SpeedGate.slnx -c Release --no-build
dotnet run --project src/SpeedGate.Desktop -c Release --no-build
```

개발 중인 0.x 버전입니다. [변경 기록](CHANGELOG.md) · [로드맵](ROADMAP.md) · [구조](docs/ARCHITECTURE.md) · [검증 절차](docs/TESTING.md)

## 라이선스

SpeedGate 자체에 적용되는 별도의 라이선스 파일은 현재 저장소에 없습니다. 외부 구성 요소에는 각 라이선스가 적용됩니다.

- [WinDivert 2.2.2-A 고지 및 대응 소스](src/SpeedGate.Network/Native/README.md) · [LGPL v3](src/SpeedGate.Network/Native/LICENSE.txt)
- [Microsoft.Diagnostics.Tracing.TraceEvent 저작권 및 MIT 라이선스](src/SpeedGate.Network/TraceEvent.LICENSE.txt)
- [CommunityToolkit.Mvvm 라이선스 정보](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.0)
