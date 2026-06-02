using EaglesJungscharen.Azure.ChurchToolIDPServices.Extensions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Tests.Extensions;

public class ServiceCollectionExtensionsTests
{
    private const string ValidUrl = "https://churchtool.example.com";
    private const string ValidOidcUrl = "https://auth.example.com";
    private const string ValidConnectionString = "DefaultEndpointsProtocol=https;AccountName=test;AccountKey=dGVzdA==;EndpointSuffix=core.windows.net";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddChurchToolIDPServices_NullOrWhiteSpaceChurchToolUrl_ThrowsArgumentException(string? value)
    {
        var services = new ServiceCollection();

        var act = () => services.AddChurchToolIDPServices(value!, ValidOidcUrl, ValidConnectionString);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddChurchToolIDPServices_NullOrWhiteSpaceOidcAuthorityUrl_ThrowsArgumentException(string? value)
    {
        var services = new ServiceCollection();

        var act = () => services.AddChurchToolIDPServices(ValidUrl, value!, ValidConnectionString);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddChurchToolIDPServices_NullOrWhiteSpaceConnectionString_ThrowsArgumentException(string? value)
    {
        var services = new ServiceCollection();

        var act = () => services.AddChurchToolIDPServices(ValidUrl, ValidOidcUrl, value!);

        act.Should().Throw<ArgumentException>();
    }
}
