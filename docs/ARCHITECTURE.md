# SpeedGate 구조

## Phase 1 구현

실선은 현재 프로젝트 참조이며 점선은 향후 런타임 통신이다. 솔루션의 src 아래에 제품 프로젝트 5개, tests 아래에 테스트 프로젝트 2개가 있다.

```mermaid
flowchart LR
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

- App은 Views에서 ViewModels의 읽기 전용 상태를 바인딩하고 Resources에서 다크 테마 색상을 가져온다. 버전은 공통 빌드 설정이 반영된 어셈블리에서 읽는다.
- Core와 Contracts는 net10.0으로 Windows 의존성을 차단한다. Network와 Contracts는 아직 프로젝트 경계만 정의했다. 메시지나 엔진 인터페이스는 실제 사용 사례가 정해질 때 도입한다.
- App, Network, Service, Network.Tests는 net10.0-windows 및 EnableWindowsTargeting을 사용한다. 실행 프로젝트는 x64다. Service는 Worker SDK의 Generic Host로 시작과 종료, 기본 로깅만 담당한다.
- Core.Tests는 순수 계산을, Network.Tests는 빌드된 엔진의 호스트 및 WPF 의존 여부를 검사한다.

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
