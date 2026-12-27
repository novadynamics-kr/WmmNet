# 코딩 규칙 (Coding Conventions)

C#/.NET 소스 코드 작성 시 아래 규칙을 준수한다.

## 1. 일반 원칙

- 대상 프레임워크는 .NET 10이며, Nullable reference types를 활성화한다 (`<Nullable>enable</Nullable>`).
- 외부 네이티브 의존성(P/Invoke, `DllImport`) 없이 단일 배포를 유지한다. (개발 계획서 Non-Goals 참조)
- 공개 API는 불변(immutable)을 지향하고, 스레드 안전성이 필요한 상태는 읽기 전용으로 설계한다.
- 계산 경로에서 Zero-allocation을 지향한다. (내부 버퍼 재사용, `Span<T>` 활용)

## 2. 명명 규칙

| 대상 | 규칙 | 예시 |
|------|------|------|
| 타입, 메서드, 프로퍼티 | PascalCase | `GeomagneticField`, `ComputeField()` |
| 지역 변수, 파라미터 | camelCase | `decimalYear`, `altitudeMeters` |
| private 필드 | `_camelCase` | `_coefficients` |
| 상수 | PascalCase | `EarthRadiusKm` |
| 인터페이스 | `I` 접두사 | `ICoefficientTable` |
| 메서드/클래스 명명 규칙은 한 프로젝트 내에서 일관되게 유지 |

## 3. 코드 스타일

- 들여쓰기는 4spaces, 한 줄은 120자를 초과하지 않는다.
- 중괄호는 K&R 스타일(열린 중괄호를 줄 끝)을 사용하며, 한 줄문도 중괄호를 생략하지 않는다.
- `var`는 타입이 명백할 때 사용하고, 반환 타입 없는 생성자 스타일은 금지한다.
- 매직 넘버는 명명된 상수로 분리한다. (예: 지름·반지름, 단위 환산계수)
- using 디렉티브는 파일 상단 정렬, `System` 그룹 우선 정렬을 유지한다.

## 4. XML 문서 주석 (필수)

**모든 공개(public/protected) 타입과 멤버는 C# 표준 XML 문서 주석(`///`) 방식을 준수한다.**

```csharp
/// <summary>
/// WMM2025 계수 테이블을 로드하고 시간 보간 계수를 초기화한다.
/// </summary>
/// <param name="decimalYear">UTC 기준 연도 소수점 (예: 2025.5).</param>
/// <param name="altitudeMeters">천부 고도(m). 수심 입력 시 음수 사용 가능.</param>
/// <param name="depthMeters">수심(m). 고도와 함께 전달 시 정규화에 반영된다.</param>
/// <returns>계산된 지구자기장 성분(X, Y, Z, nT).</returns>
/// <exception cref="ArgumentOutOfRangeException">decimalYear가 2025.0~2030.0 범위를 벗어난 경우.</exception>
/// <remarks>
/// 슈미트 준정규화 르장드르 다항식 기반 구면조화전개를 사용하며,
/// NCEI 공식 WMM2025 테스트 값으로 검증된다.
/// </remarks>
/// <example>
/// <code>
/// var field = WmmEvaluator.Compute(latDeg, lonDeg, altitudeMeters, decimalYear);
/// </code>
/// </example>
```

준수 항목:

- `<summary>`는 한 문장으로 시작하며 마침표로 끝낸다.
- 모든 파라미터는 `<param>`으로, 반환값은 `<returns>`로 문서화한다.
- 던지는 예외는 `<exception cref="...">`로 열거한다.
- 동작상 주의사항(정밀도, 유효기간, 단위)은 `<remarks>`에 기술한다.
- 내부(non-public) 멤버에도 의도가 불명확한 경우 `<summary>`를 작성한다.
- 문서 주석은 코드와 동일 커밋에서 갱신한다. (API 변경 시 주석 갱신 누락 금지)
- 빌드 시 XML 문서 파일 생성을 활성화하고, 누락 경고는 허용하지 않는다.
  ```xml
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  ```

## 5. 예외 처리

- 라이브러리 공개 API에서 예상치 못한 상태는 구체적 예외(`ArgumentOutOfRangeException`, `InvalidOperationException` 등)를 던진다.
- 파싱 실패는 위치 정보(라인 번호)를 포함한 예외 메시지를 사용한다.
- 계산 결과의 유효 범위(위도 ±90°, 경도 -180~180° 등)는 사전 검증한다.

## 6. 테스트 규칙

- 테스트 프레임워크는 MSTest를 사용한다.
- 수치 검증은 NCEI 공식 WMM2025 테스트 값 문서를 기준으로 하며, 허용 오차(nT)를 테스트 케이스에 명시한다.
- 테스트 명명은 `메서드_조건_기대결과` 패턴을 지향한다. (예: `Compute_AtReferencePoint_MatchesNceiValues`)