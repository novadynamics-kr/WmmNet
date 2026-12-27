using System.Globalization;

namespace WmmNet;

/// <summary>
/// NOAA NCEI World Magnetic Model(WMM) 계산기입니다.
/// </summary>
/// <remarks>
/// 외부 네이티브 의존성 없이 순수 C#으로 동작하며, WMM.COF 계수 파일을
/// 임베디드 리소스 또는 파일 경로에서 로드할 수 있다. 계수 테이블은 불변이므로
/// 인스턴스는 여러 스레드에서 동시에 사용할 수 있다.
/// </remarks>
public sealed class WmmModel
{
    private readonly WmmCoefficientTable _table;
    private readonly GeomagneticEvaluator _evaluator;

    private WmmModel(WmmCoefficientTable table)
    {
        _table = table;
        _evaluator = new GeomagneticEvaluator(table.G, table.H, table.GDot, table.HDot);
    }

    /// <summary>라이브러리 리소스에 내장된 WMM.COF로 모델을 로드합니다.</summary>
    /// <returns>로드된 WMM 모델.</returns>
    public static WmmModel LoadDefault()
    {
        var assembly = typeof(WmmModel).Assembly;
        var stream = assembly.GetManifestResourceStream("WmmNet/WMM.COF")
            ?? throw new InvalidOperationException("내장된 WMM.COF 리소스를 찾을 수 없습니다.");

        using var reader = new StreamReader(stream);
        return new WmmModel(WmmCoefficientTable.Parse(reader.ReadToEnd()));
    }

    /// <summary>파일 경로부터 모델을 로드합니다.</summary>
    /// <param name="path">WMM.COF 파일 경로.</param>
    /// <returns>로드된 WMM 모델.</returns>
    /// <exception cref="FileNotFoundException">파일이 없는 경우.</exception>
    public static WmmModel LoadFromFile(string path)
    {
        return new WmmModel(WmmCoefficientTable.LoadFromFile(path));
    }

    /// <summary>계수 모델의 기준 연도(epoch, decimal year).</summary>
    public double Epoch => _table.Epoch;

    /// <summary>계수 모델 이름(예: WMM-2025).</summary>
    public string ModelName => _table.ModelName;

    /// <summary>계수 파일의 릴리스 일자(예: 11/13/2024).</summary>
    public string? ReleaseDate => _table.ReleaseDate;

    /// <summary>최대 차수(12). 계수 형식 상수이므로 static이다.</summary>
    public static int MaxDegree => WmmCoefficientTable.MaxDegree;

    /// <summary>
    /// 지정된 위치·시점의 지구자기장을 계산합니다.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도). 북위 양수, 남위 음수.</param>
    /// <param name="longitudeDegrees">경도(도). 동경 양수, 서경 음수. 범위 밖 값은 -180~180으로 정규화된다.</param>
    /// <param name="altitudeMeters">WGS84 타원면 기준 고도(m).</param>
    /// <param name="decimalYear">UTC 기준 연도 소수점. 에폭부터 5년간 유효하다.</param>
    /// <param name="geoidHeightMeters">
    /// 선택적 지오이드 높이(m). 지정하면 <paramref name="altitudeMeters"/>를 지오이드 기준(수평) 고도로 간주하고
    /// 타원면 고도로 환산에 반영한다(타원면 고도 = 수평 고도 + 지오이드 높이). 내장 래스터는 없으므로
    /// 외부에서 값을 주입하는 방식이다.
    /// </param>
    /// <returns>자기장 성분 X, Y, Z(nT)와 보조 성분 H, F(nT), I, D(도), 격자 방위각.</returns>
    /// <exception cref="ArgumentOutOfRangeException">위도 범위 위반 또는 계산 연도가 모델 유효기간 밖인 경우.</exception>
    public GeomagneticFieldValues Evaluate(double latitudeDegrees, double longitudeDegrees,
        double altitudeMeters, double decimalYear, double? geoidHeightMeters = null)
    {
        return EvaluateInternal(latitudeDegrees, longitudeDegrees, altitudeMeters, 0.0,
            decimalYear, geoidHeightMeters, withSecular: false).Field;
    }

