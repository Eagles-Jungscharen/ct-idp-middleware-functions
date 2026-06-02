using EaglesJungscharen.Azure.ChurchToolIDPServices.Services;
using FluentAssertions;
using Microsoft.Kiota.Abstractions.Authentication;
using NSubstitute;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Tests.Services;

public class ChurchToolsClientFactoryTests
{
    [Fact]
    public void Constructor_NullHttpClient_ThrowsArgumentNullException()
    {
        var authProvider = Substitute.For<IAuthenticationProvider>();

        var act = () => new ChurchToolsClientFactory(null!, authProvider);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("httpClient");
    }

    [Fact]
    public void Constructor_NullAuthenticationProvider_ThrowsArgumentNullException()
    {
        using var httpClient = new HttpClient();

        var act = () => new ChurchToolsClientFactory(httpClient, null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("authenticationProvider");
    }

    [Fact]
    public void Create_ReturnsNonNullChurchToolsClient()
    {
        var authProvider = Substitute.For<IAuthenticationProvider>();
        using var httpClient = new HttpClient();
        var factory = new ChurchToolsClientFactory(httpClient, authProvider);

        var client = factory.Create();

        client.Should().NotBeNull();
    }
}
