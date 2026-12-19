# SpeedGate 저장소 개발 규칙

## 시작과 범위

- 작업 전 PROGRESS.md, README.md, ROADMAP.md 및 관련 docs 문서와 하위 지침을 읽고 현재 구현과 요청 단계를 확인한다.
- `git status -sb`, `git diff`, `git diff --cached`, `dotnet --info`로 브랜치, 사용자 수정, SDK와 OS를 확인한다. 관련 없는 파일과 기존 변경을 보존하고 임의로 초기화하지 않는다.
- Windows 10/11 x64용 앱별 네트워크 관리 도구다. 요청 범위에 집중하고 다음 단계 기능, 드라이버 설치, 서비스 등록, 시스템 설정 변경을 선행하지 않는다.
- GitHub 원격 브랜치는 기존 `main`만 사용한다. 신규·임시 원격 브랜치와 Pull Request를 생성하지 않는다. Codex Cloud에서는 로컬 `work` 브랜치를 허용하되 원격 `work`로 푸시하지 않는다.
- 푸시는 사용자의 명시적 승인 후 기존 원격 `main`으로만 한다. 먼저 원격 변경과 빌드·테스트 결과를 확인한다. 강제 푸시와 이전 저장소의 Git 이력 재유입을 금지한다. 버전 태그 생성과 릴리즈 생성·배포는 사용자가 요청한 범위에서만 수행한다.

## 커밋 계정 확인

- 작업 시작 전 GitHub 인증 계정이 `u987412365`인지 확인한다. 다르면 원격 작업을 중단하고 사용자에게 보고한다.
- 새 환경이거나 작성자 정보가 다르면 이 저장소의 로컬 Git 설정(`git config --local`)에만 `user.name=u987412365`, `user.email=369988368+u987412365@users.noreply.github.com`을 지정한다. 시스템 및 전역 Git 설정을 임의로 변경하지 않는다.
- 커밋 메시지에 `Co-authored-by`를 임의로 추가하지 않는다. 실명과 개인 이메일을 노출하지 않는다.
- 커밋 직전에 `git var GIT_AUTHOR_IDENT`와 `git var GIT_COMMITTER_IDENT`에서 두 신원이 모두 위 값과 일치하는지 확인한다. 다르면 설정과 환경 변수의 우선순위를 확인하고 로컬 설정만으로 해결되지 않으면 커밋을 중단하고 보고한다. 푸시 전에는 새 커밋의 실제 작성자와 커미터를 다시 검증한다.

## 구조와 코드

- C# / .NET 10 안정판을 사용한다. App은 WPF와 CommunityToolkit.Mvvm으로 화면과 상태를 분리한다. 한국어 UI와 개발 문서를 유지한다.
- App → Core, Contracts / Service → Network, Contracts / Network → Core 방향을 유지한다. Worker가 엔진 수명 주기를 소유한다. Core와 Contracts는 Windows API에 의존하지 않는다. Contracts는 통신 데이터만 다룬다. 순환 참조와 UI의 엔진 직접 호출을 금지한다.
- .editorconfig에 맞춰 UTF-8, C# 공백 4칸, 파일 범위 네임스페이스를 쓴다. 공개 멤버는 PascalCase, 지역 변수와 매개변수는 camelCase로 작성한다. nullable과 암시적 using을 유지하고 공통 버전은 Directory.Build.props에서 수정한다.
- 장시간 작업에는 CancellationToken을 전달하고 종료 시 자원을 해제한다. 실제 용도가 생길 때만 패키지와 추상화를 추가한다. 변경한 동작과 경계 조건을 xUnit으로 검증한다.

## 네트워크 안전과 공개 저장소

모니터링과 제어를 분리한다. 확인된 프로그램의 다중 연결을 합산하고 식별이 불명확하면 제한하지 않는다. svchost.exe 전체를 제한하지 않는다. 대기열과 메모리에 상한을 두고 오류와 강제 종료 시 정상 통신 복구를 최우선으로 검증한다.

통신 내용과 개인정보 수집을 최소화한다. 토큰, 인증정보, 인증서, 개인 계정명, 로컬 절대 경로를 코드·문서·로그·테스트 자료에 포함하지 않는다. 외부 라이브러리의 라이선스와 재배포 조건을 확인한다. 업데이트는 전자서명과 무결성 검증을 모두 통과한 경우에만 적용한다.

## 검증과 인계

```powershell
dotnet restore SpeedGate.slnx
dotnet build SpeedGate.slnx -c Release --no-restore
dotnet test SpeedGate.slnx -c Release --no-build
git diff --check
```

Linux 크로스 빌드, Windows 로컬 실행, GitHub Actions 실행을 구분한다. [테스트 절차](docs/TESTING.md)에 따라 PASS, FAIL, NOT TESTED, BLOCKED를 기록한다. 실제 변경이 있으면 완료 전에 PROGRESS.md와 CHANGELOG.md의 Unreleased를 갱신하고 관련 설명과 명령도 맞춘다. 최종 Git 상태와 신규 파일을 확인한다.

한국어 완료 보고에는 작업 요약, 주요 파일과 구조, 기술 버전, 구현 기능, 빌드 결과, 테스트 개수, CI 상태, 문서 변경, 문제와 조치, Windows 확인 항목, PowerShell 명령, 다음 권장 작업을 포함한다.