    /// <summary>
    /// 고도와 수심을 함께 반영한 지구자기장을 계산합니다.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도).</param>
    /// <param name="longitudeDegrees">경도(도).</param>
    /// <param name="altitudeMeters">고도(m).</param>
    /// <param name="depthMeters">수심(m). 양수 입력 시 고도에서 차감된다.</param>
    /// <param name="decimalYear">UTC 기준 연도 소수점.</param>
    /// <param name="geoidHeightMeters">선택적 지오이드 높이(m).</param>
    /// <returns>자기장 성분과 보조 성분.</returns>
    /// <remarks>고도 정규식: h_km = (altitudeMeters - depthMeters) / 1000.0</remarks>
    public GeomagneticFieldValues EvaluateWithDepth(double latitudeDegrees, double longitudeDegrees,
        double altitudeMeters, double depthMeters, double decimalYear, double? geoidHeightMeters = null)
    {
        return EvaluateInternal(latitudeDegrees, longitudeDegrees, altitudeMeters, depthMeters,
            decimalYear, geoidHeightMeters, withSecular: false).Field;
    }

    /// <summary>
    /// 지구자기장과 연도당 시간 변화율(secular variation)을 함께 계산합니다.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도).</param>
    /// <param name="longitudeDegrees">경도(도).</param>
    /// <param name="altitudeMeters">WGS84 타원면 기준 고도(m).</param>
    /// <param name="decimalYear">UTC 기준 연도 소수점.</param>
    /// <param name="geoidHeightMeters">선택적 지오이드 높이(m).</param>
    /// <returns>자기장 성분과 Xdot, Ydot, Zdot, Hdot, Fdot, Idot, Ddot.</returns>
    public GeomagneticFieldResult EvaluateWithSecularVariation(double latitudeDegrees, double longitudeDegrees,
        double altitudeMeters, double decimalYear, double? geoidHeightMeters = null)
    {
        return EvaluateInternal(latitudeDegrees, longitudeDegrees, altitudeMeters, 0.0,
            decimalYear, geoidHeightMeters, withSecular: true);
    }

    /// <summary>
    /// 고도·수심 반영 및 시간 변화율 동시 계산.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도).</param>
    /// <param name="longitudeDegrees">경도(도).</param>
    /// <param name="altitudeMeters">고도(m).</param>
    /// <param name="depthMeters">수심(m).</param>
    /// <param name="decimalYear">UTC 기준 연도 소수점.</param>
    /// <param name="geoidHeightMeters">선택적 지오이드 높이(m).</param>
    /// <returns>자기장 성분과 시간 변화율.</returns>
    public GeomagneticFieldResult EvaluateWithDepthAndSecularVariation(double latitudeDegrees, double longitudeDegrees,
        double altitudeMeters, double depthMeters, double decimalYear, double? geoidHeightMeters = null)
    {
        return EvaluateInternal(latitudeDegrees, longitudeDegrees, altitudeMeters, depthMeters,
            decimalYear, geoidHeightMeters, withSecular: true);
    }

