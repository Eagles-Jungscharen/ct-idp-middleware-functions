using EaglesJungscharen.Azure.ChurchToolIDPServices.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Kiota.Abstractions;
using NSubstitute;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Tests.Services;

public class ChurchToolsUserAuthenticationProviderTests
{
    private readonly IUserTokenProvider _tokenProvider = Substitute.For<IUserTokenProvider>();
    private readonly ChurchToolsUserAuthenticationProvider _sut;

    public ChurchToolsUserAuthenticationProviderTests()
    {
        _sut = new ChurchToolsUserAuthenticationProvider(
            _tokenProvider,
            NullLogger<ChurchToolsUserAuthenticationProvider>.Instance);
    }

    [Fact]
    public async Task AuthenticateRequestAsync_SetsLoginAuthorizationHeader()
    {
        const string token = "mytoken123";
        _tokenProvider.GetTokenForCurrentUserAsync().Returns(token);

        var request = new RequestInformation
        {
            HttpMethod = Method.GET,
            UrlTemplate = "https://example.com",
        };

        await _sut.AuthenticateRequestAsync(request);

        request.Headers["Authorization"]
            .Should().ContainSingle()
            .Which.Should().Be($"Login {token}");
    }

    [Fact]
    public async Task AuthenticateRequestAsync_CallsTokenProviderExactlyOnce()
    {
        _tokenProvider.GetTokenForCurrentUserAsync().Returns("token-abc");

        var request = new RequestInformation
        {
            HttpMethod = Method.GET,
            UrlTemplate = "https://example.com",
        };

        await _sut.AuthenticateRequestAsync(request);

        await _tokenProvider.Received(1).GetTokenForCurrentUserAsync();
    }
}
