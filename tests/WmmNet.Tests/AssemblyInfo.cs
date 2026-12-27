// 어셈블리 특성: internal 테스트 클래스를 MSTest 발견 대상에 포함시킨다.
// (MSTEST0002: 테스트 클래스는 public이거나 DiscoverInternals와 함께 internal이어야 함)
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DiscoverInternals]