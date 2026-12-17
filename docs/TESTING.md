# 검증 절차

## 자동 테스트

저장소 루트에서 안정판 .NET 10 SDK로 실행한다. Linux x64에서도 Windows 참조 팩을 복원하면 현재 테스트를 실행할 수 있다. 관리자 권한과 네트워크 드라이버는 필요 없다.

```powershell
dotnet --info
dotnet restore SpeedGate.slnx
dotnet build SpeedGate.slnx -c Debug --no-restore
dotnet build SpeedGate.slnx -c Release --no-restore
dotnet test SpeedGate.slnx -c Release --no-build --logger trx
```

- Core만 실행하려면 `dotnet test tests/SpeedGate.Core.Tests -c Release`를 사용한다. 8개 단위의 SI 비율, 0과 음수, 잘못된 단위, 소수 왕복, 정밀도 한계, 최대값과 오버플로를 확인한다.
- Network.Tests는 Windows 대상 어셈블리의 참조를 검사한다. 실제 Windows API나 드라이버의 동작은 별도 통합 검증이 필요하다.
- 두 테스트 프로젝트의 TestResults 폴더에서 TRX를 확인한다. CI는 main Push, main 대상 PR, 수동 실행 시 windows-latest에서 Release 빌드와 테스트를 수행하고 test-results 아티팩트를 보관한다. 실행 로그와 결과의 실패·누락 여부를 함께 확인한다.

## Windows 로컬 확인

Windows 10과 11 x64에서 각각 일반 사용자로 위 빌드를 마친 뒤 실행한다.

```powershell
dotnet run --project src/SpeedGate.App -c Release --no-build
dotnet run --project src/SpeedGate.Service -c Release --no-build
```

1. SpeedGate 창이 중앙에 1100 × 700으로 열리고 900 × 550 미만으로 축소되지 않는지 확인한다. WPF의 크기 단위는 DPI 독립 단위다.
2. 배율 100%와 150%에서 다크 배경, 한국어 문구, SpeedGate, 버전 v0.1.0, Phase 1이 잘리지 않고 표시되는지 확인한다. 창을 닫고 프로세스 종료를 확인한다.
3. Worker 시작 로그를 확인하고 Ctrl+C로 종료한다. 권한 상승 요청, 서비스 등록, 드라이버 설치, 네트워크 설정 변경이 없어야 한다.

실제 성공은 PASS, 실패는 FAIL, 미실시는 NOT TESTED, 환경·권한으로 실행할 수 없는 경우는 BLOCKED로 기록한다. OS, SDK, 명령, 테스트 개수와 실패 재현 조건을 함께 남긴다.

## 향후 제어 실험

- Phase 3에서 100 Mbps 회선의 무제한 Xbox 다운로드가 50 Mbps를 충분히 넘는지 먼저 확인한다. 확인되지 않으면 제한 효과 판정을 보류한다.
- 같은 조건에서 50 Mbps 제한 전·중·후를 반복 측정한다. 초기 구간을 제외하고 대상의 모든 연결을 합산해 1초 단위 속도와 장기 평균, 편차, 순간 초과를 기록한다. 목표는 6.25 MB/s다. 측정 계층, 허용 오차와 관찰 시간은 실험 전에 정한다.
- 별도 앱 트래픽과 식별이 불분명한 공유 서비스가 제한되지 않는지 대조한다. 다운로드 중단과 재개, 연결 수 변동을 포함한다.
- 격리된 Windows 시험 환경에서 제어 중 UI 종료, Worker 강제 종료, 엔진 오류, 대기열 포화, 재시작을 각각 재현한다. 정상 통신 복구 시간, 핸들·메모리 반환, 잔여 제한과 중복 적용 여부를 확인한다. 복구되지 않으면 실패로 기록하고 추가 제어 시험을 중지한다.

## Windows x64 단일 실행 파일

저장소 루트에서 다음 명령으로 .NET 런타임을 포함한 WPF 앱을 만든다.

```powershell
dotnet publish src/SpeedGate.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o artifacts/win-x64
Get-FileHash artifacts/win-x64/SpeedGate.App.exe -Algorithm SHA256
```

v0.1.0 배포 파일명은 SpeedGate-v0.1.0-win-x64.exe다. 게시 전 파일 해시를 확인하고 Windows에서 별도 .NET 설치 없이 실행되는지 검증한다. 실행 시 네이티브 라이브러리가 임시 폴더에 풀릴 수 있다.
