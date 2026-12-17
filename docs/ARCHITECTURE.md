# SpeedGate 구조

## Phase 2 구현

실선은 현재 프로젝트 참조이며 점선은 향후 런타임 통신이다. 솔루션의 src 아래에 제품 프로젝트 6개, tests 아래에 테스트 프로젝트 2개가 있다.

```mermaid
flowchart LR
    Desktop --> App
    Desktop --> Service
    App[App · WPF] --> Core
    App --> Contracts
    Service[Service · Worker] --> Contracts
    Service --> Network
    Network --> Core
    CT[Core.Tests] --> Core
    NT[Network.Tests] --> Network
    App -. Named Pipe 계획 .-> Service
    Network -. 향후 연동 .-> WinDivert
```

- Desktop은 실행 진입점이다. Worker와 WPF를 같은 프로세스에서 시작해 별도 설치를 피한다. Service가 Network를 소유하고 App은 Contracts의 스냅샷만 전달받는다. 독립 Windows Service 및 Named Pipe는 향후 단계다.
- Network는 Microsoft.Diagnostics.Tracing.TraceEvent 3.2.8(MIT, 라이선스 포함)로 고유한 실시간 ETW 세션을 열고 종료 시 해제한다. Microsoft-Windows-Kernel-Network v0의 TCP 10/11, 26/27 및 UDP 42/43, 58/59에서 PID와 전송 크기만 읽는다. 홀수는 수신이다. 연결 및 재전송 이벤트를 제외한다. 주소, 페이로드, 실행 경로를 저장하지 않는다.
- 약 1초마다 어댑터 관측 시점의 QPC 틱으로 구간을 나눈다. PID별 이벤트를 발생 시각에 해당하는 구간(시작 포함, 끝 제외)에 합산하고 실제 경과 시간으로 나눈다. 최근 닫힌 두 구간까지 늦은 이벤트를 수용한 뒤 같은 구간의 어댑터 값과 함께 표시한다. 마감 뒤 도착한 이벤트는 다음 구간에 더하지 않는다. 마감 후 도착 횟수와 ETW 세션의 손실 증가량만 갱신 시점에 경고한다. 한 구간에서 최대 4096개 PID를 집계하고 초과 시 경고한다. 최초 이벤트보다 늦게 시작했거나 조회할 수 없는 프로세스는 식별 불가로 둔다. 같은 프로그램의 다른 PID는 구분한다.
- 활성 어댑터(루프백·터널 제외)의 누적 수신/송신량 차이를 각각 계산한다. 이름과 설명에서 알려진 WFP·NDIS·QoS 필터를 제외한다. 자동 모드는 GetBestInterface로 IPv4 목적지 1.1.1.1의 로컬 경로를 조회한다. 패킷을 전송하지 않는다. 최초 선택은 해당 경로, 게이트웨이 보유, 기타 연결 순서이며 동순위에서는 송수신량을 비교한다. 게이트웨이 연결은 유지하고 로컬 전용 연결보다 게이트웨이가 있는 연결을 우선한다. VPN 또는 특수 경로가 있으면 사용자가 직접 지정할 수 있다.
- 수동 선택은 %LOCALAPPDATA%/SpeedGate/adapter.txt에 해당 인터페이스 ID만 기록한다. 저장된 장치가 없으면 임시 자동 선택으로 동작하고 복귀하면 원래 선택을 복구한다. 자동 선택으로 변경하면 설정 파일을 삭제한다. PID 표는 어댑터 선택과 독립적이다. 첫 관측과 카운터 초기화 구간은 제외한다. 권한 부족 시 이 수치만 제공한다. ETW 지연·손실, 가상 어댑터, 계층 차이 때문에 측정치는 근사값이다.

### 속도 변환 정책

`SpeedConverter.Convert(value, from, to)`는 초당 비트 수를 기준으로 bps, Kbps, Mbps, Gbps, B/s, KB/s, MB/s, GB/s를 변환한다. SI 접두사는 단계마다 1000배이고 1 B는 8 bit다. 예를 들어 50 Mbps를 8로 나누면 6.25 MB/s다.

입력과 결과는 decimal이다. NaN과 무한대는 형식상 허용되지 않는다. 음수와 정의되지 않은 열거 값은 ArgumentOutOfRangeException으로 거부한다. 0에도 단위를 검증한다. 큰 계수를 작은 계수로 먼저 나누므로 중간 bps 값이 범위를 초과하는 문제를 피한다. 별도 표시용 반올림 없이 decimal 연산의 정밀도를 따르며 표현 한계보다 작은 값은 0으로 반올림될 수 있다. 결과 범위 초과 시 OverflowException을 전달한다.

## 향후 설계

### 엔진과 안전성

Service가 Network의 수집과 제어 작업을 독립적으로 시작하고 취소한다. 플랫폼에 독립적인 집계와 규칙은 Core에 두고 Windows API 및 WinDivert 핸들 처리는 Network 안에 한정한다. 이 경계에서 수집 방식이나 제어 엔진을 교체할 수 있도록 한다. WinDivert는 라이선스, 서명, 지원 OS와 재배포 조건을 먼저 확인한다.

프로세스 식별에는 PID 재사용과 공유 서비스의 모호성을 고려한다. 대상이 확실한 연결만 프로그램별로 합산하고 방향별 한도를 적용한다. 대상이 불명확하면 통과시키고 svchost.exe 전체를 제한하지 않는다. 패킷 대기열의 개수·바이트·대기 시간에 상한을 두고 장애 시 제어를 해제해 정상 통신부터 복구한다. 강제 종료 시 핸들 해제와 재시작 시 잔여 상태도 검증한다.

### 통신과 데이터

App은 로컬 Named Pipe로 상태를 조회하고 규칙 변경을 요청할 예정이다. Contracts에 버전, 요청 식별자, 오류 응답을 정의한다. Service에서 접근 권한, 메시지 길이와 입력 범위를 검사한다. 연결이 끊기면 UI는 이전 측정값을 현재 상태로 표시하지 않는다.

사용자 설정은 System.Text.Json으로 사용자별 데이터 폴더에 저장할 계획이다. 스키마 버전을 두고 임시 파일 교체와 이전 설정 복구를 지원한다. 서비스 정책은 별도 권한으로 보호한다. Microsoft.Extensions.Logging에는 필요한 집계값과 오류 코드만 남기며 보존 기간과 용량을 제한한다. 패킷 본문, 인증정보, 개인 경로는 기록하지 않는다. 향후 업데이트는 전자서명과 배포 파일의 무결성을 확인하고 검증 실패 시 기존 버전을 유지한다.
