# Dependency Inversion Principle (DIP)

> "Module cấp cao không nên phụ thuộc vào module cấp thấp. Cả hai nên phụ thuộc vào abstraction (interface)."
> — Robert C. Martin

## Hiểu qua ví dụ thực tế

Hãy tưởng tượng anh là quản lý team 30 dev. Anh cần báo cáo hàng tuần. Anh không trực tiếp vào Jira kéo từng issue — anh nói với team lead: "Gửi tôi số liệu sprint này."

Anh không quan tâm team lead dùng Jira, Excel, hay viết tay — miễn là anh nhận được đúng format số liệu cần. **Anh (module cấp cao) phụ thuộc vào "khả năng cung cấp số liệu" (abstraction), không phải vào cách cụ thể team lead lấy số liệu (implementation).**

Đó chính là Dependency Inversion.

## Vấn đề: Phụ thuộc trực tiếp vào implementation

```csharp
// ❌ VI PHẠM DIP — SprintReportService phụ thuộc trực tiếp vào JiraServerClient
public class SprintReportService
{
    private readonly JiraServerClient _jiraClient;  // ← Phụ thuộc class cụ thể

    public SprintReportService()
    {
        // Tự tạo dependency — tight coupling
        _jiraClient = new JiraServerClient(
            new HttpClient(),
            "https://jira.kohyoung.com",
            "username",
            "password"
        );
    }

    public async Task<SprintReport> GetActiveSprintReportAsync(int boardId)
    {
        var issues = await _jiraClient.GetSprintIssuesAsync(sprintId);
        // Tổng hợp report...
    }
}
```

**Vấn đề thực tế:**

1. **Không test được:** Để chạy unit test, anh cần Jira server thật đang chạy. Test chậm và không ổn định.
2. **Không đổi được:** Nếu công ty chuyển từ Jira Server sang Jira Cloud (API khác hoàn toàn), anh phải sửa `SprintReportService` — dù logic tổng hợp report không thay đổi.
3. **Không dùng lại được:** Muốn dùng `SprintReportService` với Azure DevOps thay vì Jira? Phải viết lại class.

## Giải pháp: Phụ thuộc vào Interface

```csharp
// ✅ ÁP DỤNG DIP — Phụ thuộc vào abstraction (interface)

// Bước 1: Core layer ĐỊNH NGHĨA interface (contract)
// File: Core/Interfaces/IJiraClient.cs
public interface IJiraClient
{
    Task<IEnumerable<Sprint>> GetSprintsAsync(int boardId, string? state = null);
    Task<IEnumerable<JiraIssue>> GetSprintIssuesAsync(int sprintId);
}

// Bước 2: Core layer SỬ DỤNG interface — không biết ai implement
// File: Core/Services/SprintReportService.cs
public class SprintReportService
{
    private readonly IJiraClient _jiraClient;  // ← Interface, không phải class cụ thể

    // Nhận dependency từ bên ngoài (Constructor Injection)
    public SprintReportService(IJiraClient jiraClient)
    {
        _jiraClient = jiraClient ?? throw new ArgumentNullException(nameof(jiraClient));
    }

    public async Task<SprintReport> GetActiveSprintReportAsync(int boardId)
    {
        // Gọi qua interface — không biết đằng sau là Jira Server, Cloud, hay mock
        var sprints = await _jiraClient.GetSprintsAsync(boardId, state: "active");
        // ...
    }
}

// Bước 3: Infrastructure layer IMPLEMENT interface
// File: Infrastructure/JiraApi/JiraServerClient.cs
public class JiraServerClient : IJiraClient  // ← Implement interface từ Core
{
    private readonly HttpClient _httpClient;

    public async Task<IEnumerable<JiraIssue>> GetSprintIssuesAsync(int sprintId)
    {
        // Chi tiết cụ thể: HTTP call, JSON parse, pagination...
    }
}

// Bước 4: Program.cs NỐI chúng lại (Composition Root)
services.AddHttpClient<IJiraClient, JiraServerClient>();
// Câu lệnh này nói: "Khi ai đó cần IJiraClient, hãy tạo JiraServerClient"
```

## Hình dung dependency flow

```
TRƯỚC (vi phạm DIP):
┌───────────────────┐      ┌────────────────────┐
│ SprintReportService│─────→│  JiraServerClient   │
│   (cấp cao)       │      │  (cấp thấp)        │
└───────────────────┘      └────────────────────┘
Module cấp cao PHỤ THUỘC vào module cấp thấp.
→ Sửa JiraServerClient có thể ảnh hưởng SprintReportService.

SAU (áp dụng DIP):
┌───────────────────┐      ┌──────────────┐
│ SprintReportService│─────→│  IJiraClient  │ ← Interface nằm trong Core
│   (cấp cao)       │      │  (abstraction)│
└───────────────────┘      └──────┬───────┘
                                  │
                                  │ implement
                                  │
                           ┌──────┴───────────┐
                           │ JiraServerClient  │ ← Nằm trong Infrastructure
                           │ (cấp thấp)       │
                           └──────────────────┘

Cả hai đều PHỤ THUỘC vào abstraction (IJiraClient).
→ Có thể thay JiraServerClient bằng bất kỳ class nào implement IJiraClient.
```

