# Composition Root & Dependency Injection Container

> "Composition Root là nơi DUY NHẤT trong ứng dụng biết cách nối các thành phần lại với nhau."
> — Mark Seemann, "Dependency Injection in .NET"

## Vấn đề: Ai tạo ra ai?

Sau khi áp dụng DIP, mọi class đều nhận dependency qua constructor:

```csharp
public class SprintReportService
{
    public SprintReportService(IJiraClient jiraClient) { ... }
}

public class JiraServerClient : IJiraClient
{
    public JiraServerClient(HttpClient http, IOptions<JiraSettings> settings, ILogger logger) { ... }
}
```

Nhưng AI tạo ra `SprintReportService`? Ai tạo `JiraServerClient` với đúng `HttpClient`, `JiraSettings`?

Nếu tự làm thủ công:

```csharp
// ❌ Tạo thủ công — rối, khó maintain
var settings = Options.Create(new JiraSettings { BaseUrl = "...", ... });
var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger<JiraServerClient>();
var httpClient = new HttpClient();
var jiraClient = new JiraServerClient(httpClient, settings, logger);
var reportService = new SprintReportService(jiraClient);
var reportGenerator = new ConsoleReportGenerator();

var report = await reportService.GetActiveSprintReportAsync(1);
var output = await reportGenerator.GenerateAsync(report);
```

Mỗi khi thêm dependency mới, anh phải sửa đoạn code tạo thủ công này. Với ứng dụng lớn (30+ class), đây là nightmare.

## Giải pháp: DI Container

.NET có sẵn DI Container trong `Microsoft.Extensions.DependencyInjection`. Anh chỉ cần khai báo "interface X → dùng class Y", container tự tạo đúng object khi cần.

```csharp
// ✅ File: Console/Program.cs — Composition Root

var services = new ServiceCollection();

// Khai báo: "Khi cần IJiraClient, tạo JiraServerClient"
services.AddHttpClient<IJiraClient, JiraServerClient>();

// Khai báo: "Khi cần IReportGenerator, tạo ConsoleReportGenerator"
services.AddTransient<IReportGenerator, ConsoleReportGenerator>();

// Khai báo: "Khi cần SprintReportService, tạo nó (auto-inject IJiraClient)"
services.AddTransient<SprintReportService>();

// Build container
var provider = services.BuildServiceProvider();

// Lấy service — container TỰ ĐỘNG tạo đúng dependency chain
var reportService = provider.GetRequiredService<SprintReportService>();
// Container tự tạo: HttpClient → JiraServerClient → SprintReportService
```

## Service Lifetime: Transient vs Scoped vs Singleton

Khi đăng ký service, anh chọn "thời gian sống" của nó:

```csharp
// Transient: Mỗi lần request → tạo instance MỚI
services.AddTransient<IReportGenerator, ConsoleReportGenerator>();
// Dùng khi: class nhẹ, không có state, không giữ resource

// Scoped: Mỗi "scope" (VD: 1 HTTP request) → dùng CÙNG instance
services.AddScoped<SprintReportService>();
// Dùng khi: cần chia sẻ state trong 1 request (quan trọng ở giai đoạn 2 Web API)

// Singleton: Toàn bộ app → CHỈ 1 instance
services.AddSingleton<JiraSettings>();
// Dùng khi: configuration, cache, connection pool
```

**Chọn sai lifetime → bug khó tìm.** Quy tắc an toàn:

| Loại service | Recommend lifetime | Lý do |
|---|---|---|
| Configuration (JiraSettings) | Singleton | Đọc 1 lần, dùng suốt |
| HttpClient (qua IHttpClientFactory) | Transient (container quản lý pool) | Tránh socket exhaustion |
| Business logic (SprintReportService) | Transient hoặc Scoped | Không có shared state |
| Report generators | Transient | Nhẹ, không giữ resource |

## Đọc hiểu Program.cs trong project

```csharp
private static IServiceCollection ConfigureServices()
{
    // 1. Đọc cấu hình từ file
    var configuration = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false)
        .AddJsonFile("appsettings.Development.json", optional: true)  // Override cho dev
        .AddEnvironmentVariables(prefix: "JIRA_")  // Có thể dùng env var
        .Build();

    var services = new ServiceCollection();

    // 2. Đăng ký Logging
    services.AddLogging(builder =>
    {
        builder.AddConfiguration(configuration.GetSection("Logging"));
        builder.AddConsole();
    });

    // 3. Bind cấu hình → JiraSettings object
    // Khi class nào cần IOptions<JiraSettings>, container tự inject
    services.Configure<JiraSettings>(configuration.GetSection("Jira"));

    // 4. Đăng ký HttpClient + IJiraClient
    // AddHttpClient quản lý HttpClient lifecycle (tránh socket leak)
    services.AddHttpClient<IJiraClient, JiraServerClient>();

    // 5. Đăng ký business services
    services.AddTransient<SprintReportService>();
    services.AddTransient<IReportGenerator, ConsoleReportGenerator>();

    return services;
}
```

