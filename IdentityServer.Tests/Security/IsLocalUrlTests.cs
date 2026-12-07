using IdentityServer4.Extensions;

namespace IdentityServer.Tests.Security;

/// <summary>
/// Regression tests for the open redirect in IsLocalUrl
/// (GHSA-ff4q-64jc-gx98 / GHSA-55p7-v223-x366, CVE-2024-39694).
/// </summary>
public class IsLocalUrlTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/connect/authorize/callback?client_id=app")]
    [InlineData("/account/login")]
    [InlineData("~/")]
    [InlineData("~/home")]
    public void Local_urls_are_accepted(string url)
    {
        Assert.True(url.IsLocalUrl());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("//evil.com")]
    [InlineData("/\\evil.com")]
    [InlineData("~//evil.com")]
    [InlineData("~/\\evil.com")]
    [InlineData("https://evil.com")]
    [InlineData("evil.com")]
    public void Absolute_and_protocol_relative_urls_are_rejected(string url)
    {
        Assert.False(url.IsLocalUrl());
    }

    // Browsers strip tab/CR/LF from URLs, so "/\t/evil.com" is followed as "//evil.com".
    [Theory]
    [InlineData("/\t/evil.com")]
    [InlineData("/\r\n/evil.com")]
    [InlineData("/\t\\evil.com")]
    [InlineData("/\n/evil.com")]
    [InlineData("/connect\t/x")]
    [InlineData("~/\t/evil.com")]
    [InlineData("~/home\r\n")]
    public void Urls_with_control_characters_are_rejected(string url)
    {
        Assert.False(url.IsLocalUrl());
    }
}
