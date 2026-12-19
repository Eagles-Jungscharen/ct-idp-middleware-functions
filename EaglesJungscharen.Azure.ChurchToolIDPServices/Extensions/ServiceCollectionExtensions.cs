using EaglesJungscharen.Azure.ChurchToolIDPServices.Middleware;
using EaglesJungscharen.Azure.ChurchToolIDPServices.Models;
using EaglesJungscharen.Azure.ChurchToolIDPServices.Services;
using GuedesPlace.AzureTools.Tables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Kiota.Abstractions.Authentication;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Extensions;

public static class ServiceCollectionExtensions
{
    public const string KeyedServiceName = "ChurchToolIDPService";

    public static IServiceCollection AddChurchToolIDPServices(this IServiceCollection services, string churchToolUrl, string oidcAuthorityUrl, string churchToolIDPStorageConnectionString, List<string>? adminGroupIds = null, Dictionary<string, string>? groupIdRoleMapping = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(churchToolUrl, nameof(churchToolUrl));
        ArgumentException.ThrowIfNullOrWhiteSpace(oidcAuthorityUrl, nameof(oidcAuthorityUrl));
        ArgumentException.ThrowIfNullOrWhiteSpace(churchToolIDPStorageConnectionString, nameof(churchToolIDPStorageConnectionString));

        services.Configure<ChurchToolIDPConfig>(options =>
        {
            options.ChurchToolUrl = churchToolUrl;
            options.OidcAuthorityUrl = oidcAuthorityUrl;
            options.AdminGroups = adminGroupIds;
            options.GroupIdRoleMapping = groupIdRoleMapping;
        });
        var extendedTableClientService = new ExtendedAzureTableClientService(churchToolIDPStorageConnectionString);
        extendedTableClientService.CreateAndRegisterTableClient<UserLoginTokens>("UserLoginTokensTable");
        services.AddKeyedSingleton<ExtendedAzureTableClientService>(KeyedServiceName, extendedTableClientService);
        services.AddScoped<IChurchToolReferenceContext, FunctionChurchToolReferenceContext>();
        services.AddScoped<IUserTokenProvider, AzureTableUserTokenProvider>();
        services.AddScoped<IAuthenticationProvider, ChurchToolsUserAuthenticationProvider>();
        services.AddScoped<ChurchToolsClientFactory>();

        services.AddHttpClient<ChurchToolsClientFactory>(client =>
            {
                client.BaseAddress = new Uri($"{churchToolUrl}/api");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                UseCookies = false
            });
        return services;
    }
}