**Tại sao dùng `AddHttpClient` thay vì `new HttpClient()`?**

`HttpClient` có vấn đề nổi tiếng: nếu tạo mới mỗi lần gọi API, socket không được giải phóng ngay → gây socket exhaustion. `IHttpClientFactory` (mà `AddHttpClient` dùng bên trong) quản lý connection pool tự động.

## Composition Root là gì chính xác?

Composition Root = nơi DUY NHẤT trong app biết về TẤT CẢ các layer.

```
┌─────────────────────────────────────────────────┐
│ Program.cs (Composition Root)                    │
│                                                  │
│  Biết về Core:    SprintReportService            │
│                   IJiraClient                    │
│                   IReportGenerator               │
│                   ConsoleReportGenerator         │
│                                                  │
│  Biết về Infra:   JiraServerClient               │
│                   JiraSettings                   │
│                                                  │
│  NỐI chúng lại:                                  │
│  IJiraClient ←→ JiraServerClient                 │
│  IReportGenerator ←→ ConsoleReportGenerator      │
└─────────────────────────────────────────────────┘
```

**Quy tắc:** Ngoài Composition Root, KHÔNG class nào khác được `new` dependency trực tiếp. Mọi dependency đều đến từ constructor injection.

## Thay đổi implementation chỉ ở 1 chỗ

Khi chuyển sang giai đoạn 2, 3 — anh chỉ sửa Composition Root:

```csharp
// Giai đoạn 1: Console app
services.AddTransient<IReportGenerator, ConsoleReportGenerator>();

// Giai đoạn 2: Thêm JSON format
services.AddTransient<IReportGenerator, JsonReportGenerator>();

// Giai đoạn 3: Thêm AI insights
services.AddTransient<IReportGenerator, AiEnhancedReportGenerator>();

// Chuyển từ Jira Server sang Jira Cloud
services.AddHttpClient<IJiraClient, JiraCloudClient>();
```

Toàn bộ business logic trong `SprintReportService` — KHÔNG ĐỔI.

## Configuration Pattern: Options

Trong project, cấu hình Jira được inject qua `IOptions<JiraSettings>`:

```csharp
// appsettings.json
{
  "Jira": {
    "BaseUrl": "https://jira.kohyoung.com",
    "StoryPointField": "customfield_10016",
    "DefaultBoardId": 123
  }
}

// Đăng ký:
services.Configure<JiraSettings>(configuration.GetSection("Jira"));

// Sử dụng trong JiraServerClient:
public JiraServerClient(HttpClient http, IOptions<JiraSettings> settings, ...)
{
    _settings = settings.Value;
    // _settings.BaseUrl → "https://jira.kohyoung.com"
}
```

**Tại sao không đọc config trực tiếp?**
- Testable: trong unit test, inject `Options.Create(new JiraSettings { ... })`
- Type-safe: compiler kiểm tra property name
- Centralized: đổi config ở 1 file, tất cả class nhận giá trị mới

## Bài tập thực hành

1. **Đọc `Program.cs`:** Liệt kê tất cả các service được đăng ký. Với mỗi service, xác định lifetime (Transient/Scoped/Singleton).

2. **Thử thay đổi:** Tạo `JsonReportGenerator` (từ bài tập tutorial 03), đăng ký trong `Program.cs`, chạy app và xem output đổi.

3. **Thêm command-line option:** Cho phép user chọn format:
   ```bash
   dotnet run -- --format console  # Mặc định
   dotnet run -- --format json     # JSON output
   ```
   Gợi ý: đăng ký cả 2 generators, dùng `Func<string, IReportGenerator>` factory.

4. **Suy nghĩ:** Tại sao `appsettings.Development.json` nằm trong `.gitignore`? Điều gì xảy ra nếu anh commit file này lên Bitbucket?

> **Đáp án câu 4:** File chứa credentials (username, password/token). Nếu commit → bất kỳ ai có access repo đều thấy credentials Jira. Đây là lỗi bảo mật nghiêm trọng. Luôn dùng `.gitignore` hoặc environment variables cho secrets.

---

**Đọc tiếp:** [05-unit-testing-with-mocks.md](./05-unit-testing-with-mocks.md) — Viết test không cần Jira server
