# EaglesJungscharen.Azure.ChurchToolIDPServices

NuGet-Paket mit ChurchTool-IDP-Middleware und -Services für **Azure Functions (Isolated Worker, .NET 10)**. Das Paket übernimmt die JWT-Validierung gegen den ChurchTool-IDP, stellt den ChurchTool-Referenzkontext im Execution-Scope bereit und liefert eine typisierte Client-Factory für die ChurchTools-REST-API.

## Voraussetzungen

- .NET 10
- Azure Functions Isolated Worker v4 (`Microsoft.Azure.Functions.Worker` ≥ 2.51)
- Azure Table Storage (für Login-Token-Lookup)
- ChurchTool-IDP mit OIDC-Discovery-Endpoint (`/.well-known/openid-configuration`)

## Installation

```bash
dotnet add package EaglesJungscharen.Azure.ChurchToolIDPServices
```

## Schnellstart

### 1. Services registrieren (`Program.cs`)

```csharp
using EaglesJungscharen.Azure.ChurchToolIDPServices.Extensions;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication(worker =>
    {
        // Middleware-Reihenfolge: zuerst JWT validieren, dann Referenz-Kontext setzen
        worker.UseMiddleware<JwtValidationMiddleware>();
        worker.UseMiddleware<ChurchToolReferenceMiddleware>();
    })
    .ConfigureServices((context, services) =>
    {
        var config = context.Configuration;

        services.AddChurchToolIDPServices(
            churchToolUrl:                      config["CHURCHTOOL_URL"]!,
            oidcAuthorityUrl:                   config["OIDC_AUTHORITY"]!,
            churchToolIDPStorageConnectionString: config["CHURCHTOOL_IDP_STORAGE_CONNECTION_STRING"]!);
    })
    .Build();

host.Run();
```

### 2. Konfiguration (`local.settings.json`)

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "<Azure Storage Connection String>",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "CHURCHTOOL_URL":  "https://<deine-instanz>.church.tools",
    "OIDC_AUTHORITY":  "https://<deine-instanz>.church.tools"
  }
}
```

### 3. ChurchTools-Client in einer Function verwenden

```csharp
using EaglesJungscharen.Azure.ChurchToolIDPServices.Services;

public class MyFunction(ChurchToolsClientFactory clientFactory)
{
    [Function("GetPersons")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "persons")] HttpRequest req)
    {
        var client = clientFactory.Create();
        var persons = await client.Api.Persons.GetAsync();
        return new OkObjectResult(persons);
    }
}
```

Der Bearer-Token aus dem eingehenden Request wird automatisch durch die Middleware validiert und der `ChurchToolsClient` authentifiziert sich via `Authorization: Login <token>` gegen die ChurchTools-API.

## Enthaltene Komponenten

### Middleware

| Klasse | Zweck |
|---|---|
| `JwtValidationMiddleware` | Validiert den `Authorization: Bearer`-Header gegen den OIDC-Discovery-Endpoint. Antwortet mit `401` bei fehlendem oder ungültigem Token. Setzt `HttpContext.User` bei Erfolg. |
| `ChurchToolReferenceMiddleware` | Liest den `st_ref`-Claim aus dem validierten JWT und hinterlegt ihn im `FunctionChurchToolReferenceContext` für den aktuellen Execution-Scope. |

### Services (via DI)

| Interface / Klasse | Beschreibung |
|---|---|
| `IChurchToolReferenceContext` | Liefert die `st_ref`-ID des eingeloggten Benutzers im aktuellen Scope. |
| `IUserTokenProvider` | Liest das ChurchTool-Login-Token des aktuellen Benutzers aus Azure Table Storage (`UserLoginTokensTable`). |
| `IAuthenticationProvider` | Kiota-Authentifizierungsprovider; setzt `Authorization: Login <token>` auf ausgehenden Requests. |
| `ChurchToolsClientFactory` | Erzeugt typisierte `ChurchToolsClient`-Instanzen (Kiota-generiert) mit korrekter BaseAddress und Authentication. Der zugrunde liegende HttpClient-Handler arbeitet mit `UseCookies = false`. |

### Models

| Klasse | Beschreibung |
|---|---|
| `ChurchToolIDPConfig` | Konfigurationsoptionen (`ChurchToolUrl`, `OidcAuthorityUrl`). Wird intern via `IOptions<T>` bereitgestellt. |
| `IChurchToolReferenceContext` | Interface für den Referenz-Kontext. |
| `UserLoginTokens` | Table-Storage-Entity: `Id`, `LoginToken`, `ChurchToolsCookie`, `Expires`. |
| `ErrorRecord` | `record ErrorRecord(string Error, int ErrorNumber)` — einheitliches Fehlerformat. |

## Funktionsweise

```
HTTP-Request
    │
    ▼
JwtValidationMiddleware
    ├─ kein / ungültiger Bearer → 401
    └─ gültiger Token → HttpContext.User gesetzt
            │
            ▼
    ChurchToolReferenceMiddleware
            └─ st_ref-Claim → FunctionChurchToolReferenceContext.Set()
                    │
                    ▼
            Azure Function Handler
                    │
                    ▼
            IUserTokenProvider.GetTokenForCurrentUserAsync()
                    └─ Lookup in Azure Table Storage via st_ref
                            │
                            ▼
                    ChurchToolsClientFactory.Create()
                            └─ ChurchToolsClient mit Authorization: Login <token>
```

## Table Storage Schema

Das Paket erwartet eine Tabelle `UserLoginTokensTable` mit folgenden Feldern:

| Property | Typ | Beschreibung |
|---|---|---|
| `Id` (RowKey) | `string` | ChurchTool-Referenz-ID (`st_ref`-Claim) |
| `LoginToken` | `string` | Gültiges ChurchTool Login-Token |
| `ChurchToolsCookie` | `string` | Session-Cookie (optional für direkte HTTP-Calls) |
| `Expires` | `DateTime` | Ablaufzeitpunkt des Tokens |

Die Tabelle wird automatisch beim Start via `AddChurchToolIDPServices` registriert. Der Connection String kommt aus dem `churchToolIDPStorageConnectionString`-Parameter (typischerweise `AzureWebJobsStorage`).

## Fehlerformat

Nicht authentifizierte Requests erhalten folgende JSON-Antwort:

```json
{
  "error": "Token ungültig oder abgelaufen.",
  "errorNumber": 1000
}
```

## Bekannte Einschränkungen

- **NU1903**: `Microsoft.Kiota.Abstractions` 1.21.3 (transitiv via `Fegmm.ChurchTools` 1.0.11) enthält eine bekannte Sicherheitslücke. Nicht ohne Update von `Fegmm.ChurchTools` behebbar.

## Lizenz

MIT
