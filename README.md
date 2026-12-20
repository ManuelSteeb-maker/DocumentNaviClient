# DocumentNaviClient

**DocumentNavi** is a Blazor Server application for document and CRM workflows with multi-language support and a modern UI. The solution is `DocumentNaviClient.slnx`; the application project is `DocumentNavi/DocumentNavi.csproj`. See [.github/SEMVER_RELEASE_FLOW.md](.github/SEMVER_RELEASE_FLOW.md) for CI, release, and GitHub Actions setup.

> **Modern Blazor Server Applications** with Clean Architecture and Enterprise Patterns

[![.NET 10](https://img.shields.io/badge/.NET-10-blue)](https://dotnet.microsoft.com/en-us/)
[![C# 14](https://img.shields.io/badge/C%23-14-blue)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

> **Integration Context**:
> - **Backend API**: [CRM Backend](../backend/README.md) (REST/gRPC server)
> - **UI Framework**: [RazorClientComponents](../../Framework/RazorClientComponents/README.md) (GenericGrid, GenericEdit, services)
> - **Backend Framework**: [ServiceAbstraction](../../Framework/ServiceAbstraction/README.md) (core architecture)

---

## ? Quick Start

### For Frontend Developers (Building Features)
1. **Setup components**: Use `GenericGrid` for lists, `GenericEdit` for forms
2. **Understand services**: [RazorClientComponents](../../Framework/RazorClientComponents/README.md) – AuthenticationService, LanguageService, TokenAuthMessageHandler
3. **Call backend**: Framework CRUD/CQRS services and the scoped `UserAuthenticatedHttpClient` attach the current session token to API requests.
4. **Deploy locally**: See [Installation](#installation), [Configuration](#konfiguration), and [Authentication & Token Flow](#authentication--token-flow).

### For UI Designers (Styling & UX)
1. **Component library**: Built on [MudBlazor](https://mudblazor.com/) – styling, themes, layout
3. **DocumentNavi**: Admin dashboard with contact/product management
4. **Localization**: Multi-language support via LanguageService

### For Product Managers (Testing Features)
1. **DocumentNavi**: Run and test the application.
2. **Backend data**: Populate via the CRM backend API.
3. **Local testing**: Restore and run `DocumentNavi/DocumentNavi.csproj` with the required backend configuration.

---

## Contents

- [Overview](#overview)
- [Applications](#applications)
- [Quick Start](#quick-start)
- [Project Structure](#projektstruktur)
- [Requirements](#anforderungen)
- [Installation](#installation)
- [Configuration](#konfiguration)
- [Integration](#integration-with-other-solutions)
- [Development](#entwicklung)
- [Deployment](#deployment)
- [Architecture](#projektarchitektur)

## ?? Überblick

Diese Solution enthält zwei moderne Blazor Server Anwendungen:

### **LilyMassage** ??
- Professionelle Website für einen Massagesalon
- Multi-sprachig (Deutsch, Chinesisch)
- Kundenportale und Verwaltungsoberflächen
- Integrierte Galerie und Servicebeschreibungen
- Consumes: GenericGrid, GenericEdit from RazorClientComponents

### **DocumentNavi** ??
- Test- und Demonstrationsprojekt für UI-Komponenten
- Modulare Component-Showcases
- Admin-Dashboard mit Datenmanagement
- Machine- und Contact-Verwaltung
- Référence implementation für RazorClientComponents

Beide Projekte folgen **Enterprise-Architektur-Patterns** mit sauberer Separation of Concerns.

---

## Integration with Other Solutions

### Invoice evidence overview (`DocumentNavi`)

The admin-only `/crm/documents/invoices` workspace destination additionally requires
`DocumentRead` permission. Its read-only `GenericGrid` uses the existing authenticated
grid client to call `GET api/DocumentInvoiceCandidates/overview`. The backend's global
tenant filter controls visibility, including global and authorized all-tenant data; the UI
never sends a tenant selector. Search, sorting, scalar column filters and pagination are
performed by the backend, not over a downloaded all-document collection. Issuer and recipient columns retain their exact server-side
sort/filter meanings; a reported counterparty is marked according to reported kind.

This is **invoice evidence, not payments**. Direction is reported, not independently
verified, including for `Validated` legacy candidates. `Pending` amounts are explicitly
unvalidated; `Unknown` direction never assigns a counterparty. Source reconciliation
warnings take precedence over validation. Null dates, amounts and currency stay unknown.
No paid/unpaid/overdue states, outstanding balances or cross-currency sums are inferred.
Document downloads use the existing authenticated metadata/content providers on demand.

Only separately created candidates appear. The overview does not create or reconcile
candidates or automatically ingest accepted extractions; an empty result does not prove
there are no invoices. Existing legacy candidates are not automatically corrected.
Upload/rescan does not automatically mark existing candidates stale. Therefore
`requiresSourceReconciliation=false` is not proof of freshness; the page always
shows a freshness disclaimer, including for validated candidates.
API errors (including missing permission/tenant, unavailable endpoint and invalid filters)
are displayed separately from the empty-grid state. All feature text uses
`LanguageService.T` under `Nav.DocumentInvoiceOverview` and
`Documents.InvoiceOverview.*`. The backend seeds defaults for the `DocumentNavi` bundle
in German, Chinese and English without overwriting existing translations. Date-only response strings are
represented as calendar `DateTime` values for GenericGrid's existing date-filter control,
without timezone conversion.

### Admin documents (`DocumentNavi`)

The admin-only `/crm/documents` page consumes the supplied CRM document service
contract; this repository does not implement storage or establish ownership of
`TestServices`. Deploy the owning CRM service and its migrations before using
the page. Uploads use the framework's authenticated `ApiClient`, as do metadata
requests through the existing generic CRUD components.

#### Storage decision (supplied service implementation)

Select SQL Server `varbinary(max)` in a separate `DOCUMENTCONTENT` table linked
one-to-one to `DOCUMENTS` metadata. Metadata and content commit in one transaction;
the service returns a stable document ID only after commit. Metadata queries must
not load binary content. The service stages uploads under the system temporary
directory, streams inserts and sequential reads, and does not store originals in
the web root or buffer whole files in UI memory.

| Option | Consistency, operations, and portability |
| --- | --- |
| SQL Server `varbinary(max)` (selected) | Transactional with metadata; ordinary database permissions and backup/restore. Suitable starting point for the 25 MiB file limit. Measure volume, database growth, throughput, and backup duration before scaling. |
| SQL Server FILESTREAM / FileTable | Transaction-coordinated file access, but requires FILESTREAM configuration, NTFS/filegroups and Windows-specific deployment. FileTable also needs namespace/share permissions. Backup/restore and failover must include the filegroup consistently. More operational complexity and provider coupling than justified for the first release. |
| Oracle `BLOB` / SecureFiles | Database-contained transactional LOBs; compression, deduplication, and encryption depend on configuration/licensing. Requires Oracle streaming APIs, tablespace sizing, migrations, and provider-specific testing; not a drop-in FileTable equivalent. |
| Oracle `BFILE` | References external files, not transactional database-contained originals; does not meet the storage requirement. |

The supplied service supports SQL Server only. Oracle has no verified CRM
migration baseline and returns `provider_not_supported`. Keep all provider
details behind backend contracts.

#### API, validation, and security

- `POST /api/Documents/upload`: one multipart file per request (`file`, `title`,
  optional `description`, `category`); multiple selected files upload sequentially.
- `GET /api/Documents`, `GET /api/Documents/{id}`, `PUT /api/Documents/{id}`:
  generic metadata CRUD. The edit model sends only ID, title, description, and
  category. Filename, detected content type, size, and processing state are
  system-owned. Creation/deletion from the generic form is disabled.
- `GET /api/Documents/{id}/content` is the authenticated original-content
  contract for later processing. No public content URL or inline preview is
  introduced. Reopening metadata does not require file selection.
- `DocumentUpload:MaxFileSizeBytes` defaults to 26,214,400 (25 MiB).
  `DocumentUpload:MaxFileCount` defaults to 10 selected files in the frontend.
  `DocumentUpload:AllowedExtensions` can narrow PDF, PNG, JPG/JPEG, GIF, BMP,
  TIF/TIFF, DOC, DOCX. Align these frontend settings with the service's size and
  extension settings; client checks are feedback only. The service must enforce
  its own size/request limits, signatures, and DOCX package validation, ignoring
  the supplied MIME type.
- Frontend metadata limits are title required (200 characters), description
  optional (2,000), category optional (100). These are client validation limits;
  confirm matching limits with the owning service before deployment.
- All backend document endpoints must require authentication. The page additionally
  requires the existing `admin` role. The supplied service's authenticated-client-wide
  access is not a record-level ACL; business associations and narrower permissions
  remain undecided.

#### Document review workspace

`/crm/documents/review/{DocumentId}?facet=pending` is admin-only, including an
explicit current-user guard. The Review menu entry and Documents toolbar open
`/crm/documents/review`, which selects the first pending item. The menu shows the
pending count through the existing navigation text resolver (the framework menu
does not expose a badge template). Document and extraction title cells, expanded
rows, and the compact read-only `DocumentExtractionSection` link to the workspace.

- `ReviewWorkspace` composes the paginated queue, server facet counts, original
  `DocumentViewer`, grouped `ReviewFieldList`, nested line-item `TreeList`,
  `HighlightedTextView`, and chronological review history.
- History preserves the chronological server array as generic audit metadata;
  exact event property names have not been independently verified. Identified
  `eventType`, `severity`, and `code` values are localized. Remaining metadata,
  including reviewer/comment, old/new values and timestamps, stays backend data
  rather than being assigned a speculative typed event shape.
- Queue requests use `GET api/Documents/review/queue?facet=Pending&page=1&pageSize=20`.
  Position and J/K navigation use the complete filtered server queue through
  `GET api/Documents/{id}/review/neighbours?facet=Pending`, not a loaded-page index.
  A neighbours 404 means the document is outside that facet and disables navigation.
- Overlays normalize alternating X/Y polygons against the matching page's actual
  dimensions, independent of the backend unit name. Text spans refer only to
  unmodified `AnalysisContent`, never `ExtractedText`. Missing layout retains OCR
  fallback without applying incompatible offsets.
- Save sends category, suggested category, corrected raw/normalized field values,
  and the GUID `rowVersion` in one `PUT api/Documents/{id}/extraction`.
  Approve uses the same atomic PUT with numeric `decision=1`; finalized extractions
  are read-only. The category must be active, not deleted, and Approved.
- Reject opens a reason/comment dialog and posts the numeric reason (0-4),
  comment (maximum 2000 characters), and `rowVersion` to
  `POST api/Documents/{id}/extraction/reject`. Confirm field sends field IDs and
  the version to `POST api/Documents/{id}/extraction/confirm-fields`.
- Shortcuts are A approve, R reject, C confirm field, Ctrl+S save, and J/K
  next/previous. Dirty navigation requires confirmation. A 409 preserves drafts
  and offers a reload; successful empty 204 responses are distinct from notified
  API failures. Backend rule codes and named hint arguments use `LanguageService`.
- Auto-advance is persisted per user using existing user-setting endpoints.
  Approval uses `DocumentProcessing:LowConfidenceThreshold` (default `0.85`) and
  optional `DocumentProcessing:RequireLowConfidenceConfirmation` (default `false`).
  When required, low or unknown-confidence fields must be edited or confirmed.
  The backend owns queue-facet thresholds; display indicators use their framework
  default independently of approval policy. These are deployment settings, not
  extra user-visible options.
- `DocumentExtractionNotifications` uses the existing configured
  `/hubs/document-extractions` hub and listens for `ReceiveJobUpdate`,
  `DocumentReviewOutcome`, and `JobCompleted`. A supplied existing `jobId` query
  parameter joins that job group (bulk-review grid links retain its ID). The backend
  exposes job-scoped notifications, not a global queue subscription; without a known
  job ID, manual refresh and post-decision reload still work. Live count refreshes
  never overwrite unsaved field edits.
- The existing `/crm/documents/category` page is the category-proposal entry point;
  no unverified RA4-specific decision-card route is introduced.
- The review header shows the AI category decision card only when an open proposal's
  name matches the document's `SuggestedCategoryName` (case-insensitive). This is a
  temporary name-based link: the backend does not yet expose the proposed category ID
     on the extraction DTO. Replace the name match with an ID link once the backend provides it.
  - The proposal decision card loads active prebuilt models from `api/PrebuiltDocumentModel`
    for the accept form. The affected-document link opens `/crm/documents?categoryKey={proposalId}`;
    the Documents page filters extraction categories by that ID, which only matches
    when the backend uses the proposal ID as the category ID. Confirm this before release.
  - Reanalysis sends a frontend-generated `JobId` on `ResolveAiCategoryProposalDto` and shows
    a `JobUpdatePanel` before the request. Progress appears only if the backend accepts and
    uses this `JobId`; the backend contract must be confirmed.

- Stable upload error codes are localized; response bodies/provider details are
  never shown. Per-file success means the backend returned a persisted document
  ID, not that extraction succeeded. Failed files can be selected again; successful
  files are not automatically retried.
- Soft deletion in the service retains originals; permanent deletion cascades.
  Retention/cleanup policy is undecided. Signature checks are **not malware
  scanning**: production needs a scanning gate before uploaded files are trusted.

#### Document processing summaries

Expanding a Documents row loads `GET /api/Documents/{id}/processing-steps` and
`GET /api/Documents/{id}/extraction?includeSteps=true` on demand. The pipeline
shows persisted Upload, OCR, Classification, Analysis, and Review states, stage
durations, and localized failure feedback. Only the latest scan attempt is shown;
missing stages remain pending rather than inheriting an older attempt's results.

Up to four extracted key values use the backend field definitions and their
`IsKeyField`, `LabelKey`, and `SortOrder` settings. If definitions are absent, the
summary falls back to existing extracted fields. Review uses the approval state
and a 70% confidence boundary. Localization keys are registered through the
existing missing-localization flow, not through locale JSON files.

Rescan submits a job to `POST /api/Documents/scan`. The existing
`DocumentScanNotifications` job subscription refreshes mounted details without
resetting the grid. Open review uses the existing extraction review section;
Download uses the authenticated content endpoint. List metadata supplies category,
classification confidence, approval status, and the filterable `LastFailedStep`.
Deploy compatible processing and extraction services before using these controls.
Attempt retention, processing engines, and validation-hint generation remain
backend responsibilities; no original content is exposed through a public URL.

This frontend is part of an integrated system that spans C:\DEVQPDC\POC:

### **All Solutions**

| Location | Solution | Role | Connection |
|---|---|---|---|
| **Framework/ServiceAbstraction** | [ServiceAbstraction](../../Framework/ServiceAbstraction/README.md) | Backend abstraction | Framework for CRM Backend |
| **Framework/RazorClientComponents** | [RazorClientComponents](../../Framework/RazorClientComponents/README.md) | UI components | GenericGrid, GenericEdit, services |
| **CRM/backend** | [CRM Backend](../backend/README.md) | REST/gRPC API server | Data provider via HTTP |
| **CRM/Frontend** | **CRM Frontend** (this project) | Blazor UI | Consumes all above |

### Complete System Flow

\\\
User Browser
    ¦
    +-? LilyMassage (Blazor Server)
    ¦   • Contact-facing website
    ¦   • Service booking
    ¦   • Gallery & info
    ¦
    +-? DocumentNavi (Blazor Server)
        • Admin dashboard
        • Contact management
        • Product management
        • Order tracking

Both use:
    +- RazorClientComponents
    ¦  +- GenericGrid component
    ¦  +- GenericEdit component
    ¦  +- AuthenticationService
    ¦  +- LanguageService
    ¦  +- TokenAuthMessageHandler
    ¦
    +- CRM Backend (HTTP)
       • GET /api/contacts
       • POST /api/contacts
       • PUT /api/contacts/{id}
       • DELETE /api/contacts/{id}
       • CQRS queries for complex reads
       • SignalR for real-time updates
\\\

### Component Relationship

\\\
+----------------------------------+
¦   CRM Frontend (Blazor Server)   ¦
¦   • LilyMassage                  ¦
¦   • DocumentNavi                       ¦
+----------------------------------+
           ¦ imports NuGet
+----------?-----------------------+
¦  RazorClientComponents (Library) ¦
¦  • GenericGrid (IGridDataProvider)
¦  • GenericEdit                   ¦
¦  • AuthenticationService         ¦
¦  • CurrentUserService            ¦
¦  • LanguageService               ¦
¦  • TokenAuthMessageHandler       ¦
+----------------------------------+
           ¦ calls HTTP
+----------?-----------------------+
¦   CRM Backend (REST API)         ¦
¦   • /api/contacts               ¦
¦   • /api/products                ¦
¦   • /api/orders                  ¦
¦   • /hubs/orders (SignalR)       ¦
+----------------------------------+
           ¦ built on
+----------?-----------------------+
¦  ServiceAbstraction Framework    ¦
¦  • GenericController<T>          ¦
¦  • GenericService<T>             ¦
¦  • GenericRepository<T>          ¦
+----------------------------------+
\\\

### Data Flow: Viewing Contact List

\\\
1. User opens the DocumentNavi Contacts page
2. Blazor renders GenericGrid<Contact> component
3. GenericGrid.OnInitializedAsync()
   +- Calls: IGridDataProvider.GetAsync("contacts", filter, page, etc.)
4. ServiceHttpClient (IGridDataProvider)
   +- HTTP GET /api/contacts?filter=&page=1&pageSize=50
   +- Scoped request authorization attaches Bearer token
5. CRM Backend ContactsController.GetWithFilter()
   +- Calls: ContactService.GetWithFilterAsync()
   +- Uses: GenericService CRUD + filtering
   +- Returns: PaginatedResult<ReadContactDto>
6. GenericGrid renders
   +- Table with contact names, emails
   +- Sorting, filtering buttons
   +- Pagination controls
\\\

### Data Flow: Creating a Contact

\\\
1. User clicks \"New Contact\" button
2. Blazor renders GenericEdit modal
3. User fills form, clicks \"Save\"
4. GenericEdit.OnSubmitAsync()
   +- Validates local (required fields)
   +- HTTP POST /api/contacts
   +- Body: CreateContactDto
   +- Scoped request authorization attaches Bearer token
5. CRM Backend ContactsController.Create()
   +- CreateContactDto validated by FluentValidation
   +- Mapped to Contact entity
   +- Saved to database
   +- Returns: 201 Created + ReadContactDto
6. GenericEdit
   +- Closes modal
   +- Notifies GenericGrid to reload
7. GenericGrid reloads
   +- New contact appears in list
\\\

### Authentication & Token Flow

The earlier architecture diagrams are historical; their references to `TokenAuthMessageHandler` do not describe the current authenticated transport.

DocumentNavi uses Keycloak authorization code with PKCE. The `/login` page starts the host challenge at `/authentication/login`; Keycloak collects credentials. Tokens stay in a Data Protection-protected Redis ticket, and the browser receives an HttpOnly session cookie. The circuit-scoped provider acquires and refreshes access tokens for API and SignalR calls. Logout is an antiforgery-protected POST to `/authentication/logout`, which removes the local ticket and initiates Keycloak logout.

For authenticated deployments configure:

- `Keycloak:Authority` (HTTPS realm issuer), `Keycloak:ClientId`, and `Keycloak:ClientSecret` (from a secret provider).
- `ConnectionStrings:Redis` with TLS and authentication, and `DataProtection:KeyRingPath` pointing to a durable key ring shared by all instances. Protect the key ring at rest and use the same `DocumentNavi` Data Protection application name across instances.
- HTTPS API and SignalR origins. Configure the confidential Keycloak client for Standard Flow with S256 PKCE, the exact `/signin-oidc` callback and post-logout URI, and an API audience mapper matching the backend's audience.
- Trusted reverse-proxy forwarded headers and circuit affinity when required. Verify a real interactive circuit, Redis failover, Keycloak, and the API before deployment. Session revocation is not broadcast immediately to idle circuits or existing remote SignalR connections; an issued API token may remain valid until expiry.

The Visual Studio `Container (Dockerfile)` launch profile uses `https://localhost:32776` (HTTP: `http://localhost:32777`). Register `https://localhost:32776/signin-oidc` as a valid redirect URI and `https://localhost:32776/signout-callback-oidc` as a valid post-logout redirect URI for the Keycloak client. These settings apply to that launch profile only; other hosts and paths need their own exact URIs.

To run optimized Release binaries in the development container, select `Release` as the solution configuration and `Container (Dockerfile)` as the launch target in Visual Studio. The container profile keeps `APP_CONFIG_ENV=DockerDevelopment`, so `appsettings.DockerDevelopment.json` is loaded regardless of the build configuration. Visual Studio uses Fast container mode to build on the host and mount the Release output into the Dockerfile's base image; this is a development launch, not a published production image. The ASP.NET Core environment remains `Development`, independently of the Release build configuration.

`Auth:DisableAuth` is honored only in the ASP.NET Core `Development` environment, where the framework initializes the configured development user. The API must separately enable its own development bypass. In every other environment OIDC settings are required. Do not commit the client secret, Redis credential, or Data Protection keys. The configuration debug view is not logged because it can contain secrets.

Use the scoped `UserAuthenticatedHttpClient` for custom API calls; the factory-created `AuthenticatedClient` is only a transport and does not add a user token. Never place tokens in browser storage or URLs. The backend remains responsible for authorization and tenant resolution.

#### DocumentNavi Keycloak login theme

The [documentnavi theme](Keycloak/themes/documentnavi/login/theme.properties) extends Keycloak's `keycloak.v2` login theme. It adds DocumentNavi branding, purple accents, a compact card, responsive sizing, and light/dark colors. It inherits the standard login, registration, password reset, MFA, error pages, translations, and form handling instead of copying FreeMarker templates. The parent stylesheet is loaded before the [custom stylesheet](Keycloak/themes/documentnavi/login/resources/css/documentnavi.css).

The theme targets Keycloak **26.5.1** with PatternFly v5. Pin your Keycloak image version for repeatable deployments; check the theme again before upgrades. No Blazor framework, appsettings, hostname, client, redirect URI, network, or realm import changes are required.

**Docker Compose installation**

Add only this bind mount to the existing `keycloak` service's `volumes` list. Keep the existing data and realm-import mounts unchanged:

```yaml
services:
  keycloak:
    volumes:
      # Add this entry alongside your existing volumes.
      - type: bind
        source: 'C:\dotnet\Services\DocumentNaviClient\Keycloak\themes\documentnavi'
        target: /opt/keycloak/themes/documentnavi
        read_only: true
```

This is an additional service setting, not a replacement Compose file. The source must exist on the Docker host. For another server, copy the `documentnavi` folder there and adjust only the source path. Do not mount over the entire `/opt/keycloak/themes` directory. The theme belongs in the **Keycloak** container, not the DocumentNavi Dockerfile.

From the directory containing your existing Compose file, recreate only Keycloak so Docker applies the new mount:

```powershell
docker compose up -d --no-deps --force-recreate keycloak
```

Use your usual Compose `-f` options if your setup uses multiple files. Restarting Keycloak temporarily interrupts authentication; no data volume needs to be removed.

**Activate in the Admin Console**

1. Open the existing Keycloak Admin Console and select the application realm, **myapp**, not `master`.
2. Open **Realm settings > Themes**.
3. Set **Login theme** to **documentnavi** and save. Leave Account, Admin, and Email themes unchanged.
4. Check **Clients > your DocumentNavi client > Settings > Login settings > Login theme**. If a client-specific override exists, select **documentnavi** there too, or remove that override to inherit the realm theme.
5. Open DocumentNavi in a private browser window and click Login. Existing SSO sessions can skip the login form.

If the theme is not listed, verify the mount: `/opt/keycloak/themes/documentnavi/login/theme.properties` must exist in the container. Realm startup import does not update an already-existing realm; activate the theme in the Admin Console instead of relying on reimport. To revert, select the previous login theme and save.

**Registration, language, and dark mode**

- Keycloak's registration link appears only when **Realm settings > Login > User registration** is enabled. Enable it only if self-registration is intended. This theme does not change DocumentNavi's existing `/register` page or its registration implementation.
- Password reset requires the realm's Forgot password option and working email settings. The theme does not enable these features or bypass authentication requirements.
- Keycloak uses its own translations, not the Blazor `LanguageService`. Enable internationalization and choose supported languages under **Realm settings > Localization** if a language selector is wanted.
- Dark mode follows the browser/operating-system preference when enabled for the realm; it is not synchronized with DocumentNavi's manually selected theme or its browser storage across origins. The inherited Keycloak theme controls the language selector and dark-mode detection.
- For branding changes, edit the [logo](Keycloak/themes/documentnavi/login/resources/img/documentnavi.svg) or custom stylesheet. No external fonts or JavaScript are added. The logo appears above the existing realm name/display name; the realm identity and issuer are unchanged.

**Theme development only**

To see edits without theme caching, temporarily append the following options to the existing `start-dev --import-realm` command:

```text
--spi-theme--static-max-age=-1 --spi-theme--cache-themes=false --spi-theme--cache-templates=false
```

Recreate the service after changing its command. Remove these options for production and keep normal theme caching enabled. After deploying edits with caching enabled, restart Keycloak and hard-refresh the browser; if compressed theme assets remain stale, follow the cache-clearing procedure in the [official theme guide](https://www.keycloak.org/ui-customization/themes).

\\\
8. Framework clients attach the current session token to API requests:
   +- Scoped request authorization adds: Authorization: Bearer {token}
9. CRM Backend validates token
   +- Creates ICurrentUser context
   +- Available to services: CreatedBy, permissions checks
\\\

### Multi-Language Flow

\\\
1. LanguageService detects browser language: \"en-US\"
2. HTTP GET /api/localization/bundle/en-US (CRM Backend)
   +- GetCultureBundleQuery (CQRS)
   +- Returns: Dictionary<string, string>
3. LanguageService caches result (configurable TTL)
4. UI uses: LanguageService[\"Contact.Title\"] ? \"Contacts\"
5. User switches language
   +- LanguageService fetches new bundle
   +- UI updates (component refresh)
6. Admins update translations in backend
   +- LocalizationEntry table
   +- Cache invalidates
   +- Next request gets updated bundle
\\\

---

## ?? Projektstruktur

\\\
RazorApp/
+-- LilyMassage/                           # Hauptprojekt: Massagesalon-Website
¦   +-- Components/                        # Blazor Komponenten
¦   ¦   +-- Pages/                        # Seiten-Komponenten
¦   ¦   +-- App.razor                     # Root-Komponente
¦   +-- Services/                          # Business Logic Services
¦   ¦   +-- AuthenticationService.cs       # Authentifizierung & Login
¦   ¦   +-- CurrentUserService.cs          # User State Management
¦   ¦   +-- LanguageService.cs             # i18n & Übersetzungen
¦   ¦   +-- TokenAuthMessageHandler.cs     # Bearer Token für API-Calls
¦   +-- ServiceExtensions/                 # Extension Methods (Clean Startup)
¦   ¦   +-- ServiceRegistration.cs         # DI-Registrierung
¦   ¦   +-- ApplicationBootstrap.cs        # Middleware-Pipeline
¦   +-- Models/                            # DTOs & Data Models
¦   +-- Configuration/                     # Konfigurationsklassen
¦   ¦   +-- HttpClientsOptions.cs          # Type-safe HTTP-Client-Config
¦   +-- Program.cs                         # Entry Point (15 Zeilen!)
¦   +-- appsettings.json                   # Produktions-Config
¦   +-- appsettings.Development.json       # Development-Config
¦
+-- DocumentNavi/                                # Test-Projekt: UI Components & Dashboard
¦   +-- Components/                        # Blazor Komponenten
¦   +-- Services/                          # Business Logic Services
¦   +-- ServiceExtensions/                 # Extension Methods
¦   +-- Models/                            # DTOs & Data Models
¦   +-- Configuration/                     # Konfigurationsklassen
¦   +-- Program.cs                         # Entry Point
¦   +-- appsettings.json                   # Produktions-Config
¦   +-- appsettings.Development.json       # Development-Config
¦
+-- README.md                              # Dieses Dokument
+-- LICENSE                                # MIT Lizenz
+-- RazorApp.sln                           # Solution File
\\\

## ?? Anforderungen

### System-Anforderungen

### SQL Helpers
## Insert translation keys
insert into crm.LOCALIZATIONENTRIES values (NEWID(), <Key>, 'de-DE', <Value>, 1, <TenantID>, 0, GETDATE(), 'admin', null, null, <Comment>, 32)