# Contributing Guide

Danke dass Sie zu **RazorApp** beitragen möchten! 🎉

Diese Richtlinien helfen uns dabei, Code von hoher Qualität zu erhalten und eine positive Contributor-Community zu pflegen.

## 📋 Inhaltsverzeichnis

- [Code of Conduct](#code-of-conduct)
- [Wie kann ich beitragen?](#wie-kann-ich-beitragen)
- [Development Setup](#development-setup)
- [Coding Standards](#coding-standards)
- [Commit Guidelines](#commit-guidelines)
- [Pull Request Prozess](#pull-request-prozess)
- [Reporting Bugs](#reporting-bugs)
- [Feature Requests](#feature-requests)

## 🤝 Code of Conduct

### Unsere Verpflichtung
Wir sind verpflichtet, eine offene, respektvolle und inklusive Umgebung zu schaffen.

### Verhaltensregeln
- ✅ Respektvolle und sachliche Kommunikation
- ✅ Verschiedene Perspektiven willkommen
- ✅ Fokus auf das Problem, nicht die Person
- ❌ Belästigung oder Diskriminierung nicht toleriert
- ❌ Trolling oder beleidigende Sprache nicht akzeptiert

### Konsequenzen
Bei Verstößen gegen unseren Code of Conduct wird das Verhalten eingestellt oder der Contributer kann vom Projekt ausgeschlossen werden.

## 🚀 Wie kann ich beitragen?

### 1. Bug Reports
- Ein Bug gefunden? → [GitHub Issues](https://github.com/ManuelSteeb-maker/RazorApp/issues/new?template=bug_report.md)
- Bitte detaillierte Reproduktionsschritte angeben

### 2. Feature Requests
- Neue Idee? → [GitHub Issues](https://github.com/ManuelSteeb-maker/RazorApp/issues/new?template=feature_request.md)
- Erklären Sie den Use-Case und Nutzen

### 3. Code Contributions
- Code verbessern? → [Pull Requests](https://github.com/ManuelSteeb-maker/RazorApp/pulls)
- Siehe [Pull Request Prozess](#pull-request-prozess)

### 4. Dokumentation
- Dokumentation verbessern? → Pull Request mit Änderungen
- Typos und Fehler korrigieren

### 5. Tests
- Test Coverage erhöhen? → Unit & Integration Tests willkommen
- Siehe [Testing](#testing-guidelines)

## 🔧 Development Setup

### Voraussetzungen
```bash
# .NET 10 SDK
dotnet --version

# Git
git --version

# Optional: Visual Studio 2022
# oder VS Code + C# Extension
```

### Repository klonen
```bash
git clone https://github.com/ManuelSteeb-maker/RazorApp.git
cd RazorApp
```

### Branch erstellen
```bash
# Von develop Branch
git checkout -b feature/meine-feature
# oder
git checkout -b bugfix/bug-name
```

### Abhängigkeiten installieren
```bash
dotnet restore
```

### Projekt starten
```bash
cd LilyMassage
dotnet run
```

Öffnen Sie: `https://localhost:7144`

## 📝 Coding Standards

### C# Stil-Richtlinien

#### Naming Conventions
```csharp
// Public classes
public class MyService { }

// Public methods
public void PublicMethod() { }

// Private methods (camelCase)
private void _privateMethod() { }

// Constants (UPPER_SNAKE_CASE)
private const string API_BASE_URL = "https://api.example.com";

// Properties
public string PropertyName { get; set; }

// Local variables (camelCase)
var localVariable = "value";

// Parameters (camelCase)
public void Method(string parameterName) { }
```

#### Comments & Documentation
```csharp
/// <summary>
/// Kurze Beschreibung der Methode.
/// </summary>
/// <param name="parameter">Beschreibung des Parameters.</param>
/// <returns>Beschreibung des Rückgabewerts.</returns>
/// <remarks>
/// Zusätzliche Informationen falls nötig.
/// </remarks>
public string MyMethod(string parameter)
{
    // Inline-Kommentar nur für komplexe Logik
    return parameter;
}
```

#### Code Style
```csharp
// ✅ Richtig: Klare Struktur
public class GoodExample
{
    private readonly IService _service;

    public GoodExample(IService service)
    {
        _service = service;
    }

    public async Task DoSomethingAsync()
    {
        var result = await _service.GetDataAsync();
        return result;
    }
}

// ❌ Falsch: Unklare Struktur
public class BadExample
{
    public async Task DoSomethingAsync()
    {
        var x = await GetDataAsync();
        return x;
    }
}
```

### Blazor Component Standards
```csharp
// ✅ Gut strukturierte Component
public partial class MyComponent : ComponentBase
{
    /// <summary>
    /// Cascade parameter for parent communication.
    /// </summary>
    [CascadingParameter]
    public MainLayout? MainLayout { get; set; }

    /// <summary>
    /// Service injected via dependency injection.
    /// </summary>
    [Inject]
    private IMyService MyService { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        // Initialization logic
    }

    private async Task OnClickAsync()
    {
        // Event handler
    }
}
```

### Dependency Injection Best Practices
```csharp
// ✅ Richtig: Constructor Injection
public class GoodService
{
    private readonly ILogger<GoodService> _logger;
    private readonly IConfiguration _config;

    public GoodService(ILogger<GoodService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }
}

// ❌ Falsch: Service Locator Pattern
public class BadService
{
    private readonly IServiceProvider _serviceProvider;

    public BadService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
}
```

### Performance Guidelines
```csharp
// ✅ Gut: Async/Await für I/O
public async Task<Data> GetDataAsync()
{
    using var client = new HttpClient();
    return await client.GetAsAsync<Data>("/api/data");
}

// ❌ Schlecht: Blocking Calls
public Data GetData()
{
    using var client = new HttpClient();
    return client.GetAsJsonAsync<Data>("/api/data").Result; // ⚠️ Deadlock!
}
```

## 📋 Commit Guidelines

Wir folgen den [Conventional Commits](https://www.conventionalcommits.org/) Standards.

### Format
```
<type>(<scope>): <subject>

<body>

<footer>
```

### Types
- `feat`: Neue Feature
- `fix`: Bugfix
- `docs`: Dokumentation
- `style`: Formatierung (keine Logic-Änderung)
- `refactor`: Code-Umstrukturierung
- `perf`: Performance-Optimierung
- `test`: Tests hinzufügen/ändern
- `chore`: Build, Dependencies

### Beispiele
```bash
# Feature
git commit -m "feat(auth): add password reset functionality"

# Bugfix
git commit -m "fix(http): handle timeout errors correctly"

# Documentation
git commit -m "docs: update API documentation"

# Refactor
git commit -m "refactor(services): extract language service logic"
```

### Best Practices
- ✅ Beschreibende Commit-Messages
- ✅ Atomare Commits (ein Thema pro Commit)
- ✅ Englische Commit-Messages
- ✅ Imperativ ("add" statt "added" oder "adds")
- ✅ Erste Zeile max. 50 Zeichen

## 🔄 Pull Request Prozess

### Vor dem PR
1. [ ] Feature Branch von `develop` erstellen
2. [ ] Code lokal testen
3. [ ] Code formatieren: `dotnet format`
4. [ ] Tests ausführen: `dotnet test`
5. [ ] Dokumentation aktualisiert

### PR erstellen
1. [ ] Title: Aussagekräftig & kurz
2. [ ] Description: Was wurde geändert, warum?
3. [ ] Screenshots (falls UI-Änderung)
4. [ ] Related Issues verlinken: `Closes #123`

### PR Template
```markdown
## Description
Kurze Beschreibung der Änderungen.

## Type of Change
- [ ] Bug fix
- [ ] New feature
- [ ] Breaking change
- [ ] Documentation update

## Testing
Wie wurde die Änderung getestet?

## Checklist
- [ ] Code folgt Style-Richtlinien
- [ ] Tests geschrieben/aktualisiert
- [ ] Dokumentation aktualisiert
- [ ] Keine Breaking Changes ohne Discussion
```

### Nach PR-Erstellung
1. [ ] Code Review durchlaufen
2. [ ] Feedback einarbeiten
3. [ ] CI/CD Pipelines grün
4. [ ] Mindestens 1 Approval
5. [ ] Mit develop mergen

## 🐛 Reporting Bugs

### Issue Template verwenden
Nutzen Sie das [Bug Report Template](https://github.com/ManuelSteeb-maker/RazorApp/issues/new?template=bug_report.md)

### Mindestanforderungen
- **Title**: Kurze Zusammenfassung
- **Environment**: OS, .NET Version, Browser
- **Steps to Reproduce**: Genaue Reproduktionsschritte
- **Expected Behavior**: Was sollte passieren
- **Actual Behavior**: Was passiert tatsächlich
- **Screenshots**: Falls relevant
- **Logs**: Error messages, Stack traces

### Beispiel Bug Report
```markdown
## Description
Beim Login mit falschen Credentials bleibt die Seite hängen.

## Environment
- OS: Windows 11
- .NET: 10.0
- Browser: Chrome 120
- LilyMassage v1.0.0

## Steps to Reproduce
1. Zur Login-Seite navigieren
2. Falsche Credentials eingeben
3. Login-Button klicken

## Expected Behavior
Fehlerbenachrichtigung anzeigen

## Actual Behavior
Seite wird grau, keine Fehlermeldung

## Logs
```
System.InvalidOperationException: Request timeout
  at AuthenticationService.LoginAsync()
```
```

## 💡 Feature Requests

### Feature Request Template verwenden
Nutzen Sie das [Feature Request Template](https://github.com/ManuelSteeb-maker/RazorApp/issues/new?template=feature_request.md)

### Mindestanforderungen
- **Title**: Was ist die Feature?
- **Motivation**: Warum ist dies nötig?
- **Solution**: Wie würde die Lösung aussehen?
- **Examples**: Concrete Beispiele

### Beispiel Feature Request
```markdown
## Feature
Multi-factor Authentication (MFA)

## Motivation
Um Benutzerkonten sicherer zu machen.

## Proposed Solution
- TOTP (Time-based One-Time Password) via Google Authenticator
- Backup-Codes für Account Recovery
- UI zum Aktivieren/Deaktivieren

## Examples
- Nach Login: 2FA Code eingeben
- Dashboard: "Enable 2FA" Setting
```

## 📖 Testing Guidelines

### Unit Tests
```csharp
[TestClass]
public class AuthenticationServiceTests
{
    private Mock<IHttpClientFactory> _httpFactoryMock;
    private AuthenticationService _service;

    [TestInitialize]
    public void Setup()
    {
        _httpFactoryMock = new Mock<IHttpClientFactory>();
        _service = new AuthenticationService(_httpFactoryMock.Object);
    }

    [TestMethod]
    public async Task LoginAsync_WithValidCredentials_ReturnsToken()
    {
        // Arrange
        var credentials = new Credentials { UserName = "test", Password = "pass" };

        // Act
        var result = await _service.LoginAsync(credentials);

        // Assert
        Assert.IsNotNull(result);
    }
}
```

### Integration Tests
```csharp
[TestClass]
public class LoginPageTests
{
    private WebApplicationFactory<Program> _factory;

    [TestInitialize]
    public void Setup()
    {
        _factory = new WebApplicationFactory<Program>();
    }

    [TestMethod]
    public async Task LoginPage_Loads_SuccessfullyAsync()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/login");
        Assert.AreEqual(System.Net.HttpStatusCode.OK, response.StatusCode);
    }
}
```

### Test Coverage
Mindestens **80% Code Coverage** für:
- Services
- Business Logic
- Critical Paths

## 📞 Support

Fragen zum Contributing?
- Discord: [Invite Link](https://discord.gg/example)
- Discussions: [GitHub Discussions](https://github.com/ManuelSteeb-maker/RazorApp/discussions)
- Email: contact@example.com

---

**Vielen Dank dass Sie zu RazorApp beitragen!** 🙏
