# GitHub Copilot Instructions — ct-idp-middleware-functions

## Projektübersicht

.NET 10 Class Library (`EaglesJungscharen.Azure.ChurchToolIDPServices`), die als NuGet-Paket veröffentlicht wird. Sie stellt ChurchTool-IDP-Middleware und -Services für Azure Functions (Isolated Worker) Projekte bereit:

- **JWT-Validierung**: OIDC-basierte Bearer-Token-Validierung als Azure Functions Middleware
- **ChurchTool-Referenzkontext**: Extraktion und Bereitstellung des `st_ref`-Claims via `AsyncLocal<T>`
- **Token-Bereitstellung**: Lesen von Login-Tokens aus Azure Table Storage
- **Kiota-Client-Factory**: Erzeugt typisierte `ChurchToolsClient`-Instanzen via HttpClient und `IAuthenticationProvider`

## Tech-Stack

| Layer | Technologie |
|---|---|
| Runtime | .NET 10 (Class Library) |
| Azure Functions SDK | `Microsoft.Azure.Functions.Worker` v2.51.0 |
| HTTP-Integration | `Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore` v2.1.0 |
| Table Storage | `GuedesPlace.AzureTools` v1.2.2 — `TypedAzureTableClient<T>` |
| ChurchTool-Client | `Fegmm.ChurchTools` v1.0.11 (Kiota-generiert) |
| OIDC/JWT | `Microsoft.IdentityModel.JsonWebTokens` + `Microsoft.IdentityModel.Protocols.OpenIdConnect` v8.0.1 |
| Tests | xUnit 2.9.3 + NSubstitute 5.3.0 + FluentAssertions 7.2.0 |

## Sprachkonventionen

- **Code**: Englisch (Klassen-, Methoden-, Variablennamen)
- **Kommentare im Code**: Deutsch (inline `//`-Kommentare)
- **Fehlermeldungen** (im `error`-Feld der JSON-Antwort): Deutsch

## Projektstruktur

```
ct-idp-middleware-functions/
├── EaglesJungscharen.Azure.ChurchToolIDPServices/
│   ├── Extensions/
│   │   └── ServiceCollectionExtensions.cs   # AddChurchToolIDPServices() Erweiterungsmethode
│   ├── Middleware/
│   │   ├── JwtValidationMiddleware.cs        # OIDC JWT-Validierung für Azure Functions
│   │   └── ChurchToolReferenceMiddleware.cs  # st_ref-Claim → FunctionChurchToolReferenceContext
│   ├── Models/
│   │   ├── ChurchToolIDPConfig.cs            # Konfigurationsoptionen
│   │   ├── ChurchToolReferenceContext.cs     # IChurchToolReferenceContext + AsyncLocal-Impl.
│   │   ├── ErrorRecord.cs                   # record ErrorRecord(string Error, int ErrorNumber)
│   │   └── UserLoginToken.cs                # Table-Storage-Entity für Login-Tokens
│   └── Services/
│       ├── AzureTableTokenProvider.cs        # IUserTokenProvider via TypedAzureTableClient<T>
│       ├── ChurchToolsClientFactory.cs       # Erzeugt ChurchToolsClient via Kiota-Adapter
│       └── ChurchToolsUserAuthenticationProvider.cs  # IAuthenticationProvider: Login {token}
├── EaglesJungscharen.Azure.ChurchToolIDPServices.Tests/
│   ├── Extensions/
│   │   └── ServiceCollectionExtensionsTests.cs
│   ├── Models/
│   │   └── FunctionChurchToolReferenceContextTests.cs
│   └── Services/
│       ├── ChurchToolsClientFactoryTests.cs
│       └── ChurchToolsUserAuthenticationProviderTests.cs
└── .github/
    └── workflows/
        ├── ci.yml                # Tests bei jedem Push/PR auf main
        └── publish-nuget.yml     # NuGet-Publish bei Git-Tags v*.*.*
```

## Konventionen

### Allgemein

- `record` für DTOs und unveränderliche Datenhüter
- `class` für Table-Storage-Entities (POCO, nur public Properties mit Get/Set)
- `sealed class` für finale Implementierungen ohne Vererbungsabsicht
- Services via Interface (`IUserTokenProvider`, `IAuthenticationProvider`) — nie direkt instanziieren
- `IHttpClientFactory` / typed/named HttpClient für ausgehende HTTP-Calls

### Namespace-Konflikte

