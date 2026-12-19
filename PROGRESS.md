# SpeedGate 진행 상황

마지막 업데이트 2026-12-20 (KST) · v1.1.2

## 완료 및 진행 중

- [v1.1.2](https://github.com/u987412365/SpeedGate/releases/tag/v1.1.2) 게시 완료. 커밋 `2603a1f`, Linux 크로스 빌드와 Windows 단일 EXE 빌드 성공. 게시된 업데이트 서명 및 SHA-256 `46492f5bd0e4ba553edbd7be5ccfb5eae3b4581734d53d481ff319b03af9c976` 확인. 배포 후 기존 테스트 설정을 복원했다.
- v1.1.2 즐겨찾기에 실행 파일명과 표시 이름을 저장한다. 기존 파일명 목록을 지원하고 아이콘은 메모리에서만 사용한다. 공통 앱 아이콘과 노란 별을 적용했다. 사용자 요청으로 테스트 및 Windows 실행 확인은 NOT TESTED.

- [v1.1.1](https://github.com/u987412365/SpeedGate/releases/tag/v1.1.1) 게시 완료. 커밋 `d8f7065`, Linux 크로스 빌드와 Windows 단일 EXE 빌드 성공. 게시된 업데이트 서명 및 SHA-256 `60f77548829134bed91d6addc2c4be98f83c0c6386dd870e39d5d9fbab89636c` 확인. 배포 후 기존 테스트 설정을 복원했다.
- v1.1.1 즐겨찾기에 미실행·통신 대기 상태를 표시하고 우클릭 메뉴와 선택한 프로세스의 글자색을 개선했다. 사용자 요청으로 자동 테스트 및 Windows 실행 확인은 NOT TESTED.

- [v1.1.0](https://github.com/u987412365/SpeedGate/releases/tag/v1.1.0) 게시 완료. 커밋 `f7ef327`, Linux 크로스 빌드와 Windows 단일 EXE 빌드 성공. 게시된 업데이트 서명 및 SHA-256 `dc0eea8a285151ffa2b8a1bea6ce1857a5c2160b88285c28023a96fb1d946d04` 확인. 이번 릴리즈에만 적용한 테스트 생략 설정을 원복했다.

- v1.1.0 실행 파일명별 즐겨찾기 저장과 우클릭 등록·해제, 즐겨찾기 기본 탭을 추가했다. 제한 행의 강조 막대를 유지하고 이름 열을 정렬했다. 사용자 요청으로 자동 테스트 및 Windows 실행 확인은 NOT TESTED.

- v1.0.0 프로세스 이름 헤더의 왼쪽 여백을 24 DIP로 조정하고 제한 불가 행의 관리 버튼을 숨겼다. 닫기 버튼 오른쪽의 6 DIP 여백을 제거했다. 별도 로컬 테스트는 NOT TESTED.

- v0.5.10 펼침 버튼·아이콘·이름 간격을 각각 4 DIP, 업로드와 제한값 간격을 16 DIP 늘렸다. 새 제한을 맨 위로 올리고 적용 시 해당 행으로 이동한다.
- README에 Windows WPF 예시 데이터 캡처와 빠른 시작 안내를 배치했다. Capture dashboard는 문서용 이미지 생성 전용이다. 별도 로컬 테스트 및 실제 Windows 업데이트는 NOT TESTED.

- v0.5.9 프로세스 표의 가로·세로 스크롤바를 통일했다. 행 최소 높이 45 DIP, 아이콘 24 DIP, 속도별 색상, 열 정렬과 제한 상태 요약을 적용했다. 제한 진단 원문은 툴팁에 유지한다.
- 공개 README를 실행·사용 방법과 제약, 업데이트 및 라이선스 안내로 개편했다. 배포 본문은 해당 버전의 변경 목록을 사용한다.
- PASS — Linux WPF 크로스 빌드(경고·오류 0건), README GFM 변환 및 내부 경로 검사, 배포 워크플로 문법과 변경 목록 5건 추출, git diff --check.
- NOT TESTED — Windows에서 배율별 긴 이름·양방향 제한값·마지막 행, 양축 드래그·트랙·키보드·휠, 갱신 중 위치와 그룹 펼침, v0.5.8에서 실제 업데이트를 확인해야 한다.

- v0.5.8 프로세스 표에 폭 10 DIP의 세로 스크롤바와 6 DIP 손잡이를 적용했다. 도구 영역 아래 간격은 9 DIP다. Windows 배율별 육안 검사와 실제 자동 업데이트는 NOT TESTED.
- v0.5.7 기반 서명 작업. Actions 자동 서명과 게시 전 검증을 구현했다. Linux에서 공개된 v0.5.7 서명 및 변조 거부 확인 PASS. Actions Secret 서명 검증 PASS. 차기 Windows 업데이트는 NOT TESTED.
- [v0.5.7](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.7) 커밋 `92d7bee`, SpeedGate.exe SHA-256 `58c3de1d450a53fd75a738fd72d706ee7c63b6f114139ca158b46c0ba9098160`. Windows CI 76건 PASS, 드라이버 2건 제외. 첫 EXE 시험 종료 시간 초과(원인 미확인), 동일 커밋 재검증에서 툴팁·커서·실행·종료·ETW 정리 PASS. 게시 전후 서명 검증 PASS. 실제 마우스 강조색 육안 확인은 미실시.
- 창 제어 버튼에 회색·빨간색 배경 강조와 상태별 툴팁을 적용했다.
- [v0.5.6](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.6) 커밋 `d9a4be1`, SpeedGate.exe SHA-256 `529794fc5c2c71193801ca39a935978f6760bf568fbba2b7d6f0fcf6ea0adcc6`. Windows CI 76건 PASS, 드라이버 2건 제외. 420 × 340에서 제목·안내문 분리, 모의 진행률 42%, 업데이트 실패 복구, EXE 실행·종료 및 서명 검증 PASS. 차기 버전 실제 다운로드 전환은 NOT TESTED.
- v0.5.6 제목과 버전 간격을 넓히고 업데이트 창의 제목과 안내를 분리했다. 다운로드한 바이트 비율을 진행 막대와 백분율로 표시한다.
- [v0.5.5](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.5) 커밋 `c3c65bc`, SpeedGate.exe SHA-256 `79f7ee5ff196e187c7e2055a8602f1833d698530e30ad64f0d3bd40ae6bad30a`. Windows CI 76건 PASS, 드라이버 2건 제외. 900 × 550에서 그래프 각각 77 DIP 확인. 모의 업데이트 진행 중 닫기 차단, 성공 및 실패 복구, EXE 실행·종료 및 서명 검증 PASS. 차기 버전 실제 전환은 NOT TESTED.
- v0.5.5 제목과 버전의 기준선을 맞추고 트래픽 카드 최소 높이를 192 DIP로 조정했다. 업데이트 실행 중 창 닫기를 차단한다.
- [v0.5.4](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.4) 커밋 `7d33a92`, SpeedGate.exe SHA-256 `2f69b9d68486eed9b1c50fd3979bd674d064c35655a46116978e341f176159f9`. Windows CI 76건 PASS, 드라이버 2건 제외 중 TCP 시험 별도 실시. 첫 양방향 시험 업로드 7.71 Mbps FAIL. 시험용 업로드 연결 분리 및 송신 버퍼 축소 후 같은 기준에서 두 TCP 연결 합계 50.15 Mbps, 업로드 10.00 Mbps PASS. WPF 업데이트 창·정렬·그룹 요청, EXE 실행·종료 및 릴리즈 서명 PASS. 실제 브라우저 다중 PID 및 차기 버전 전환은 NOT TESTED.
- v0.5.4 시작 전 필수 업데이트, 그룹 합산 제한, 기본 이름순, 버튼 테두리와 창 아이콘 개선. 이전 버전의 업데이트 방식은 소급 변경되지 않는다.
- [v0.5.3](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.3) 단일 EXE, 커밋 `07f3590`, SHA-256 `1d42dbba7a9c806f0c4809ab871fcac04463de16e8adbc3c89d7b511928f5321`. Windows CI 76건 PASS, 드라이버 2건 제외 중 UDP 1건 별도 PASS(1 Mbps에서 60,000바이트 482ms). WPF 유휴 유지·PID 재사용·아이콘, 프로세스 종료 취소, EXE 실행·ETW 정리, 업데이트 서명 검증 PASS. 실제 Whale 및 제한 중 브라우저 종료는 NOT TESTED.
- 일반 앱 TCP와 단독 소유 UDP/443 합산, 종료 신호 취소, 유휴 PID 유지와 아이콘 대체 조회를 구현했다. 실제 Whale 다운로드와 보호 프로세스 아이콘은 사용자 환경 확인이 필요하다.
- [v0.5.2](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.2) 커밋 `76eb2b6`, SpeedGate.exe SHA-256 `beb0ca0eac2ca106a1ccf8602e150e7c773ad43c1761b984a5218bab5c2cfec1`. 일시적 CLI 인증 오류 해결 후 CI 및 Windows 검증 PASS. 그룹 펼침·접기, 버전, UAC, 아이콘, 실시간 PID, 종료와 ETW 정리를 확인했다. GitHub 해시 일치 및 게시 전후 서명 검증 PASS. 새 버전으로의 자동 업데이트 실환경 시험은 미실시.
- v0.5.2에서 프로세스 아이콘 왼쪽에 그룹 화살표를 배치했다. 독립 Worker 진입점을 제거했다. 배포명은 SpeedGate.exe로 고정하고 업데이트 캐시는 버전별로 유지한다. v0.5.1 이하는 한 번 수동 다운로드해야 한다.

- [v0.5.1](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.1) 단일 EXE 게시 완료. 커밋 `db66a9c`, SHA-256 `047d7ad76cd7a36cd91fbf8e71b3b8f68795faaa26ddc4ba1b0a01ad511c33b7`. 게시 전후 앱의 공개키로 릴리즈 메타데이터 서명을 검증했다. Windows 게시자 서명은 미적용이다.
- 최초 Windows 시험에서 그룹명 대소문자 비교로 펼침이 취소되던 오류를 발견해 수정했다. 다음 릴리즈 전 저장소 외부의 서명 개인키 보관 상태를 확인한다.

- v0.5.1에서 알림 영역 크기 고정, 주요 앱 목록과 PID 그룹, UAC 자동 요청, GitHub 정식 버전 조회와 서명 검증 및 다음 실행 시 적용을 추가했다. 후속 릴리즈는 docs/ARCHITECTURE.md의 서명 절차를 따른다.

- [v0.5.0 릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.5.0)에 커밋 `8bf779c`의 미서명 Windows x64 단일 EXE를 게시했다. SHA-256 `a33fc0ee91c43c02ecae11d8028564ad5ea3fdd4020e4cd4678d2c2507a40bac`가 러너와 GitHub에서 일치한다. 배포 후 일회성 업로드 권한을 제거했다.

- Phase 5에서 승인된 시안 및 앱 아이콘을 저장하고 WPF 대시보드, 검색·정렬·필터, 단위 선택, 제한 설정 창과 대상 확인을 구현했다.
- v0.4.0은 사용자 PC에서 동작을 확인했다. 실제 Xbox 트래픽을 담당하는 gamingservicesnet과 보호 대상 gamingservices의 구분을 개선했다.

- [v0.4.0](https://github.com/u987412365/SpeedGate/releases/tag/v0.4.0)에 커밋 `9d5d84f`의 Windows x64 미서명 단일 EXE를 게시했다. 러너와 자산의 SHA-256은 `17824b945d5935f363b1a3ead7f7d885beb43a1615879b1dd366d8b4b5c89c04`로 일치한다. 임시 업로드 단계와 쓰기 권한은 제거했다.

- v0.4.0 첫 Windows 동시 시험은 다운로드 50.13, 업로드 7.24 Mbps로 업로드 기준 미달. 필터 경유량이 송신량을 초과해 대기열 시간 상한을 350ms에서 1초로 조정하고 루프백 업로드 송신 버퍼를 64 KiB로 제한했다. 재전송 원인은 확정되지 않았다.

- Phase 4에서 PID별 TCP 양방향 설정, 합산 제한, 동시 규칙 4개, 실시간 변경·해제와 경유 평균 표시를 구현했다. UDP·QUIC은 모니터링만 지원한다.
- v0.3.1 사용자 시험에서 Xbox TCP 36개 제한 시 GamingServicesNet 48.46 Mbps, 해제 후 94.88 Mbps를 확인했다. Xbox 앱은 각각 46.1, 88.7 Mbps였다. 시점별 화면 수치이며 장시간 평균은 아니다.

- Windows 다중 필터 시험에서 WinDivert 서비스 시작 오류가 발생해 필터 핸들을 순서대로 열도록 변경했다.

- v0.3.0 사용자 시험에서 대상 TCP가 32개를 넘어 제한이 중지됐다. 실제 연결 수는 알 수 없다. v0.3.1에서 필터를 최대 8개로 나누고 전체 50 Mbps 일정을 공유하도록 수정했다. [v0.3.1](https://github.com/u987412365/SpeedGate/releases/tag/v0.3.1)에 커밋 `d1e3a5b`의 미서명 단일 EXE를 게시했다. 러너와 GitHub 자산의 SHA-256은 `68ae4e15ca03233b3421cb3f0e93636ec49291c82c5fe31f19066a83aca293d2`로 일치한다.

- [v0.3.0 릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.3.0)에 검증한 커밋 `536c276`의 Windows x64 단일 EXE를 게시했다. 러너와 GitHub 자산의 SHA-256은 `263a723a4af323d9bba7ecf5884dcf80cbacba0c3e21a92451446b9862b26b5d`로 일치한다. 앱은 미서명이다. 배포 후 수동 검증 워크플로에서 업로드 단계와 쓰기 권한을 제거했다.

- v0.2.2 사용자 시험에서 이더넷 2가 유지됐으며 GamingServicesNet이 약 90~94 Mbps를 사용했다. Phase 3에서 서비스 소유 TCP 다운로드 연결을 합산하는 50 Mbps 기술 검증 기능을 구현했다. 비정상 종료 복구는 추가 검증이 필요하다.

- [v0.2.2 릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.2.2)에 단일 EXE를 게시하고 SHA-256 일치를 확인했다.

- Phase 2 마무리로 Windows 경로 기반 자동 선택, 알려진 필터 제외, 사용자별 선택 복원, 두 자리 속도 표시와 최근 측정 경고를 구현했다. 사용자 PC에서 Xbox 다운로드 중 WFP 필터로 전환됐던 현상은 실제 장치에서 재확인이 필요하다.

- [v0.2.1 릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.2.1) 단일 EXE 게시 및 SHA-256 대조 완료. 사용자 PC에서 어댑터를 직접 선택하고 작업 관리자와 비교할 예정이다.

- v0.2.1에서 활성 어댑터 합산을 단일 어댑터 선택 방식으로 변경하고 어댑터와 PID의 측정 구간을 QPC 기준으로 맞췄다. Linux Release 빌드 및 자동 테스트 32건 통과. 100 Mbps 회선의 Xbox 다운로드 시 기존 합계가 약 492 Mbps인 두 시점에서 gamingservicesnet이 약 167 및 14 Mbps로 표시됐다. 실제 원인은 미확정이며 수정본의 Windows 비교가 필요하다.

- [v0.2.0 릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.2.0)에 Windows x64 단일 EXE를 게시했다. 코드 서명은 적용하지 않았다. 러너와 GitHub 자산의 SHA-256이 일치한다.

- Phase 1 기반 위에 ETW PID별 송수신량, 어댑터 카운터, 권한 안내 및 한국어 실시간 표를 구현했다. Desktop이 App과 Service를 연결한다. 개발 브랜치는 main 하나다.
- 공유 서비스의 실제 요청 앱은 구분할 수 없다. Windows 서비스 등록은 계획에 없다.

## 검증 기록

| 환경 및 항목 | 상태 | 결과 |
| --- | --- | --- |
| [v0.4.0 CI](https://github.com/u987412365/SpeedGate/actions/runs/50169690036) 및 [Windows 실행 시험](https://github.com/u987412365/SpeedGate/actions/runs/50169691687) | PASS | 일반 67건, 드라이버 통합 1건. 루프백 동시 전송 50/10 설정에서 49.98/8.78 Mbps. EXE 버전, 입력란 편집, PID, 정상 종료와 ETW 정리, 어댑터 복원 확인 |
| [v0.5.0 CI](https://github.com/u987412365/SpeedGate/actions/runs/50175849261) 및 [Windows 검증](https://github.com/u987412365/SpeedGate/actions/runs/50175850640) | PASS | 일반 73건, 최소 크기 WPF 목록·검색·정렬·단위·필터·보호 대상·설정 창, EXE 버전과 ICO 10개 프레임, 실시간 PID 검색, 종료 및 ETW 정리, 어댑터 복원 |
| v0.5.0 드라이버 및 사용자 PC | NOT TESTED | 드라이버 통합 시험 1건 제외. 실제 Xbox 제한과 해제, Windows 10/11 배율별 화면 확인 필요 |
| [v0.5.1 CI](https://github.com/u987412365/SpeedGate/actions/runs/50258607636) 및 [Windows 검증](https://github.com/u987412365/SpeedGate/actions/runs/50258607925) | PASS | 알림 레이아웃, 필터·정렬·묶음과 펼침, 관리자 요청 매니페스트, EXE 실행 및 종료, 서명·변조 검사 |
| v0.5.1 사용자 PC | NOT TESTED | 실제 UAC 승인·취소, 다음 서명 릴리즈 자동 다운로드와 재실행 전환 |
| v0.5.0 Linux | PASS | Debug 및 Release 빌드, Core 34건과 Network 39건 통과 |
| v0.4.0 Linux | PASS | Debug 및 Release 빌드 및 Core 28건, Network 39건 통과 |
| v0.4.0 사용자 PC | NOT TESTED | 여러 실제 앱, 장시간 부하, 강제 종료 후 복구 |
| v0.3.1 Linux SDK 10.0.405 | PASS | Release 빌드 경고·오류 0, Core 19건과 Network 36건 통과, win-x64 단일 EXE 생성 |
| [v0.3.1 Windows CI](https://github.com/u987412365/SpeedGate/actions/runs/50166689340) 및 [실행 검증](https://github.com/u987412365/SpeedGate/actions/runs/50166690021) | PASS | 일반 55건, 드라이버 통합 1건. 필터 2개 루프백 합산 50.21 Mbps, 해제, EXE 버전·실행, PID, ETW 정리와 어댑터 복원 확인 |
| v0.3.1 실제 Xbox | PASS | TCP 36개 제한 및 수동 해제 후 속도 회복 관찰 |
| v0.3.0 Debian 13 x64, SDK 10.0.405 | PASS | NuGet 복원, 전체 Debug 및 Release 빌드, 각각 경고 0 오류 0 |
| v0.3.0 클라우드 Release 테스트 | PASS | Core 19건, Network 31건, Windows 전용 드라이버 시험 1건 제외 |
| [v0.3.0 Windows CI](https://github.com/u987412365/SpeedGate/actions/runs/50147543964) | PASS | Release 빌드 및 일반 테스트 |
| [v0.3.0 Windows 검증](https://github.com/u987412365/SpeedGate/actions/runs/50147542117) | PASS | 일반 50건과 별도 WinDivert 통합 시험 1건 통과. 루프백 TCP 2개 합산 50.06 Mbps. 드라이버 서명, EXE 버전 및 실행, 실시간 PID, 종료와 ETW 정리, 어댑터 선택 복원 확인 |
| [v0.2.2 Windows CI](https://github.com/u987412365/SpeedGate/actions/runs/50144775748) | PASS | 빌드, 테스트 41건, TRX 저장 |
| [v0.2.2 실행 시험](https://github.com/u987412365/SpeedGate/actions/runs/50144776201) | PASS | 버전, 단일 EXE 실행, 실시간 PID, 정상 종료, ETW 정리, 수동 선택 복원 및 자동 초기화 |
| [v0.2.1 Windows CI](https://github.com/u987412365/SpeedGate/actions/runs/50141850529) | PASS | 빌드, 테스트, TRX 저장 |
| [v0.2.1 실행 시험](https://github.com/u987412365/SpeedGate/actions/runs/50141851019) | PASS | 버전, 단일 EXE 실행, 어댑터 메뉴, 실제 통신 PID, 종료 및 ETW 정리 |
| [Phase 2 Windows CI](https://github.com/u987412365/SpeedGate/actions/runs/50138561930) | PASS | 복원, 빌드, 테스트 및 TRX 저장 |
| [Windows 단일 EXE](https://github.com/u987412365/SpeedGate/actions/runs/50138578055) | PASS | 테스트 27건, PowerShell 통신 중 이름·PID 표시, 종료 및 ETW 세션 정리 |
| Phase 1 클라우드 Worker | PASS | Generic Host 시작 및 종료 신호 처리, 종료 코드 0 |
| 프로젝트 참조 및 CI 정적 검토 | PASS | 순환 참조 없음, YAML 구문과 트리거, 권한, 실행 환경 확인 |
| Linux에서 WPF 실행 | BLOCKED | WindowsDesktop 런타임 필요 |
| v0.3.0 Windows 10/11 x64 로컬 | NOT TESTED | 사용자 PC 배율, 일반 권한 대체 동작, 장시간 속도 정확도와 Xbox 식별 미확인 |
| [Phase 1 Windows 빌드](https://github.com/u987412365/SpeedGate/actions/runs/50132485033) | PASS | 테스트 16건, 단일 EXE 실행과 창 제목 확인, 업로드 전후 SHA-256 일치 |
| GitHub Actions ci.yml | PASS | [최초 main 빌드 및 테스트 성공](https://github.com/u987412365/SpeedGate/actions/runs/50133545035) |

## 알려진 문제와 다음 작업

첫 아이콘 검증에서 서로 다른 렌더링 경로의 한 픽셀 비교가 실패했다. EXE 리소스 내 10개 원본 프레임의 바이트 일치와 WPF 이미지 로드를 직접 확인하도록 개선했다. 다음은 사용자 PC에서 v0.5.0의 DPI별 가독성과 여러 PID의 제한 변경 및 복구를 확인하는 일이다.

v0.4.0에서 우선 실제 두 PID에 서로 다른 한도를 걸어 변경·해제, 저속 업로드 편차, 장시간 부하, 강제 종료 후 복구를 확인한다. 시간 설정과 시험 버퍼를 함께 변경했으므로 최초 업로드 편차의 원인을 분리해 검증해야 한다. 한 시간 일정 시험은 시뮬레이션이다.

Linux에서 VSTest가 VSTEST_ARTIFACTS_DIRECTORY 미설정으로 사용자 전용 임시 폴더를 사용한다는 안내를 출력했다. Test SDK 18.13.0에서도 동일하며 테스트와 TRX 저장은 성공했다. Windows CI에서 재현 여부를 확인한다. 크로스 빌드는 WPF 표시나 Windows 네트워크 동작을 검증하지 않는다.

[테스트 절차](docs/TESTING.md)에 따라 일반/관리자 실행, 브라우저와 Xbox 다운로드 PID를 검증한다. 강제 종료 시 ETW 세션이 남을 수 있고 공유 서비스 트래픽의 실제 요청 앱은 확정할 수 없다. 100 Mbps 회선에서 Xbox 다운로드 기준 속도를 30초간 기록한다. 제한 시작 10초 뒤부터 60초간 제한 경유 속도와 GamingServicesNet 평균을 비교하고, 해제 및 강제 종료 후 통신 복구를 확인한다.
