# 변경 기록

## [Unreleased]

### Changed

- 게시 후 수동 Windows 검증 워크플로를 읽기 전용으로 전환하고 실행 결과를 기록했다.

## [0.2.0] - 2026-12-18

### Added

- Phase 2의 프로세스별 TCP·UDP 송수신 속도와 어댑터 측정, 권한 안내를 추가했다.
- PID 집계와 경계값 테스트, Windows 단일 실행 파일 검증을 추가했다.

### Changed

- Phase 1 커밋 작성자와 커미터 정보를 정정하고 커밋 전 계정 확인 절차를 추가했다.

- 기본 작업 브랜치를 `main`으로 통일하고 별도 브랜치가 필요한 예외 조건을 명시했다.
- v0.1.0 게시 결과와 Windows 러너 검증 기록을 갱신했다.

## [0.1.0] - 2026-12-18

### Added

- Windows x64용 런타임 포함 단일 실행 파일을 제공한다.

- .NET 10 솔루션과 공통 빌드 설정, WPF 시작 화면, Worker 호스트, Network 및 Contracts 프로젝트를 추가했다.
- SI 속도 변환과 xUnit 테스트, Windows CI 워크플로 및 개발 문서를 추가했다.

### Changed

- README에 구현 상태와 CLI 사용법을 반영하고 .gitignore에 로컬 인증 자료 패턴을 추가했다.

### Fixed

- 해당 없음.

### Removed

- 해당 없음.

### Security

- CI의 기본 권한을 저장소 내용 읽기로 제한했다.
