# WmmNet 개발 계획서

- 작성일: 2026-12-27
- 대상 프레임워크: .NET 10 (x64 / AnyCPU)
- 대상 모델: NOAA NCEI World Magnetic Model (WMM2025, 유효기간 2025.0–2030.0)
- 라이선스: MIT (`LICENSE` 파일 참조)

## 1. 역할 및 목표 (Role & Objective)

과학/해양 소프트웨어 엔지니어링에 특화된 시니어 .NET 개발자 역할로, **외부 네이티브 DLL/SO나 P/Invoke 없이 단일 배포 가능한 순수 C# 지구자기장 계산 라이브러리**를 구현한다.

### 목표 산출물

| # | 산출물 | 내용 |
|---|--------|------|
| 1 | `WMM.COF` 파서 | 계수 파일 로드 및 시간 보간 (`g`, `h` 계수와 섹터 절변/secular variation 반영) |
| 2 | 좌표 변환 | WGS84 측지좌표 → 지심좌표 변환, 고도/수심 통합 처리 |
| 3 | 전개 계산 | 슈미트 준정규화(Schmidt semi-normalized) 르장드르 다항식 기반 구면조화전개 |
| 4 | 자기장 성분 | `X`(North), `Y`(East), `Z`(Vertical/Down) — 단위 `nT` 산출 |
| 5 | 보조 성분 | `H`(수평), `F`(총수평), `I`(경사각), `D`(편각) 산출 |
| 6 | 테스트 | NCEI 공식 테스트 벡터 기반 MSTest 단위 테스트 및 검증 스위트 |

## 2. 범위 (Scope)

### 포함 (In Scope)

- `WMM.COF` 파싱 — 임베디드 리소스 또는 파일 경로 로드, 두 방식 지원
- 연도 소수점(Decimal Year) 변환 — UTC 기준
- 수심 반영 고도 정규화 — `h_km = (altitudeMeters - depthMeters) / 1000.0`
- 스레드 안전성 — 계수 테이블 불변(immutable)/읽기 전용 유지
- Zero-allocation 지향 내부 버퍼 설계
- NCEI NOAA WMM 공식 테스트 값 기반 계산 검증 — 아래 공식 문서의 테스트 위치·성분값을 기준으로 X/Y/Z 및 보조 성분 계산 결과 검증 수행
  - 참고 문서 : `./docs/04_reference/WMM2025testvalues.md`
  - 참고 문서(원문): [WMM2025 test values (NCEI, 2025-02)](https://www.ncei.noaa.gov/sites/default/files/2025-02/WMM2025testvalues.pdf)  

### 제외 (Non-Goals)

- C/C++ P/Invoke, `DllImport`, `NativeLibrary` 연동
- EGM-96/EGM-2008 지오이드 래스터 내장
  - 단, 외부 `geoidHeightMeters` 선택 파라미터 주입 인터페이스는 제공 가능
- 해수 유도/차폐(secular correction 외), 지각 이상(Lithospheric anomaly), 지자기 폭풍 보정

## 3. 참조 자산

- 계수 파일: `./wmm/WMM.COF` (저장소 내 위치, 2025년판)
- NCEI NOA WMM 공식 C 구현 : `./docs/04_reference/geomag.c`
- 개발 환경 규칙: `./docs/03_rules/DEVELOPMENT_ENVIRONMENT.md` (Windows 11+, .NET 10+)
- 코딩 규칙: `./docs/03_rules/CODING_CONVENTIONS.md` (표준 XML 문서 주석 준수)

## 4. 작업 단계 계획

| 단계 | 내용 | 주요 산출물 | 완료 기준 |
|------|------|-------------|-----------|
| 1. 프로젝트 스캐폴딩 | 솔루션·라이브러리·테스트 프로젝트 구성, .NET 10 타깃, 문서 주석 빌드 설정 | `src/`, `tests/`, 프로젝트 파일 | 빌드 성공, `GenerateDocumentationFile` 활성화 확인 |
| 2. WMM.COF 파서 | 계수 파일 로드(임베디드 리소스·파일 경로), 파싱, 불변 계수 테이블, UTC Decimal Year 변환 | 파서 + 계수 모델 | `wmm/WMM.COF` 로드 및 계수·절변 값 파싱 검증 |
| 3. 계수 시간 보간 | 주 계수 + secular variation 보간 계산 | 보간 로직 | 2025.0·2030.0 경계 및 중간 연도 보간값 검증 |
| 4. 좌표 변환 | WGS84 측지 → 지심 좌표 변환, 고도/수심 통합 정규화 | 변환 모듈 | 공식 예시 좌표 변환값 일치, 수심 입력 처리 확인 |
| 5. 구면조화전개 계산 | 슈미트 준정규화 르장드르 다항식, X/Y/Z(nT) 및 H·F·I·D 계산 | 계산 코어 | NCEI 공식 테스트 벡터 전부 통과 (허용 오차 내) |
| 6. 검증 스위트 | NCEI 테스트 값 기반 MSTest 스위트, 경계값·예외 케이스 테스트 | 테스트 프로젝트 | 전체 테스트 통과, NCEI 6개 테스트 위치 검증 |
| 7. 문서화·배포 정리 | XML 문서 주석 completeness 점검, README 최종화, 단일 배포 확인 | 문서·패키징 | 공개 API 전체 주석 작성, 경고 0, 배포 산출물 확인 |

- 각 단계는 로컬 작업 브랜치에서 커밋 후 `main` 병합 규칙을 따른다. (`AGENTS.md` Git 규칙 참조)
- 단계 5–6은 검증 실패 시 단계 2–4로 역추적하며, 허용 오차는 NCEI 문서 기준을 따른다.