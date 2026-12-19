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
- Network.Tests는 이벤트 방향, 여러 PID, 식별 실패, 시간 간격, 어댑터 재연결과 어셈블리 참조를 검사한다. 실제 Windows API나 드라이버의 동작은 별도 통합 검증이 필요하다.
- 두 테스트 프로젝트의 TestResults 폴더에서 TRX를 확인한다. CI는 main Push, main 대상 PR, 수동 실행 시 windows-latest에서 Release 빌드와 테스트를 수행하고 test-results 아티팩트를 보관한다. 실행 로그와 결과의 실패·누락 여부를 함께 확인한다.

## Windows 로컬 확인

Windows 10과 11 x64에서 각각 빌드한 뒤 EXE를 더블클릭하고 Windows 권한 요청을 확인한다.

```powershell
dotnet run --project src/SpeedGate.Desktop -c Release --no-build
```

1. SpeedGate 창이 중앙에 1100 × 700으로 열리고 900 × 550 미만으로 축소되지 않는지 확인한다. WPF의 크기 단위는 DPI 독립 단위다.
2. 배율 100%와 150%에서 다크 배경, 한국어 문구, SpeedGate, 버전 v0.5.7, 아이콘이 잘리지 않고 표시되는지 확인한다. 창을 닫고 프로세스 종료를 확인한다.
3. 같은 이름의 그룹에서 아이콘 왼쪽 화살표로 펼침과 접기를 확인한다. 그룹과 개별 PID에 각각 제한 버튼이 표시되어야 한다. 두 PID가 50 Mbps를 공유하고 하나를 종료해도 나머지에 적용되는지 확인한다.

4. UAC 취소 시 앱이 열리지 않고 승인 시 어댑터가 갱신되는지 확인한다. 브라우저 다운로드와 업로드를 각각 진행해 방향별 변화와 작업 관리자 세부 정보의 PID를 비교한다. 중단 후 제한하지 않은 PID가 60초 뒤 전체 목록에서 사라지는지 확인한다.
5. Xbox 다운로드를 시작·일시 정지·재개해 같이 변하는 PID를 기록한다. 공유 호스트만 보이면 Xbox로 확정하지 않는다. Mbps를 MB/s로 바꿀 때는 8로 나눈다. VPN과 가상 어댑터는 중복될 수 있고 로컬 통신과 ETW 버퍼 지연으로 두 합계가 다를 수 있다.
6. 별도 Windows 통합 시험은 관리자 PowerShell에서 `./tools/Test-Desktop.ps1 -File ./artifacts/win-x64/SpeedGate.exe`를 사용한다. 공개 NuGet 메타데이터를 읽는 PowerShell이 표에 표시되는지, 종료 후 ETW 세션이 남지 않는지 확인한다.

실제 성공은 PASS, 실패는 FAIL, 미실시는 NOT TESTED, 환경·권한으로 실행할 수 없는 경우는 BLOCKED로 기록한다. OS, SDK, 명령, 테스트 개수와 실패 재현 조건을 함께 남긴다.

## Xbox 속도 변동 재검증

상단에서 이더넷 또는 Wi-Fi를 선택해 작업 관리자 성능 탭의 동일한 어댑터와 대조한다. 자동 모드에서 WFP 필터가 목록에 없고 전송량 순위가 바뀌어도 같은 장치가 유지되는지 확인한다. 수동 선택 후 재시작, 연결 해제와 복구, 자동 모드 복귀를 확인한다. 표의 속도는 두 자리 소수로 표시되며 지연과 손실 경고는 신규 누락이 없는 다음 갱신에서 사라져야 한다. v0.5.1에서 첫 표시까지 약 3초, 이후 표시 시각과 실제 시각 사이에 약 2초의 차이가 있다. 다른 대용량 전송을 멈추고 30초 이상 Xbox 다운로드를 진행한다. 일시 정지와 재개 전후에 어댑터 값, gamingservicesnet PID별 속도, Xbox 자체 표시 단위와 추세, 마감 후 도착 및 ETW 손실 경고를 함께 비교한다. 수치가 지속적으로 다르면 가상 어댑터 중복과 누락된 전송도 조사한다. 단일 PID를 어댑터 합계에 강제로 맞추지 않는다.

## Phase 5 화면 검증

Windows에서 `dotnet run --project tools/VerifyUi -c Release`로 최소 크기 창, 보호 대상, 정렬, 검색, 표시 단위, 제한 창과 필터를 확인한다. 이 도구는 격리된 예시 데이터만 사용한다. 단일 EXE 검증은 실제 통신 PID 검색과 어댑터 복원을 별도로 확인한다. 실제 PC에서는 60초 그래프, 어댑터 전환 후 이력 초기화, 15초 유휴 행 제거, 규칙 유지 및 해제와 배율별 배치를 확인한다.

900 × 550에서 두 그래프가 최소 60 DIP인지 확인한다. 업데이트 창을 420 × 340으로 줄여 제목과 안내가 겹치지 않고 진행 막대와 백분율이 일치하는지 확인한다. 업데이트 중에는 닫기와 Alt+F4를 무시하고 실패 후 재시도 및 종료가 가능한지 확인한다. 알림이 생기고 사라질 때 표 높이와 기본 순서가 유지되는지 확인한다. 동일 이름의 PID를 펼쳐 개별 제한한다. 업데이트는 서명 오류, 손상 파일, 구버전 거부를 검사하고 차기 서명 릴리즈에서 변경 내용 스크롤과 닫기 시 종료, 업데이트 후 즉시 실행, 확인 실패 시 진입 차단을 확인한다.

## TCP 및 UDP 제어 검증

