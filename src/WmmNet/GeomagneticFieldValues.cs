namespace WmmNet;

/// <summary>
/// 지구자기장 계산 결과 성분입니다.
/// </summary>
/// <param name="X">North 성분(nT).</param>
/// <param name="Y">East 성분(nT).</param>
/// <param name="Z">Vertical(Down) 성분(nT).</param>
/// <param name="H">수평 성분(nT). sqrt(X²+Y²).</param>
/// <param name="F">총 수평 세기(nT). sqrt(H²+Z²).</param>
/// <param name="I">경사각(도). atan2(Z, H), 아래 방향이 양수.</param>
/// <param name="D">편각(도). atan2(Y, X), 동쪽이 양수.</param>
/// <param name="GridVariation">UPS 격자 방위각(도). |위도| &lt; 55도이면 NaN.</param>
public readonly record struct GeomagneticFieldValues(
    double X, double Y, double Z, double H, double F, double I, double D, double GridVariation);

/// <summary>
/// 지구자기장 성분의 연도당 시간 변화율(secular variation)입니다.
/// </summary>
/// <param name="Xdot">X의 연도당 변화(nT/yr).</param>
/// <param name="Ydot">Y의 연도당 변화(nT/yr).</param>
/// <param name="Zdot">Z의 연도당 변화(nT/yr).</param>
/// <param name="Hdot">H의 연도당 변화(nT/yr).</param>
/// <param name="Fdot">F의 연도당 변화(nT/yr).</param>
/// <param name="Idot">경사각의 연도당 변화(도/yr).</param>
/// <param name="Ddot">편각의 연도당 변화(도/yr).</param>
public readonly record struct SecularVariationValues(
    double Xdot, double Ydot, double Zdot, double Hdot, double Fdot, double Idot, double Ddot);

/// <summary>
/// 자기장 성분과 시간 변화율을 함께 담은 결과입니다.
/// </summary>
/// <param name="Field">자기장 성분 값.</param>
/// <param name="SecularVariation">연도당 시간 변화율.</param>
public readonly record struct GeomagneticFieldResult(GeomagneticFieldValues Field, SecularVariationValues SecularVariation);