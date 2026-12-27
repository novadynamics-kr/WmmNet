# WmmNet

NOAA NCEI World Magnetic Model (WMM2025, 2025.0–2030.0) 기준의 **순수 C# 지구자기장 계산 라이브러리**입니다.

외부 네이티브 DLL/SO나 P/Invoke 없이 단일 배포가 가능하며, [.NET 10](https://dotnet.microsoft.com/) (x64 / AnyCPU)에서 동작합니다.

## 주요 기능

- `WMM.COF` 계수 파일 파서 및 계수 시간 보간 (`g`, `h` 섹터 절변/secular variation 반영)
- WGS84 측지좌표 → 지심좌표 변환 및 고도/수심 통합 처리 (`h_km = (altitudeMeters - depthMeters) / 1000.0`)
- 슈미트 준정규화(Schmidt semi-normalized) 르장드르 다항식 기반 구면조화전개 계산
- 지구자기장 성분 `X` (North), `Y` (East), `Z` (Vertical/Down) 산출 — 단위 `nT`
- 보조 성분 `H`, `F`, `I`, `D` 산출
- NCEI 공식 테스트 값 기반 MSTest 검증 스위트

## 참조 문서

- [NCEI WMM2025 공식 테스트 값](https://www.ncei.noaa.gov/sites/default/files/2025-02/WMM2025testvalues.pdf)
- 계수 파일: [`wmm/WMM.COF`](./wmm/WMM.COF)
- 개발 계획서: [`docs/01_plan/DEVELOPMENT_PLAN.md`](./docs/01_plan/DEVELOPMENT_PLAN.md)

## 개발 환경

- Windows 11 이상
- .NET 10 이상

## License

이 프로젝트는 [MIT 라이선스](./LICENSE) 하에 배포됩니다.