namespace WmmNet;

/// <summary>
/// NOAA geomag.c의 CALC 단계를 포팅한 자기장 계산 코어입니다.
/// </summary>
/// <remarks>
/// 슈미트 준정규화 계수를 비정규화 르장드르 다항식 전개와 결합하여
/// 자기장 성분(bx: North, by: East, bz: Down)을 계산한다.
/// 계수 테이블은 불변이므로 인스턴스는 스레드 안전하며,
/// 계산 상태는 호출 스택(stackalloc)에서만 유지된다.
/// </remarks>
internal sealed class GeomagneticEvaluator
{
    private const int MaxDegree = WmmCoefficientTable.MaxDegreeCount;
    private const int Stride = MaxDegree + 1; // 13
    private const double Dtr = Math.PI / 180.0; // deg → rad

    private readonly double[][] _g;
    private readonly double[][] _h;
    private readonly double[][] _gDot;
    private readonly double[][] _hDot;
    private readonly double[][] _k; // k[m][n], NOAA geomag.c와 동일 인덱싱

    public GeomagneticEvaluator(double[][] g, double[][] h, double[][] gDot, double[][] hDot)
    {
        _g = g;
        _h = h;
        _gDot = gDot;
        _hDot = hDot;

        _k = new double[Stride][];
        for (int i = 0; i < Stride; i++)
        {
            _k[i] = new double[Stride];
        }

        for (int n = 1; n <= MaxDegree; n++)
        {
            for (int m = 0; m <= n; m++)
            {
                _k[m][n] = ((double)((n - 1) * (n - 1)) - (double)(m * m)) /
                           ((double)(2 * n - 1) * (double)(2 * n - 3));
            }
        }
        _k[1][1] = 0.0;
    }