Der Code enthält zwei bekannte Typ-Konflikte, die per `using`-Alias aufgelöst werden:

```csharp
// In JwtValidationMiddleware.cs: Konflikt zwischen Azure Functions und IdentityModel
using HttpRequestData = Microsoft.Azure.Functions.Worker.Http.HttpRequestData;

// In AzureTableTokenProvider.cs: Konflikt zwischen Fegmm.ChurchTools und Azure Functions SDK
using ChurchToolServiceCollectionExtensions =
    EaglesJungscharen.Azure.ChurchToolIDPServices.Extensions.ServiceCollectionExtensions;
```

### Keyed Services

Der `ExtendedAzureTableClientService` wird als Keyed Singleton registriert:

```csharp
services.AddKeyedSingleton<ExtendedAzureTableClientService>(
    ServiceCollectionExtensions.KeyedServiceName, instance);
// Injizieren:
[FromKeyedServices(ChurchToolServiceCollectionExtensions.KeyedServiceName)]
```

### AsyncLocal und ExecutionContext

`FunctionChurchToolReferenceContext` nutzt `AsyncLocal<string?>` für thread-sichere Kontextweitergabe.
In Tests muss `ExecutionContext.SuppressFlow()` mit `try/finally` (nicht `using var`) gesichert werden,
da `Undo()` auf demselben Thread wie `SuppressFlow()` aufgerufen werden muss:

```csharp
var flow = ExecutionContext.SuppressFlow();
try { task = Task.Run(...); }
finally { flow.Undo(); }
await task;
```

## Table Storage Zugriff

Zugriff ausschliesslich über `TypedAzureTableClient<T>` aus `GuedesPlace.AzureTools.Tables`:

```csharp
// Lesen
var result = await tableClient.GetByIdAsync(id);

// Upsert
await tableClient.InsertOrReplaceAsync(rowKey: entity.Id, partitionKey: "Partition", entity);

// Löschen
await tableClient.DeleteEntityAsync(rowKey: id, partitionKey: "Partition");
```

## DI-Registrierung (Verwendung als Konsument)

```csharp
// In Program.cs eines Azure Functions Projekts:
builder.Services.AddChurchToolIDPServices(
    churchToolUrl: config["CHURCHTOOL_URL"]!,
    oidcAuthorityUrl: config["OIDC_AUTHORITY"]!,
    churchToolIDPStorageConnectionString: config["AzureWebJobsStorage"]!);
```

Registriert automatisch: `ChurchToolIDPConfig`, `ExtendedAzureTableClientService` (keyed),
`IChurchToolReferenceContext`, `IUserTokenProvider`, `IAuthenticationProvider`, `ChurchToolsClientFactory`, HttpClient.

## Tests

- **Nicht testbar** (Netzwerk/Sealed-Extension-Abhängigkeit): `JwtValidationMiddleware`, `ChurchToolReferenceMiddleware`, `AzureTableUserTokenProvider`
- **Unit-testbar**: `FunctionChurchToolReferenceContext`, `ChurchToolsUserAuthenticationProvider`, `ChurchToolsClientFactory`, `ServiceCollectionExtensions` (Argument-Guards)
- Mocking via NSubstitute, Assertions via FluentAssertions
- `NullLogger<T>.Instance` statt gemocktem Logger

## GitHub Actions

| Workflow | Trigger | Zweck |
|---|---|---|
| `ci.yml` | Push/PR auf `main` | Restore → Build → Test → `.trx`-Artefakt hochladen |
| `publish-nuget.yml` | Git-Tag `v*.*.*` | Restore → Build → Test → Pack → NuGet.org Push |

Für NuGet-Publishing wird Trusted Publishing über GitHub OIDC verwendet. Das Repository-Secret `NUGET_USER` enthält den NuGet-Profilnamen `EaglesJungscharen`, nicht die E-Mail-Adresse. Die Trusted-Publishing-Richtlinie muss auf nuget.org für Repository-Owner `Eagles-Jungscharen`, Repository `ct-idp-middleware-functions` und Workflow-Datei `publish-nuget.yml` eingerichtet sein.

## Bekannte Warnungen

| Code | Ursache | Massnahme |
|---|---|---|
| NU1903 | `Microsoft.Kiota.Abstractions` 1.21.3 (transitiv via `Fegmm.ChurchTools`) hat bekannte Sicherheitslücke | Nicht behebbar ohne Update von `Fegmm.ChurchTools`; suppressen wenn nötig |
