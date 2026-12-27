namespace WmmNet.Tests;

// CA1812 억제: MSTest는 리플렉션으로 테스트 클래스를 인스턴스화하므로
// '인스턴스화되지 않은 내부 클래스' 경고는 정적 분석 오탐지이다.
#pragma warning disable CA1812

/// <summary>
/// NCEI NOAA 공식 WMM2025 테스트 값(https://www.ncei.noaa.gov/sites/default/files/2025-02/WMM2025testvalues.pdf)
/// 기반 검증 스위트.
/// </summary>
/// <remarks>
/// 원본 TXT 규격: 열 — Date, Height(km above WGS84), Geodetic Latitude, Longitude,
/// X, Y, Z, H, F(nT), Inclination, Declination, Grid Variation(deg), 이후 연도당 변화율.
/// 테스트 값은 소수점 double 연산 기준으로 제공되며, 각 성분별 허용 오차는
/// 아래 테스트 상수에 명시한다.
/// </remarks>
[TestClass]
internal sealed class Wmm2025OfficialTestValuesTests
{
    private static readonly WmmModel Model = WmmModel.LoadDefault();

    // 허용 오차: 성분값 0.1 nT(문서: 단정밀도 시 0.1 nT 차이 가능), 각도 0.05도,
    // 변화율 0.1 nT/yr·0.05도/yr (문서 표기 정밀도 + 계산 반올림 여유)
    private const double NtTolerance = 0.15;
    private const double DegTolerance = 0.06;
    private const double RateNtTolerance = 0.15;
    private const double RateDegTolerance = 0.06;

    private readonly record struct Case(
        double Year, double AltitudeKm, double Latitude, double Longitude,
        double X, double Y, double Z, double H, double F, double I, double D, double GridVariation,
        double XDot, double YDot, double ZDot, double HDot, double FDot, double Idot, double Ddot)
    {
        public string Label => $"year={Year}, alt={AltitudeKm}km, lat={Latitude}, lon={Longitude}";
    }

    // NCEI WMM2025_TEST_VALUES.txt 전체 12개 지점
    private static readonly Case[] Cases =
    [
        new(2025.0,   0.0,  80.0,    0.0,  6521.6,   145.9,  54791.5,  6523.2,  55178.5,  83.21,  1.28,   1.28,
            -8.3,  59.5,  31.1,  -7.0,  30.1,  0.01,  0.52),
        new(2025.0,   0.0,   0.0,  120.0, 39677.8, -109.6, -10580.2, 39677.9, 41064.3, -14.93, -0.16, double.NaN,
            9.5, -23.1,  79.4,   9.6, -11.2,  0.11, -0.03),
        new(2025.0,   0.0, -80.0,  240.0,  6117.5, 15751.9, -52022.5, 16898.1, 54698.2, -72.00, 68.78, -51.22,
            33.3,  -8.6,  95.5,   4.0, -89.6,  0.03, -0.12),
        new(2025.0, 100.0,  80.0,    0.0,  6216.0,   92.4,  52598.8,  6216.7,  52964.9,  83.26,  0.85,   0.85,
            -7.7,  56.5,  28.7,  -6.9,  27.6,  0.01,  0.52),
        new(2025.0, 100.0,   0.0,  120.0, 37688.6, -96.2, -10152.1, 37688.7, 39032.1, -15.08, -0.15, double.NaN,
            9.2, -21.0,  72.9,   9.2, -10.0,  0.11, -0.03),
        new(2025.0, 100.0, -80.0,  240.0,  5907.6, 14780.3, -49540.7, 15917.1, 52035.0, -72.19, 68.21, -51.79,
            30.6,  -8.0,  89.2,   3.9, -83.8,  0.03, -0.11),
        new(2027.5,   0.0,  80.0,    0.0,  6500.8,  294.5,  54869.4,  6507.5,  55253.9,  83.24,  2.59,   2.59,
            -8.3,  59.5,  31.1,  -5.6,  30.3,  0.01,  0.53),
        new(2027.5,   0.0,   0.0,  120.0, 39701.6, -167.4, -10381.8, 39702.0, 41036.9, -14.65, -0.24, double.NaN,
            9.5, -23.1,  79.4,   9.6, -10.7,  0.11, -0.03),
        new(2027.5,   0.0, -80.0,  240.0,  6200.7, 15730.3, -51783.7, 16908.3, 54474.2, -71.92, 68.49, -51.51,
            33.3,  -8.6,  95.5,   4.2, -89.5,  0.04, -0.12),
        new(2027.5, 100.0,  80.0,    0.0,  6196.7,  233.8,  52670.5,  6201.1,  53034.3,  83.29,  2.16,   2.16,
            -7.7,  56.5,  28.7,  -5.6,  27.8,  0.01,  0.52),
        new(2027.5, 100.0,   0.0,  120.0, 37711.5, -148.7, -9969.8, 37711.8, 39007.4, -14.81, -0.23, double.NaN,
            9.2, -21.0,  72.9,   9.3,  -9.7,  0.11, -0.03),
        new(2027.5, 100.0, -80.0,  240.0,  5984.0, 14760.1, -49317.7, 15927.0, 51825.7, -72.10, 67.93, -52.07,
            30.6,  -8.0,  89.2,   4.0, -83.7,  0.03, -0.11),
    ];

