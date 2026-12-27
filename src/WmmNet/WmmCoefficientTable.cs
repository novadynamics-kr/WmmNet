namespace WmmNet;

/// <summary>
/// WMM.COF 계수 파일에서 로드한 구면조화 계수 테이블입니다.
/// </summary>
/// <remarks>
/// 슈미트 준정규화(Schmidt semi-normalized) 계수를 NOAA geomag 알고리즘이 사용하는
/// 비정규화(unnormalized) 르장드르 전개와 호환되도록 변환하여 보관합니다.
/// 테이블은 로드 후 변경할 수 없으며(immutable), 여러 스레드에서 동시에 읽을 수 있습니다.
/// </remarks>
public sealed class WmmCoefficientTable
{
    internal const int MaxDegreeCount = 12;

    /// <summary>계수 모델의 기준 연도(epoch, decimal year).</summary>
    public double Epoch { get; }

    /// <summary>계수 모델 이름(예: WMM-2025).</summary>
    public string ModelName { get; }

    /// <summary>계수 파일의 릴리스 일자(예: 11/13/2024). 파일에 없으면 null.</summary>
    public string? ReleaseDate { get; }

    /// <summary>최대 차수(max degree).</summary>
    public static int MaxDegree => MaxDegreeCount;

    // 비정규화 계수(가변 배열), 인덱스 [n][m] (n: 차수, m: 차수). 0행/0열은 미사용.
    internal readonly double[][] G;
    internal readonly double[][] H;
    internal readonly double[][] GDot;
    internal readonly double[][] HDot;

    private WmmCoefficientTable(double epoch, string modelName, string? releaseDate,
        double[][] g, double[][] h, double[][] gDot, double[][] hDot)
    {
        Epoch = epoch;
        ModelName = modelName;
        ReleaseDate = releaseDate;
        G = g;
        H = h;
        GDot = gDot;
        HDot = hDot;
    }

    /// <summary>COF 형식 텍스트에서 계수 테이블을 파싱합니다.</summary>
    /// <param name="text">WMM.COF 파일 전체 내용.</param>
    /// <returns>파싱 및 정규화 변환이 완료된 불변 계수 테이블.</returns>
    /// <exception cref="FormatException">헤더가 없거나 계수 행 형식이 잘못된 경우.</exception>
    /// <exception cref="InvalidDataException">계수 누락(90개 필요) 또는 범위 위반(n·m)인 경우.</exception>
    public static WmmCoefficientTable Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var lines = text.Split('\n');
        int index = 0;

        // 헤더 행: "<epoch> <modelName> [<releaseDate>]"
        while (index < lines.Length && string.IsNullOrWhiteSpace(lines[index]))
        {
            index++;
        }

        if (index >= lines.Length)
        {
            throw new FormatException("COF 파일에 헤더 행이 없습니다.");
        }

