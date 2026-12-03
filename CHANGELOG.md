# Changelog

Alle wesentlichen Änderungen an diesem Projekt sind in dieser Datei dokumentiert.

Das Format basiert auf [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
und dieses Projekt folgt [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Geplant
- [ ] Unit Tests für Services
- [ ] Integration Tests für API-Calls
- [ ] PWA (Progressive Web App) Support
- [ ] Offline-Mode
- [ ] Dark Mode Support
- [ ] Analytics Integration
- [ ] Email-Notifications
- [ ] Admin Dashboard erweitern

## [1.0.0] - 2024-01-XX

### Added
- ✅ **Zwei Blazor Server Anwendungen**: LilyMassage & TestUI
- ✅ **Clean Architecture Pattern**
  - Service Extensions für saubere Dependency Injection
  - Separation of Concerns (Services, Models, Components)
  - Extension Methods statt monolithischer Program.cs
- ✅ **Type-safe HTTP-Client Konfiguration**
  - `HttpClientsOptions` Konfigurationsklasse
  - Konfigurierbare URLs via `appsettings.json`
  - Support für Production und Development Umgebungen
- ✅ **Authentifizierung & Autorisierung**
  - JWT Bearer Token Support
  - Keycloak SSO Integration
  - Token-basierte API-Authentifizierung
  - Rollenbasierte Zugriffskontrolle (RBAC)
- ✅ **Internationalisierung (i18n)**
  - Multi-language Support (Deutsch, Chinesisch)
  - Dynamisches Sprachenwechsel
  - Vollständige Übersetzungen
- ✅ **Umfassende Dokumentation**
  - XML-Dokumentations-Kommentare für alle public APIs
  - IntelliSense Support in Visual Studio
  - Detailliertes README.md
  - CHANGELOG.md für Versionsverlauf
- ✅ **Security Features**
  - HTTPS/TLS Unterstützung
  - Certificate Pinning (Thumbprint Validation)
  - HSTS (HTTP Strict Transport Security)
  - CSRF Protection (Anti-forgery)
- ✅ **Docker Support**
  - Dockerfile für Containerisierung
  - Docker-ready Konfiguration
  - Multi-stage Build für optimale Images
- ✅ **Developer Experience**
  - Hot Reload Support
  - Development & Production Configurations
  - Clean Code & Formatting Standards

### Changed
- **Program.cs Refactoring**: Von 130+ Zeilen auf 15 Zeilen durch Service Extensions
- **HTTP-Client Konfiguration**: Hardcoded URLs → appsettings-based Configuration
- **Service Registration**: Zentrale Registrierung in `ServiceRegistration` Extension

### Deprecated
- N/A (Erstveröffentlichung)

### Removed
- N/A (Erstveröffentlichung)

### Fixed
- N/A (Erstveröffentlichung)

### Security
- ✅ Bearer Token für API-Authentifizierung
- ✅ Certificate Validation in Production
- ✅ Secure Token Storage (localStorage mit Cleanup)

## Versionierungsschema

Dieses Projekt folgt **Semantic Versioning** (MAJOR.MINOR.PATCH):

- **MAJOR**: Breaking Changes, größere Überarbeitungen
- **MINOR**: Neue Features (abwärtskompatibel)
- **PATCH**: Bugfixes und kleine Verbesserungen

### Beispiele
- `1.0.0` → `1.1.0`: Neue Feature hinzugefügt
- `1.1.0` → `1.1.1`: Bugfix
- `1.1.1` → `2.0.0`: Breaking Change

## Release Process

### Vor einem Release
1. [ ] Alle Tests grün
2. [ ] Code Review durchgeführt
3. [ ] Dokumentation aktualisiert
4. [ ] CHANGELOG.md aktualisiert
5. [ ] Version in `.csproj` Dateien erhöht

### Release
1. [ ] Tag erstellen: `git tag v1.0.0`
2. [ ] Tag pushen: `git push --tags`
3. [ ] GitHub Release erstellen
4. [ ] Release Notes veröffentlichen
5. [ ] NuGet Package hochladen (falls zutreffend)

### Nach einem Release
1. [ ] Develop Branch mit Main mergen
2. [ ] Version auf nächste SNAPSHOT erhöhen

## Kontakt

Bei Fragen zum Changelog:
- GitHub Issues: https://github.com/ManuelSteeb-maker/DocumentNaviClient/issues
- Discussions: https://github.com/ManuelSteeb-maker/DocumentNaviClient/discussions

---

**Hinweis**: Dieses Changelog wird mit jeder Version aktualisiert.