Whale에서 실제로 수신하는 PID에 50 Mbps를 적용하고 UDP/443 포트 수와 경유 속도를 확인한다. 공유 포트와 다른 PID의 전송은 제외되어야 한다. 제한 중 브라우저를 완전히 종료하면 규칙과 핸들이 정리되고 다시 열어도 제한이 이어지지 않아야 한다. 유휴 65초 후에도 실행 중인 항목은 유지되는지 확인한다.

기본 테스트는 드라이버 통합 시험을 건너뛴다. 격리된 Windows x64 관리자 환경에서만 다음 명령을 사용한다. WinDivert 설치 및 로드를 수반한다. 서로 다른 필터를 사용하는 두 로컬 TCP 스트림의 다운로드 합산 50 Mbps와 역방향 업로드 10 Mbps 동시 제한을 확인하고, 세 번째 연결 통과와 해제 뒤의 데이터 일치도 검사한다. 루프백은 WinDivert에서 송신으로 분류되므로 시험에서만 송신 필터를 쓴다. 제품의 수신 필터는 별도로 문법을 검증한다.

```powershell
$env:SPEEDGATE_TEST_DRIVER = '1'
try {
    dotnet test tests/SpeedGate.Network.Tests -c Release --filter Category=Driver --logger "console;verbosity=detailed"
} finally {
    Remove-Item Env:SPEEDGATE_TEST_DRIVER
}
```

관리자 권한으로 테스트용 TCP 전송 프로그램 두 개를 실행한다. 각각 표에서 선택하고 첫 PID에는 50/10, 두 번째에는 20/0 Mbps를 적용한다. 60초 평균과 별도 미지정 앱의 전송을 비교한다. 첫 규칙만 편집해 0/5로 변경하고 다운로드가 회복되는지 확인한다. 두 번째 규칙을 해제하고 첫 규칙이 유지되는지 확인한다. 종료한 PID의 규칙이 사라져야 한다. 30분 이상 반복하며 CPU와 메모리 증가, 강제 종료 후 복구를 기록한다.

실제 Xbox에서는 30초간 기본 속도를 확인하고 제한을 켠다. 10초 안정화 후 60초간 제한 경유 값의 평균 45~55 Mbps를 1차 목표로 삼는다. 실제 Xbox 앱 값과 작업 관리자, 다른 프로세스의 정상 통신도 확인한다. 제한 해제 후 30초 동안 속도가 원래 범위로 복귀하는지 확인한다. 경유량이 0이면 지원하지 않는 연결을 의심하고 성공으로 기록하지 않는다.


- 대상 선택 후 대상 TCP가 33~256개일 때 제한이 유지되는지, 제한 경유 속도가 필터 수에 비례해 증가하지 않는지 확인한다. 257개 이상이면 실제 연결 수와 중지 사유를 표시해야 한다.
- Xbox 시험 전 100 Mbps 회선의 무제한 Xbox 다운로드가 50 Mbps를 충분히 넘는지 먼저 확인한다. 확인되지 않으면 제한 효과 판정을 보류한다.
- 같은 조건에서 50 Mbps 제한 전·중·후를 반복 측정한다. 초기 구간을 제외하고 대상의 모든 연결을 합산해 1초 단위 속도와 장기 평균, 편차, 순간 초과를 기록한다. 목표는 6.25 MB/s다. 측정 계층, 허용 오차와 관찰 시간은 실험 전에 정한다.
- 별도 앱 트래픽과 식별이 불분명한 공유 서비스가 제한되지 않는지 대조한다. 다운로드 중단과 재개, 연결 수 변동을 포함한다.
- 격리된 Windows 시험 환경에서 제어 중 UI 종료, 앱 강제 종료, 엔진 오류, 대기열 포화, 재시작을 각각 재현한다. 정상 통신 복구 시간, 핸들·메모리 반환, 잔여 제한과 중복 적용 여부를 확인한다. 복구되지 않으면 실패로 기록하고 추가 제어 시험을 중지한다.

## Windows x64 단일 실행 파일

저장소 루트에서 다음 명령으로 .NET 런타임을 포함한 WPF 앱을 만든다.

```powershell
dotnet publish src/SpeedGate.Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o artifacts/win-x64
Get-FileHash artifacts/win-x64/SpeedGate.exe -Algorithm SHA256
```

v0.5.2부터 배포 파일명은 SpeedGate.exe다. 게시 전 파일 해시를 확인하고 Windows에서 별도 .NET 설치 없이 실행되는지 검증한다. 실행 시 네이티브 라이브러리가 임시 폴더에 풀릴 수 있다.

## 업데이트 서명 검증

- Linux 또는 Windows에서 `dotnet test tests/SpeedGate.Core.Tests -c Release --filter FullyQualifiedName~Published057Stamp`로 공개된 v0.5.7 서명 수락, 변조 및 동일 버전 거부를 검사한다.
- 승인된 main 반영 후 Actions → Verify update signing → Run workflow에서 main을 선택한다. contents 읽기 권한만 사용한다. PEM 누락·파싱 오류·키 불일치는 실패해야 한다. 정상 서명 검증과 변조 거부가 모두 성공하고 로그에 키 원문이 없으며 Artifact와 Release가 생성되지 않는지 확인한다. 운영 Secret을 바꾸거나 출력하지 않는다.
- Publish SpeedGate는 서명 시험에 사용하지 않는다. 차기 정식 배포 승인 후 main에서 제품 버전과 일치하는 새 태그를 입력하면 실제 게시한다. 업로드 이후 검사 실패 시 미공개 초안이 남을 수 있으므로 원인을 확인하고 수동 공개하지 않는다.
- 차기 게시 후 Windows 10/11 x64의 v0.5.7에서 새 버전 감지, 다운로드, 해시와 파일 버전 확인, 재실행을 검사한다. 손상 파일은 적용되지 않아야 한다.
