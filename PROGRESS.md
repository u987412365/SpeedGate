# SpeedGate 진행 상황

마지막 업데이트 2026-12-18 (KST) · Phase 1 / 10 · v0.1.0

## 완료 및 진행 중

- Phase 1 커밋 3건의 작성자와 커미터를 저장소 소유자로 정정했다. v0.1.0 태그의 소스 트리는 동일하며 배포 EXE는 기존 빌드다.

- 기본 개발 브랜치는 `main` 하나로 운영한다. 예외 조건과 푸시 기준은 [개발 규칙](AGENTS.md)을 따른다.

- Phase 1 코드와 문서 구성을 완료했다. 7개 프로젝트, 공통 설정, 한국어 WPF/MVVM 시작 화면, Worker 호스트, SI 속도 변환, xUnit 테스트, Windows CI 워크플로가 있다.
- Windows x64 단일 실행 파일로 App만 배포한다. .NET 런타임을 포함하며 코드 서명은 적용하지 않았다. [v0.1.0 릴리즈](https://github.com/u987412365/SpeedGate/releases/tag/v0.1.0)에 게시했다.
- 현재 남은 검증은 Windows 로컬 실행이다. [검증 절차](docs/TESTING.md)에 따라 결과를 추가한다.
- Phase 2~10은 미착수다. Network와 Contracts는 프로젝트만 있으며 Service에는 백그라운드 엔진이 없다. 패킷 수집·제어, 서비스 등록, 배포와 업데이트는 구현하지 않았다.

## 검증 기록

| 환경 및 항목 | 상태 | 결과 |
| --- | --- | --- |
| Debian 13 x64, SDK 10.0.405 | PASS | NuGet 복원, 전체 Debug 및 Release 빌드, 각각 경고 0 오류 0 |
| 클라우드 Release 테스트 | PASS | Core 15건, Network 의존성 1건, 실패 0, 건너뜀 0, TRX 2개 프로젝트 확인 |
| 클라우드 Worker | PASS | Generic Host 시작 및 종료 신호 처리, 종료 코드 0 |
| 프로젝트 참조 및 CI 정적 검토 | PASS | 순환 참조 없음, YAML 구문과 트리거, 권한, 실행 환경 확인 |
| Linux에서 WPF 실행 | BLOCKED | WindowsDesktop 런타임 필요 |
| Windows 10/11 x64 로컬 | NOT TESTED | 화면 크기·배율·바인딩, Worker 콘솔 종료, Windows 빌드 및 테스트 미확인 |
| [일회성 Windows 빌드](https://github.com/u987412365/SpeedGate/actions/runs/50132485033) | PASS | 테스트 16건, 단일 EXE 실행과 창 제목 확인, 업로드 전후 SHA-256 일치 |
| GitHub Actions ci.yml | PASS | [최초 main 빌드 및 테스트 성공](https://github.com/u987412365/SpeedGate/actions/runs/50133545035) |

## 알려진 문제와 다음 작업

Linux에서 VSTest가 VSTEST_ARTIFACTS_DIRECTORY 미설정으로 사용자 전용 임시 폴더를 사용한다는 안내를 출력했다. Test SDK 18.13.0에서도 동일하며 테스트와 TRX 저장은 성공했다. Windows CI에서 재현 여부를 확인한다. 크로스 빌드는 WPF 표시나 Windows 네트워크 동작을 검증하지 않는다.

Windows 검증 후 결과를 갱신한다. 별도 요청으로 Phase 2를 시작할 때 [구조 문서](docs/ARCHITECTURE.md)를 읽고 읽기 전용 모니터링과 프로세스 식별의 정확도부터 검증한다. 속도 제한 실험은 Phase 3에서 다룬다.
