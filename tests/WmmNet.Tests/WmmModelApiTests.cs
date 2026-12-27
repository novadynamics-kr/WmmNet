namespace WmmNet.Tests;

// CA1812 억제: MSTest는 리플렉션으로 테스트 클래스를 인스턴스화하므로
// '인스턴스화되지 않은 내부 클래스' 경고는 정적 분석 오탐지이다.
#pragma warning disable CA1812

/// <summary>
/// WmmModel 공개 API의 동작을 검증하는 테스트입니다.
/// </summary>
[TestClass]
internal sealed class WmmModelApiTests
{
    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    /// <inheritdoc/>
    [TestMethod]
    public void LoadDefault_ParsesEmbeddedWmm2025()
    {
        var model = WmmModel.LoadDefault();

        Assert.AreEqual(2025.0, model.Epoch, 1e-9);
        Assert.AreEqual("WMM-2025", model.ModelName);
        Assert.AreEqual("11/13/2024", model.ReleaseDate);
        Assert.AreEqual(12, WmmModel.MaxDegree);
    }

    /// <inheritdoc/>
    [TestMethod]
    public void LoadFromFile_MatchesEmbeddedResult()
    {
        var fromFile = WmmModel.LoadFromFile(Path.Combine(RepoRoot, "wmm", "WMM.COF"));
        var fromResource = WmmModel.LoadDefault();

        var a = fromFile.Evaluate(45.0, 130.0, 0.0, 2025.0);
        var b = fromResource.Evaluate(45.0, 130.0, 0.0, 2025.0);

        Assert.AreEqual(a.X, b.X, 1e-9);
        Assert.AreEqual(a.Y, b.Y, 1e-9);
        Assert.AreEqual(a.Z, b.Z, 1e-9);
    }

    /// <inheritdoc/>
    [TestMethod]
    public void LoadFromFile_InvalidContent_Throws()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"wmm_invalid_{Guid.NewGuid():N}.cof");
        File.WriteAllText(temp, "invalid content");
        try
        {
            Assert.Throws<FormatException>(() => WmmModel.LoadFromFile(temp));
        }
        finally
        {
            File.Delete(temp);
        }
    }

    /// <inheritdoc/>
    [TestMethod]
    public void ToDecimalYear_ConvertsUtcInstant()
    {
        Assert.AreEqual(2025.0, WmmModel.ToDecimalYear(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero)), 1e-9);
        Assert.AreEqual(2027.5, WmmModel.ToDecimalYear(new DateTimeOffset(2027, 7, 2, 12, 0, 0, TimeSpan.Zero)), 1e-9);
    }

    /// <inheritdoc/>
    [TestMethod]
    public void Depth_IsSubtractedFromAltitude()
    {
        var model = WmmModel.LoadDefault();

        var surface = model.Evaluate(80.0, 0.0, 0.0, 2025.0);
        var withDepth = model.EvaluateWithDepth(80.0, 0.0, 100_000.0, 100_000.0, 2025.0);

        Assert.AreEqual(surface.X, withDepth.X, 1e-9);
        Assert.AreEqual(surface.Z, withDepth.Z, 1e-9);
    }

    /// <inheritdoc/>
    [TestMethod]
    public void GeoidHeightParameter_IsAddedToAltitude()
    {
        var model = WmmModel.LoadDefault();

        var withGeoid = model.Evaluate(80.0, 0.0, 0.0, 2025.0, geoidHeightMeters: 1_000.0);
        var plain = model.Evaluate(80.0, 0.0, 1_000.0, 2025.0);

        Assert.AreEqual(plain.X, withGeoid.X, 1e-9);
        Assert.AreEqual(plain.Z, withGeoid.Z, 1e-9);
    }

    /// <inheritdoc/>
    [TestMethod]
    public void Longitude_IsNormalizedToMinus180Plus180()
    {
        var model = WmmModel.LoadDefault();

        var a = model.Evaluate(80.0, 120.0, 0.0, 2025.0);
        var b = model.Evaluate(80.0, -240.0, 0.0, 2025.0);

        Assert.AreEqual(a.X, b.X, 1e-9);
        Assert.AreEqual(a.Y, b.Y, 1e-9);
        Assert.AreEqual(a.Z, b.Z, 1e-9);
        Assert.AreEqual(a.D, b.D, 1e-9);
    }

    /// <inheritdoc/>
    [TestMethod]
    public void InvalidLatitude_Throws()
    {
        var model = WmmModel.LoadDefault();
        Assert.Throws<ArgumentOutOfRangeException>(() => model.Evaluate(91.0, 0.0, 0.0, 2025.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.Evaluate(-91.0, 0.0, 0.0, 2025.0));
    }

    /// <inheritdoc/>
    [TestMethod]
    public void YearOutsideModelValidity_Throws()
    {
        var model = WmmModel.LoadDefault();
        Assert.Throws<ArgumentOutOfRangeException>(() => model.Evaluate(0.0, 0.0, 0.0, 2031.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.Evaluate(0.0, 0.0, 0.0, 2024.0));
    }

    /// <inheritdoc/>
    [TestMethod]
    public void GridVariation_IsNanAwayFromPolarRegions()
    {
        var model = WmmModel.LoadDefault();
        Assert.IsTrue(double.IsNaN(model.Evaluate(0.0, 120.0, 0.0, 2025.0).GridVariation));
        Assert.IsTrue(double.IsNaN(model.Evaluate(54.9, 0.0, 0.0, 2025.0).GridVariation));

        var polar = model.Evaluate(80.0, 0.0, 0.0, 2025.0);
        Assert.AreEqual(polar.D, polar.GridVariation, 1e-9); // lon=0이므로 GV = D
    }

    /// <inheritdoc/>
    [TestMethod]
    public void Model_IsThreadSafe()
    {
        var model = WmmModel.LoadDefault();
        var expected = model.Evaluate(80.0, 0.0, 50_000.0, 2026.25);

        var results = new GeomagneticFieldValues[200];
        Parallel.For(0, results.Length, i =>
        {
            results[i] = model.Evaluate(80.0, 0.0, 50_000.0, 2026.25);
        });

        foreach (var r in results)
        {
            Assert.AreEqual(expected.X, r.X, 1e-9);
            Assert.AreEqual(expected.Z, r.Z, 1e-9);
        }
    }

    /// <inheritdoc/>
    [TestMethod]
    public void GeocentricConverter_ReturnsEllipsoidRadiiAtPolesAndEquator()
    {
        var equator = GeocentricConverter.Convert(0.0, 0.0, 0.0);
        Assert.AreEqual(6378.137, equator.RadiusKm, 1e-6);
        Assert.AreEqual(0.0, equator.GeocentricLatitudeDegrees, 1e-9);

        var northPole = GeocentricConverter.Convert(90.0, 0.0, 0.0);
        Assert.AreEqual(6356.7523142, northPole.RadiusKm, 1e-6);
        Assert.AreEqual(90.0, northPole.GeocentricLatitudeDegrees, 1e-9);
    }
}

#pragma warning restore CA1812