    /// <summary>
    /// 한 지점에서 자기장 성분을 계산한다.
    /// </summary>
    /// <param name="latitudeDegrees">측지 위도(도).</param>
    /// <param name="longitudeDegrees">경도(도), -180~180으로 정규화된 값.</param>
    /// <param name="altitudeKm">WGS84 타원면 기준 고도(km).</param>
    /// <param name="dt">계산 연도와 에폭의 차이(year). 미분 모드에서는 0.</param>
    /// <param name="derivative">true이면 계수 대신 절변(secular variation) 계수로 계산하여 시간 미분값을 반환한다.</param>
    /// <returns>bx(North), by(East), bz(Down) nT 및 파생 성분.</returns>
    internal GeomagneticSpherical Compute(double latitudeDegrees, double longitudeDegrees,
        double altitudeKm, double dt, bool derivative)
    {
        Span<double> p = stackalloc double[Stride * Stride];
        Span<double> dp = stackalloc double[Stride * Stride];
        Span<double> sp = stackalloc double[Stride];
        Span<double> cp = stackalloc double[Stride];
        Span<double> pp = stackalloc double[Stride];
        p.Clear();
        dp.Clear();
        sp.Clear();
        cp.Clear();
        pp.Clear();
        p[0] = 1.0;
        pp[0] = 1.0;
        cp[0] = 1.0; // NOAA: cp[0] = 1.0 (m=0 항의 cos(mλ) 인자)

        double rlon = longitudeDegrees * Dtr;
        double rlat = latitudeDegrees * Dtr;
        double srlon = Math.Sin(rlon);
        double crlon = Math.Cos(rlon);
        double srlat = Math.Sin(rlat);
        double crlat = Math.Cos(rlat);
        double srlat2 = srlat * srlat;
        double crlat2 = crlat * crlat;

        sp[1] = srlon;
        cp[1] = crlon;

        // 측지좌표 → 구면좌표 변환 (NOAA geomag.c와 동일)
        GeocentricConverter.Compute(latitudeDegrees, altitudeKm, out double ct, out double st, out double radiusKm);

        // 측지→구면 좌표계 회전 계수 (NOAA geomag.c의 ca, sa)
        double d = Math.Sqrt(GeocentricConverter.A2 * crlat2 + GeocentricConverter.B2 * srlat2);
        double ca = (altitudeKm + d) / radiusKm;
        double sa = GeocentricConverter.C2 * crlat * srlat / (radiusKm * d);

        for (int m = 2; m <= MaxDegree; m++)
        {
            sp[m] = sp[1] * cp[m - 1] + cp[1] * sp[m - 1];
            cp[m] = cp[1] * cp[m - 1] - sp[1] * sp[m - 1];
        }

        double aor = GeocentricConverter.Re / radiusKm;
        double ar = aor * aor;
        double bt = 0.0, bp = 0.0, br = 0.0, bpp = 0.0;

        for (int n = 1; n <= MaxDegree; n++)
        {
            ar *= aor; // (Re/r)^(n+1)

            for (int m = 0; m <= n; m++)
            {
                // 비정규화 수반 르장드르 다항식과 천측각 미분 (재귀식)
                if (n == m)
                {
                    p[n + m * Stride] = st * p[(n - 1) + (m - 1) * Stride];
                    dp[m * Stride + n] = st * dp[(m - 1) * Stride + (m - 1)] + ct * p[(n - 1) + (m - 1) * Stride];
                }
                else if (n == 1 && m == 0)
                {
                    p[n + m * Stride] = ct * p[(n - 1) + m * Stride];
                    dp[m * Stride + n] = ct * dp[m * Stride + (n - 1)] - st * p[(n - 1) + m * Stride];
                }
                else
                {
                    if (m > n - 2)
                    {
                        p[(n - 2) + m * Stride] = 0.0;
                        dp[m * Stride + (n - 2)] = 0.0;
                    }
                    p[n + m * Stride] = ct * p[(n - 1) + m * Stride] - _k[m][n] * p[(n - 2) + m * Stride];
                    dp[m * Stride + n] = ct * dp[m * Stride + (n - 1)]
                                         - st * p[(n - 1) + m * Stride]
                                         - _k[m][n] * dp[m * Stride + (n - 2)];
                }

                // 시간 보간이 적용된 계수 (또는 절변 계수)
                double g = derivative ? _gDot[n][m] : _g[n][m] + dt * _gDot[n][m];
                double h = derivative ? _hDot[n][m] : (m == 0 ? 0.0 : _h[n][m] + dt * _hDot[n][m]);

                double temp1, temp2;
                if (m == 0)
                {
                    temp1 = g * cp[m];
                    temp2 = g * sp[m];
                }
                else
                {
                    temp1 = g * cp[m] + h * sp[m];
                    temp2 = g * sp[m] - h * cp[m];
                }

                double par = ar * p[n + m * Stride];
                bt -= ar * temp1 * dp[m * Stride + n];
                bp += m * temp2 * par;
                br += (n + 1) * temp1 * par;

                // 특수case: 북극/남극 (st == 0)에서 m=1 항의 극한 처리
                if (st == 0.0 && m == 1)
                {
                    if (n == 1)
                    {
                        pp[n] = pp[n - 1];
                    }
                    else
                    {
                        pp[n] = ct * pp[n - 1] - _k[1][n] * pp[n - 2];
                    }
                    double parp = ar * pp[n];
                    bpp += 1.0 * temp2 * parp;
                }
            }
        }

        if (st == 0.0)
        {
            bp = bpp;
        }
        else
        {
            bp /= st;
        }

        // 구면좌표 자기장 성분 → 측지좌표 성분으로 회전
        double bx = -bt * ca - br * sa;
        double by = bp;
        double bz = bt * sa - br * ca;

        double bh = Math.Sqrt((bx * bx) + (by * by));
        double f = Math.Sqrt((bh * bh) + (bz * bz));
        double dec = Math.Atan2(by, bx) / Dtr;
        double dip = Math.Atan2(bz, bh) / Dtr;

        return new GeomagneticSpherical(bx, by, bz, bh, f, dec, dip);
    }
}

/// <summary>
/// 자기장 계산 내부 결과입니다.
/// </summary>
/// <param name="Bx">North 성분(X, nT) 또는 그 시간 미분값.</param>
/// <param name="By">East 성분(Y, nT) 또는 그 시간 미분값.</param>
/// <param name="Bz">Down 성분(Z, nT) 또는 그 시간 미분값.</param>
/// <param name="Bh">수평 성분(H, nT).</param>
/// <param name="F">총 수평 세기(F, nT).</param>
/// <param name="DeclinationDeg">편각 D(도).</param>
/// <param name="InclinationDeg">경사각 I(도).</param>
internal readonly record struct GeomagneticSpherical(
    double Bx, double By, double Bz, double Bh, double F, double DeclinationDeg, double InclinationDeg);