    /// <inheritdoc/>
    [TestMethod]
    public void NceiOfficialTestValues_FieldComponents_Match()
    {
        foreach (Case c in Cases)
        {
            var result = Model.EvaluateWithSecularVariation(c.Latitude, c.Longitude, c.AltitudeKm * 1000.0, c.Year);
            var f = result.Field;

            Assert.AreEqual(c.X, f.X, NtTolerance, $"X 불일치 [{c.Label}]: 기대 {c.X}, 실제 {f.X}");
            Assert.AreEqual(c.Y, f.Y, NtTolerance, $"Y 불일치 [{c.Label}]: 기대 {c.Y}, 실제 {f.Y}");
            Assert.AreEqual(c.Z, f.Z, NtTolerance, $"Z 불일치 [{c.Label}]: 기대 {c.Z}, 실제 {f.Z}");
            Assert.AreEqual(c.H, f.H, NtTolerance, $"H 불일치 [{c.Label}]: 기대 {c.H}, 실제 {f.H}");
            Assert.AreEqual(c.F, f.F, NtTolerance, $"F 불일치 [{c.Label}]: 기대 {c.F}, 실제 {f.F}");
            Assert.AreEqual(c.I, f.I, DegTolerance, $"I 불일치 [{c.Label}]: 기대 {c.I}, 실제 {f.I}");
            Assert.AreEqual(c.D, f.D, DegTolerance, $"D 불일치 [{c.Label}]: 기대 {c.D}, 실제 {f.D}");

            if (double.IsNaN(c.GridVariation))
            {
                Assert.IsTrue(double.IsNaN(f.GridVariation), $"GridVariation NaN 아님 [{c.Label}]: 실제 {f.GridVariation}");
            }
            else
            {
                Assert.AreEqual(c.GridVariation, f.GridVariation, DegTolerance, $"GridVariation 불일치 [{c.Label}]");
            }
        }
    }

    /// <inheritdoc/>
    [TestMethod]
    public void NceiOfficialTestValues_SecularVariation_Match()
    {
        foreach (Case c in Cases)
        {
            var result = Model.EvaluateWithSecularVariation(c.Latitude, c.Longitude, c.AltitudeKm * 1000.0, c.Year);
            var s = result.SecularVariation;

            Assert.AreEqual(c.XDot, s.Xdot, RateNtTolerance, $"Xdot 불일치 [{c.Label}]");
            Assert.AreEqual(c.YDot, s.Ydot, RateNtTolerance, $"Ydot 불일치 [{c.Label}]");
            Assert.AreEqual(c.ZDot, s.Zdot, RateNtTolerance, $"Zdot 불일치 [{c.Label}]");
            Assert.AreEqual(c.HDot, s.Hdot, RateNtTolerance, $"Hdot 불일치 [{c.Label}]");
            Assert.AreEqual(c.FDot, s.Fdot, RateNtTolerance, $"Fdot 불일치 [{c.Label}]");
            Assert.AreEqual(c.Idot, s.Idot, RateDegTolerance, $"Idot 불일치 [{c.Label}]");
            Assert.AreEqual(c.Ddot, s.Ddot, RateDegTolerance, $"Ddot 불일치 [{c.Label}]");
        }
    }
}

#pragma warning restore CA1812