## Tại sao Interface nằm trong Core, không phải Infrastructure?

Đây là điểm nhiều người nhầm. Hãy nhìn cấu trúc project:

```
Core/
  Interfaces/
    IJiraClient.cs        ← Interface ĐỊNH NGHĨA ở đây
    IReportGenerator.cs

Infrastructure/
  JiraApi/
    JiraServerClient.cs   ← Implementation ở đây
```

**Nếu interface nằm trong Infrastructure:**
```
Core → Infrastructure (để dùng IJiraClient)
Infrastructure → Core (để dùng Models)
```
→ Phụ thuộc vòng tròn (circular dependency). Build sẽ lỗi.

**Khi interface nằm trong Core:**
```
Core → (không phụ thuộc gì)
Infrastructure → Core (để implement IJiraClient và dùng Models)
```
→ Dependency flow 1 chiều. Core hoàn toàn độc lập.

## Lợi ích thực tế trong project

### 1. Unit Test không cần Jira server

```csharp
// File: Tests/Services/SprintReportServiceTests.cs

// Tạo "giả" IJiraClient bằng Moq
var mockJiraClient = new Mock<IJiraClient>();

// Cấu hình: khi gọi GetSprintsAsync, trả về data test
mockJiraClient
    .Setup(c => c.GetSprintsAsync(It.IsAny<int>(), "active"))
    .ReturnsAsync(new[] { testSprint });

// Inject mock vào service — service KHÔNG BIẾT đây là mock
var service = new SprintReportService(mockJiraClient.Object);

// Test chạy nhanh, ổn định, không cần network
var report = await service.GetActiveSprintReportAsync(boardId: 1);
```

### 2. Dễ thay đổi data source

Giả sử sau này công ty chuyển sang Jira Cloud:

```csharp
// Chỉ cần tạo class mới
public class JiraCloudClient : IJiraClient
{
    // Implement cho Jira Cloud API (khác hoàn toàn Jira Server)
}

// Đổi 1 dòng trong Program.cs
services.AddHttpClient<IJiraClient, JiraCloudClient>();  // ← Chỉ đổi chỗ này

// SprintReportService, ConsoleReportGenerator — KHÔNG SỬA GÌ
```

### 3. Nhiều implementation cùng lúc

Giai đoạn 2 khi có database, anh có thể tạo:

```csharp
// Đọc từ database (cache) thay vì gọi API mỗi lần
public class CachedJiraClient : IJiraClient
{
    private readonly IJiraClient _innerClient;  // Decorator pattern
    private readonly IDatabase _database;

    public async Task<IEnumerable<JiraIssue>> GetSprintIssuesAsync(int sprintId)
    {
        var cached = await _database.GetCachedIssues(sprintId);
        if (cached != null) return cached;

        var fresh = await _innerClient.GetSprintIssuesAsync(sprintId);
        await _database.CacheIssues(sprintId, fresh);
        return fresh;
    }
}
```

## Constructor Injection vs. các cách inject khác

Trong project này, mình dùng **Constructor Injection** — cách phổ biến và recommend nhất:

```csharp
public class SprintReportService
{
    private readonly IJiraClient _jiraClient;

    // Dependency được truyền qua constructor
    // → Bắt buộc phải có — không thể tạo SprintReportService mà không có IJiraClient
    // → readonly — không thể thay đổi sau khi khởi tạo
    public SprintReportService(IJiraClient jiraClient)
    {
        _jiraClient = jiraClient ?? throw new ArgumentNullException(nameof(jiraClient));
    }
}
```

**Tại sao không dùng cách khác?**

| Cách inject | Ví dụ | Vấn đề |
|-------------|-------|--------|
| Tự tạo trong constructor | `_client = new JiraServerClient()` | Tight coupling, không test được |
| Property Injection | `public IJiraClient Client { get; set; }` | Có thể quên set, nullable |
| Service Locator | `_client = ServiceLocator.Get<IJiraClient>()` | Giấu dependency, khó biết class cần gì |
| **Constructor Injection** ✅ | `ctor(IJiraClient client)` | Rõ ràng, bắt buộc, testable |

## Bài tập thực hành

1. Mở `Core/Interfaces/IJiraClient.cs` — đọc các method signature. Lưu ý: interface chỉ nói "CẦN GÌ" (input/output), không nói "LÀM THẾ NÀO".

2. Mở `Infrastructure/JiraApi/JiraServerClient.cs` — đây là "LÀM THẾ NÀO" (HTTP call, JSON parse). So sánh với interface.

3. Mở `Tests/Services/SprintReportServiceTests.cs` — xem cách mock `IJiraClient`. Thử thêm 1 test case mới: "Sprint có 1 member duy nhất, tất cả issue đều Done → CompletionRate = 100%"

4. **Thử nghĩ:** Nếu muốn đọc data từ file CSV thay vì Jira API (để test offline), anh cần tạo class gì? Cần sửa những file nào?

> **Đáp án câu 4:** Tạo `CsvJiraClient : IJiraClient`, đổi 1 dòng DI trong `Program.cs`. Không sửa Core layer.

---

**Đọc tiếp:** [03-strategy-pattern.md](./03-strategy-pattern.md) — Cách thêm format báo cáo mới mà không sửa code cũ
