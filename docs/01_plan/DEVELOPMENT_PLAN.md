# WmmNet 개발 계획서

- 작성일: 2026-12-27
- 대상 프레임워크: .NET 10 (x64 / AnyCPU)
- 대상 모델: NOAA NCEI World Magnetic Model (WMM2025, 유효기간 2025.0–2030.0)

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
  - 참고 문서: [WMM2025 test values (NCEI, 2025-02)](https://www.ncei.noaa.gov/sites/default/files/2025-02/WMM2025testvalues.pdf)

### 제외 (Non-Goals)

- C/C++ P/Invoke, `DllImport`, `NativeLibrary` 연동
- EGM-96/EGM-2008 지오이드 래스터 내장
  - 단, 외부 `geoidHeightMeters` 선택 파라미터 주입 인터페이스는 제공 가능
- 해수 유도/차폐(secular correction 외), 지각 이상(Lithospheric anomaly), 지자기 폭풍 보정

## 3. 참조 자산

- 계수 파일: `./wmm/WMM.COF` (저장소 내 위치, 2025년판)
- 개발 환경 규칙: `./docs/03_rules/DEVELOPMENT_ENVIRONMENT.md` (Windows 11+, .NET 10+)
- 검증 기준: NCEI 공식 WMM2025 테스트 값 문서 — https://www.ncei.noaa.gov/sites/default/files/2025-02/WMM2025testvalues.pdf