namespace WmmNet;

/// <summary>
/// WGS84 측지좌표(geodetic)를 지심좌표(geocentric)로 변환하는 내부 알고리즘을 제공하는 정적 클래스입니다.
/// </summary>
/// <remarks>
/// NOAA geomag.c의 변환식을 사용하며, 지심 거리 <c>r</c>(km)과 지심 위도(deg)를 산출합니다.
/// 고도 입력은 WGS84 타원면 기준 고도(km)입니다.
/// </remarks>
public static class GeocentricConverter
{
    // NOAA geomag.c 상수 (km)
    internal const double A = 6378.137;        // WGS84 장반경
    internal const double B = 6356.7523142;    // WGS84 이반경
    internal const double Re = 6371.2;         // 평균 지구 반지름
    internal const double A2 = A * A;
    internal const double B2 = B * B;
    internal const double C2 = A2 - B2;
    internal const double A4 = A2 * A2;
    internal const double C4 = A4 - B2 * B2;

    /// <summary>
    /// 측지좌표와 고도를 지심좌표로 변환합니다.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도). 북위 양수, 남위 음수. -90~+90.</param>
    /// <param name="longitudeDegrees">경도(도). 동경 양수.</param>
    /// <param name="altitudeMeters">WGS84 타원면 기준 고도(m). 수심은 음수로 입력.</param>
    /// <returns>지심 거리(km)와 지심 위도(도).</returns>
    /// <exception cref="ArgumentOutOfRangeException">위도가 범위를 벗어난 경우.</exception>
    public static GeocentricPosition Convert(double latitudeDegrees, double longitudeDegrees, double altitudeMeters)
    {
        if (double.IsNaN(latitudeDegrees) || latitudeDegrees < -90.0 || latitudeDegrees > 90.0)
        {
            throw new ArgumentOutOfRangeException(nameof(latitudeDegrees),
                "측지 위도는 -90도에서 90도 사이여야 합니다.");
        }

        Compute(latitudeDegrees, altitudeMeters / 1000.0, out double ct, out _, out double r);
        double geocentricLatitudeDegrees = Math.Asin(ct) * (180.0 / Math.PI);

        return new GeocentricPosition(r, geocentricLatitudeDegrees, longitudeDegrees);
    }

    /// <summary>
    /// evaluator와 공유하는 내부 변환 핵심. NOAA geomag.c CALC 단계의 측지→구면 변환과 동일하다.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도).</param>
    /// <param name="altitudeKm">타원면 기준 고도(km).</param>
    /// <param name="ct">출력: 지심 위도의 사인(= 구면좌표에서 cos(천측각)).</param>
    /// <param name="st">출력: 지심 위도의 코사인(= sin(천측각)).</param>
    /// <param name="radiusKm">출력: 지심 거리(km).</param>
    internal static void Compute(double latitudeDegrees, double altitudeKm,
        out double ct, out double st, out double radiusKm)
    {
        double rlat = latitudeDegrees * (Math.PI / 180.0);
        double srlat = Math.Sin(rlat);
        double crlat = Math.Cos(rlat);
        double srlat2 = srlat * srlat;
        double crlat2 = crlat * crlat;

        double q = Math.Sqrt(A2 - C2 * srlat2);
        double q1 = altitudeKm * q;
        double q2 = ((q1 + A2) / (q1 + B2)) * ((q1 + A2) / (q1 + B2));

        ct = srlat / Math.Sqrt(q2 * crlat2 + srlat2);
        st = Math.Sqrt(1.0 - ct * ct);

        double r2 = altitudeKm * altitudeKm + 2.0 * q1 + (A4 - C4 * srlat2) / (q * q);
        radiusKm = Math.Sqrt(r2);
    }
}

/// <summary>
/// 지심좌표 변환 결과입니다.
/// </summary>
/// <param name="RadiusKm">지구 중심에서의 거리(km).</param>
/// <param name="GeocentricLatitudeDegrees">지심 위도(도).</param>
/// <param name="LongitudeDegrees">경도(도). 측지경도와 동일.</param>
public readonly record struct GeocentricPosition(double RadiusKm, double GeocentricLatitudeDegrees, double LongitudeDegrees);