    /// <summary>
    /// UTC 시각을 연도 소수점으로 변환합니다. (1월 1일 00시 = 정수 연도)
    /// </summary>
    /// <param name="utc">변환할 UTC 시각.</param>
    /// <returns>연도 소수점(예: 2027-07-02T12:00:00Z → 2027.5).</returns>
    public static double ToDecimalYear(DateTimeOffset utc)
    {
        int year = utc.Year;
        DateTimeOffset yearStart = new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);
        DateTimeOffset yearEnd = new(year + 1, 1, 1, 0, 0, 0, TimeSpan.Zero);
        double span = (yearEnd - yearStart).TotalSeconds;
        return year + (utc - yearStart).TotalSeconds / span;
    }

    private GeomagneticFieldResult EvaluateInternal(double latitudeDegrees, double longitudeDegrees,
        double altitudeMeters, double depthMeters, double decimalYear,
        double? geoidHeightMeters, bool withSecular)
    {
        if (double.IsNaN(latitudeDegrees) || latitudeDegrees < -90.0 || latitudeDegrees > 90.0)
        {
            throw new ArgumentOutOfRangeException(nameof(latitudeDegrees),
                "측지 위도는 -90도에서 90도 사이여야 합니다.");
        }

        if (double.IsNaN(decimalYear) || decimalYear < _table.Epoch || decimalYear > _table.Epoch + 5.0)
        {
            throw new ArgumentOutOfRangeException(nameof(decimalYear),
                $"계산 연도는 모델 유효기간({_table.Epoch:0.0} ~ {_table.Epoch + 5.0:0.0}) 안이어야 합니다.");
        }

        double longitude = NormalizeLongitude(longitudeDegrees);
        double altitudeKm = (altitudeMeters - depthMeters + (geoidHeightMeters ?? 0.0)) / 1000.0;
        double dt = decimalYear - _table.Epoch;

        var values = _evaluator.Compute(latitudeDegrees, longitude, altitudeKm, dt, derivative: false);
        double gridVariation = ComputeGridVariation(values.DeclinationDeg, latitudeDegrees, longitude);

        var field = new GeomagneticFieldValues(
            values.Bx, values.By, values.Bz, values.Bh, values.F,
            values.InclinationDeg, values.DeclinationDeg, gridVariation);

        if (!withSecular)
        {
            return new GeomagneticFieldResult(field, default);
        }

        // 절변 계수로 계산한 미분값 (계수가 t에 선형이므로 X·Y·Z 미분은 정확값)
        var derivative = _evaluator.Compute(latitudeDegrees, longitude, altitudeKm, 0.0, derivative: true);

        double xDot = derivative.Bx;
        double yDot = derivative.By;
        double zDot = derivative.Bz;
        double hDot = values.Bh == 0.0 ? double.NaN : (values.Bx * xDot + values.By * yDot) / values.Bh;
        double fDot = values.F == 0.0 ? double.NaN : (values.Bh * hDot + values.Bz * zDot) / values.F;
        double dDot = (values.Bx * values.Bx + values.By * values.By) == 0.0
            ? double.NaN
            : (values.Bx * yDot - values.By * xDot) / (values.Bx * values.Bx + values.By * values.By) / Dtr;
        double iDot = (values.Bh * values.Bh + values.Bz * values.Bz) == 0.0
            ? double.NaN
            : (values.Bh * zDot - values.Bz * hDot) / (values.Bh * values.Bh + values.Bz * values.Bz) / Dtr;

        return new GeomagneticFieldResult(field, new SecularVariationValues(xDot, yDot, zDot, hDot, fDot, iDot, dDot));
    }

    private const double Dtr = Math.PI / 180.0;

    private static double NormalizeLongitude(double longitudeDegrees)
    {
        double x = longitudeDegrees % 360.0;
        if (x > 180.0)
        {
            x -= 360.0;
        }
        else if (x <= -180.0)
        {
            x += 360.0;
        }
        return x;
    }

    /// <summary>
    /// 북극·남극(측지 위도 |55도| 이상) 영역의 UPS 격자 방위각을 계산한다.
    /// 그 외 영역은 NaN을 반환한다. (NCEI 테스트 값 규격)
    /// </summary>
    private static double ComputeGridVariation(double declinationDegrees, double latitude, double longitude)
    {
        if (Math.Abs(latitude) < 55.0)
        {
            return double.NaN;
        }

        double gv;
        if (latitude > 0.0 && longitude >= 0.0)
        {
            gv = declinationDegrees - longitude;
        }
        else if (latitude > 0.0)
        {
            gv = declinationDegrees + Math.Abs(longitude);
        }
        else if (longitude >= 0.0)
        {
            gv = declinationDegrees + longitude;
        }
        else
        {
            gv = declinationDegrees - Math.Abs(longitude);
        }

        if (gv > 180.0)
        {
            gv -= 360.0;
        }
        else if (gv < -180.0)
        {
            gv += 360.0;
        }
        return gv;
    }
}