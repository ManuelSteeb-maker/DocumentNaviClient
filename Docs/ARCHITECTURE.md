# DocumentNaviClient Architecture

## Project responsibilities

| Project | Responsibility |
|---|---|
| `DocumentNavi` | Blazor Server host, UI components, pages, startup, and HTTP integration |
| `Tests/RazorApp.*` | Unit, component, and integration coverage |

## Startup flow

```mermaid
flowchart TD
    Builder[WebApplication builder] --> Env[APP_CONFIG_ENV JSON and environment variables]
    Env --> Services[DocumentNavi service registration]
    Services --> Auth{Auth disabled?}
    Auth -->|No| Keycloak[Keycloak OIDC and Redis ticket store]
    Auth -->|Yes| Dev[Development-only authentication]
    Keycloak --> Middleware[Authentication middleware]
    Dev --> Middleware
    Middleware --> UI[Blazor pages and components]
    UI --> API[DocumentNavi REST/gRPC endpoints]
```

The application adds Data Protection and Redis-backed ticket storage in the authenticated startup path. In Development with `Auth:DisableAuth=true`, that path is bypassed.

## Data flow

Blazor components call shared HTTP clients or application services. The backend returns document metadata or processing results, and document content remains behind authenticated service endpoints.
