using Nullref.ShiftMarketplace.WebsiteApi.Middleware;

namespace Nullref.ShiftMarketplace.WebsiteApi.Tests;

public class PathRedactorTests
{
    [Theory]
    [InlineData("/api/v1/auth/login", "/api/v1/auth/login")]
    [InlineData("/api/v1/shift?token=abc", "/api/v1/shift")]
    [InlineData("", "")]
    public void Redact_LogsThePathWithoutAQueryString(string path, string expected)
        => Assert.Equal(expected, PathRedactor.Redact(path));

    [Fact]
    public void Redact_Null_IsEmpty()
        => Assert.Equal(string.Empty, PathRedactor.Redact(null));
}