        var header = lines[index].Trim();
        var headerTokens = header.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (headerTokens.Length < 2 ||
            !double.TryParse(headerTokens[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double epoch))
        {
            throw new FormatException($"COF 헤더를 해석할 수 없습니다: '{header}'");
        }

        string modelName = headerTokens[1];
        string? releaseDate = headerTokens.Length >= 3 ? headerTokens[2] : null;
        index++;

        double[][] gRaw = CreateJagged<double>(MaxDegreeCount + 1);
        double[][] hRaw = CreateJagged<double>(MaxDegreeCount + 1);
        double[][] gDotRaw = CreateJagged<double>(MaxDegreeCount + 1);
        double[][] hDotRaw = CreateJagged<double>(MaxDegreeCount + 1);
        bool[][] seen = CreateJagged<bool>(MaxDegreeCount + 1);
        int count = 0;

        while (index < lines.Length)
        {
            string line = lines[index].Trim();
            index++;

            if (line.Length == 0)
            {
                continue;
            }

            // 종료 표시 행(9999...)을 만나면 파싱 종료
            if (line.StartsWith("9999", StringComparison.Ordinal))
            {
                break;
            }

            var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 6)
            {
                throw new FormatException($"계수 행 형식이 잘못되었습니다(행 {index}): '{line}'");
            }

            if (!int.TryParse(tokens[0], out int n) || !int.TryParse(tokens[1], out int m))
            {
                throw new FormatException($"계수 행의 n·m이 정수가 아닙니다(행 {index}): '{line}'");
            }

            if (n < 1 || n > MaxDegreeCount || m < 0 || m > n)
            {
                throw new InvalidDataException($"계수 행의 범위 위반(행 {index}): n={n}, m={m}");
            }

            if (!double.TryParse(tokens[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double gv) ||
                !double.TryParse(tokens[3], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double hv) ||
                !double.TryParse(tokens[4], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double gdv) ||
                !double.TryParse(tokens[5], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double hdv))
            {
                throw new FormatException($"계수 행 숫자 해석 실패(행 {index}): '{line}'");
            }

            if (seen[n][m])
            {
                throw new InvalidDataException($"중복 계수(행 {index}): n={n}, m={m}");
            }

            seen[n][m] = true;
            gRaw[n][m] = gv;
            hRaw[n][m] = hv;
            gDotRaw[n][m] = gdv;
            hDotRaw[n][m] = hdv;
            count++;
        }

        // n=1..N, m=0..n 인 계수 행 총 개수: Σ(n+1) = N(N+1)/2 + N
        int expected = MaxDegreeCount * (MaxDegreeCount + 1) / 2 + MaxDegreeCount; // 90
        if (count != expected)
        {
            throw new InvalidDataException($"계수 누락: {expected}개 필요하지만 {count}개 발견.");
        }

        // NOAA geomag.c S4 단계와 동일한 Schmidt 정규화 → 비정규화 변환
        var g = CreateJagged<double>(MaxDegreeCount + 1);
        var h = CreateJagged<double>(MaxDegreeCount + 1);
        var gDot = CreateJagged<double>(MaxDegreeCount + 1);
        var hDot = CreateJagged<double>(MaxDegreeCount + 1);

        double s0 = 1.0; // m=0 배율: (2n-1)!!/n!
        for (int n = 1; n <= MaxDegreeCount; n++)
        {
            s0 *= (2.0 * n - 1.0) / n;

            double s = s0;
            int j = 2;
            for (int m = 1; m <= n; m++)
            {
                double flnmj = (n - m + 1.0) * j / (n + m);
                s *= Math.Sqrt(flnmj);
                j = 1;

                g[n][m] = s * gRaw[n][m];
                h[n][m] = s * hRaw[n][m];
                gDot[n][m] = s * gDotRaw[n][m];
                hDot[n][m] = s * hDotRaw[n][m];
            }

            g[n][0] = s0 * gRaw[n][0];
            h[n][0] = 0.0;
            gDot[n][0] = s0 * gDotRaw[n][0];
            hDot[n][0] = 0.0;
        }

        return new WmmCoefficientTable(epoch, modelName, releaseDate, g, h, gDot, hDot);
    }

    /// <summary>정사각 가변 배열(size×size)을 생성합니다.</summary>
    /// <typeparam name="T">요소 형식.</typeparam>
    /// <param name="size">외부·내부 차수 크기.</param>
    /// <returns>초기화된 가변 배열.</returns>
    private static T[][] CreateJagged<T>(int size) where T : new()
    {
        var outer = new T[size][];
        for (int i = 0; i < size; i++)
        {
            outer[i] = new T[size];
        }

        return outer;
    }

    /// <summary>파일 경로에서 계수 테이블을 로드합니다.</summary>
    /// <param name="path">WMM.COF 파일 경로.</param>
    /// <returns>로드된 계수 테이블.</returns>
    /// <exception cref="FileNotFoundException">파일이 없는 경우.</exception>
    public static WmmCoefficientTable LoadFromFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("WMM.COF 파일을 찾을 수 없습니다.", path);
        }

        return Parse(File.ReadAllText(path));
    }
}