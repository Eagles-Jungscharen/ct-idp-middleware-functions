using System.Net;
using System.Security.Claims;
using System.Text.Json;
using EaglesJungscharen.Azure.ChurchToolIDPServices.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using HttpRequestData = Microsoft.Azure.Functions.Worker.Http.HttpRequestData;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Middleware;

public class JwtValidationMiddleware : IFunctionsWorkerMiddleware
{
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _oidcConfigManager;
    private readonly ILogger<JwtValidationMiddleware> _logger;

    public JwtValidationMiddleware(IOptions<ChurchToolIDPConfig> options, ILogger<JwtValidationMiddleware> logger)
    {
        var authority = options.Value.OidcAuthorityUrl;
        _oidcConfigManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            $"{authority.TrimEnd('/')}/.well-known/openid-configuration",
            new OpenIdConnectConfigurationRetriever());
        _logger = logger;
    }

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var requestData = await context.GetHttpRequestDataAsync();
        if (requestData is null) { await next(context); return; }

        if (!requestData.Headers.TryGetValues("Authorization", out var authValues))
        {
            await WriteUnauthorizedAsync(context, requestData, "Kein Autorisierungs-Header vorhanden.");
            return;
        }

        var authHeader = authValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            await WriteUnauthorizedAsync(context, requestData, "Ungültiges Autorisierungsformat. Erwartet: Bearer <token>.");
            return;
        }

        var token = authHeader["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            await WriteUnauthorizedAsync(context, requestData, "Bearer-Token fehlt.");
            return;
        }

        var validationParameters = await BuildValidationParametersAsync();
        var handler = new JsonWebTokenHandler();
        var result = await handler.ValidateTokenAsync(token, validationParameters);
        _logger.LogInformation("Token-Validierung abgeschlossen. Ergebnis: {IsValid}.", result.IsValid);
        if (!result.IsValid)
        {
            _oidcConfigManager.RequestRefresh();
            validationParameters = await BuildValidationParametersAsync();
            _logger.LogInformation("Token-Validierung fehlgeschlagen, versuche mit aktualisierten OIDC-Konfiguration. Fehler: {Reason}", result.Exception?.Message);
            result = await handler.ValidateTokenAsync(token, validationParameters);
        }

        if (!result.IsValid)
        {
            _logger.LogInformation("Token-Validierung fehlgeschlagen: {Reason}", result.Exception?.Message);
            await WriteUnauthorizedAsync(context, requestData, "Token ungültig oder abgelaufen.");
            return;
        }

        var httpContext = context.GetHttpContext();
        if (httpContext is not null)
            httpContext.User = new ClaimsPrincipal(result.ClaimsIdentity);

        await next(context);
    }

    private async Task<TokenValidationParameters> BuildValidationParametersAsync()
    {
        var oidcConfig = await _oidcConfigManager.GetConfigurationAsync(CancellationToken.None);
        return new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = oidcConfig.Issuer,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = oidcConfig.SigningKeys,
        };
    }

    private static async Task WriteUnauthorizedAsync(FunctionContext context, HttpRequestData requestData, string message)
    {
        var response = requestData.CreateResponse(HttpStatusCode.Unauthorized);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");
        var error = new ErrorRecord(message, 1000);
        await response.WriteStringAsync(JsonSerializer.Serialize(error, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        context.GetInvocationResult().Value = response;
    }
}
