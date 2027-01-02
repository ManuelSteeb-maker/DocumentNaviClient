# DocumentNaviClient

`DocumentNaviClient` is a .NET 10 Blazor Server application for document, CRM, and administration workflows.

The solution file is `DocumentNaviClient.slnx`; the host project is `DocumentNavi/DocumentNavi.csproj`.

## Requirements

- .NET 10 SDK
- Access to private GitHub Packages, where applicable
- A reachable `DocumentNaviService` or compatible CRM API
- Keycloak and Redis for the production-style authenticated startup path

## Build and test

```powershell
dotnet restore .\DocumentNaviClient.slnx
dotnet build .\DocumentNaviClient.slnx --configuration Release
dotnet test .\DocumentNaviClient.slnx --configuration Release
```

Run the application:

```powershell
dotnet run --project .\DocumentNavi\DocumentNavi.csproj
```

## Configuration

The startup code supports `APP_CONFIG_ENV` for an additional `appsettings.<environment>.json` file and applies environment variables afterward.

Important settings include:

- `HttpClients:ApiClient:BaseAddress`
- `HttpClients:GridDataClient:BaseAddress`
- `ConnectionStrings:Redis`
- `DataProtection:KeyRingPath`
- `Auth:DisableAuth`
- Keycloak issuer and client settings
- `DocumentUpload:*`
- `DocumentProcessing:*`

Production Redis must use TLS and password authentication. The authenticated startup path requires a Data Protection key-ring path.

See [Architecture](Docs/ARCHITECTURE.md) and [Configuration](Docs/CONFIGURATION.md).

## Backend ownership

This repository is a UI and HTTP/gRPC consumer. It does not own database migrations or document storage. `DocumentNaviService` owns document metadata, content, extraction, review, and processing behavior.

Document field definitions can be managed at `/crm/documents/admin/field-definitions`. Choose a category or model when creating a definition; its field key and scope type cannot be changed afterwards. The API controls tenant ownership and visibility, including administrator-only global definitions. The management page requires the service's `definitionsFilter` endpoint and tenant-aware field-definition CRUD contract.

The documents grid's folder-filter menu provides a collapsible tree for filtering and managing folders, including an option to include descendants. Folder names can be edited in the tree and confirmed with Enter or cancelled with Escape. Folder assignment is available from the grid's individual and bulk actions, and the grid's new action opens the document upload panel. Folder filters require a `DocumentNaviService` version that handles `documentFolderScope` and `documentFolderIncludeDescendants` before grid filtering, sorting, and paging; deploy that backend support before enabling this client. The grid requires a `Razor.Components` version with the shared action-header button and external upload-panel opening APIs. New `Documents.Folders.*` localization keys must be populated through the missing-localization workflow.

## Documentation

- [Architecture](Docs/ARCHITECTURE.md)
- [Configuration](Docs/CONFIGURATION.md)
- [Contributing](CONTRIBUTING.md)
- [Changelog](CHANGELOG.md)
- [Document workspace UI contracts](Docs/UI-01-DOCUMENT-WORKSPACE-CONTRACT-CAPABILITY-MATRIX.md)

Backend contract details that are not present in both repositories should be confirmed against `DocumentNaviService` before deployment.
