# Strategy Pattern

> "Định nghĩa một nhóm thuật toán, đóng gói từng cái, và cho phép hoán đổi chúng. Strategy cho phép thuật toán thay đổi độc lập với client sử dụng nó."
> — Gang of Four

## Bối cảnh trong project

Hiện tại, weekly report của anh xuất ra dạng text trên Console. Nhưng trong tương lai:
- Giai đoạn 2: xuất JSON để Web API trả về
- Giai đoạn 3: xuất có kèm AI insights
- Có thể thêm: xuất Excel, xuất HTML email

Nếu không có Strategy Pattern, anh sẽ phải viết kiểu:

```csharp
// ❌ KHÔNG CÓ STRATEGY — phải sửa class mỗi khi thêm format mới
public class ReportGenerator
{
    public string Generate(SprintReport report, string format)
    {
        if (format == "console")
        {
            // 50 dòng code format text...
        }
        else if (format == "json")
        {
            // 30 dòng code serialize JSON...
        }
        else if (format == "html")
        {
            // 80 dòng code tạo HTML...
        }
        else if (format == "excel")
        {
            // 100 dòng code tạo Excel...
        }
        // Mỗi format mới → thêm else if → class ngày càng phình
        // Vi phạm cả SRP lẫn Open-Closed Principle
    }
}
```

## Strategy Pattern giải quyết thế nào

```
                    ┌─────────────────────┐
                    │  IReportGenerator   │ ← Interface (Strategy)
                    │  + FormatName       │
                    │  + GenerateAsync()  │
                    └─────────┬───────────┘
                              │
              ┌───────────────┼───────────────┐
              │               │               │
    ┌─────────┴──────┐ ┌─────┴──────┐ ┌──────┴─────────┐
    │ Console        │ │ Json       │ │ AiEnhanced     │
    │ ReportGenerator│ │ Report     │ │ Report         │
    │                │ │ Generator  │ │ Generator      │
    │ (Giai đoạn 1)  │ │ (GĐ 2)    │ │ (GĐ 3)        │
    └────────────────┘ └────────────┘ └────────────────┘
```

Mỗi hình chữ nhật dưới là một "strategy" — một cách cụ thể để format report.

## Trong project JiraTeamDashboard

### Bước 1: Định nghĩa Strategy Interface

```csharp
// File: Core/Interfaces/IReportGenerator.cs

public interface IReportGenerator
{
    string FormatName { get; }                      // Tên format
    Task<string> GenerateAsync(SprintReport report); // Tạo output
}
```

Interface này chính là "contract" — bất kỳ class nào implement nó đều PHẢI cung cấp 2 thứ: tên format và method tạo report.

### Bước 2: Implement Strategy cụ thể

```csharp
// File: Core/Services/ConsoleReportGenerator.cs

public class ConsoleReportGenerator : IReportGenerator
{
    public string FormatName => "Console";

    public Task<string> GenerateAsync(SprintReport report)
    {
        // Format thành bảng text đẹp cho console
        // ============================================================
        //   WEEKLY REPORT — Sprint 23
        //   Member                    SP Done   SP Total   Rate
        // ------------------------------------------------------------
        //   Nguyen Van A                  5         8      62.5%
        // ...
    }
}
```

### Bước 3: Đăng ký strategy nào sẽ được dùng

```csharp
// File: Console/Program.cs

// Hiện tại — dùng Console format
services.AddTransient<IReportGenerator, ConsoleReportGenerator>();

// Giai đoạn 2 — chỉ cần đổi dòng này
// services.AddTransient<IReportGenerator, JsonReportGenerator>();
```

### Bước 4: Client code không quan tâm dùng strategy nào

```csharp
// Ở đâu đó trong code sử dụng report:
var output = await reportGenerator.GenerateAsync(report);
Console.WriteLine(output);
// reportGenerator có thể là Console, JSON, hay AI — code vẫn chạy đúng
```

## Thực hành: Tạo JsonReportGenerator

Đây là bài tập đầu tiên anh nên tự làm. Dưới đây là skeleton — anh điền code vào:

```csharp
// Tạo file mới: Core/Services/JsonReportGenerator.cs

using System.Text.Json;
using System.Text.Json.Serialization;
using JiraTeamDashboard.Core.Interfaces;
using JiraTeamDashboard.Core.Models;

namespace JiraTeamDashboard.Core.Services;

public class JsonReportGenerator : IReportGenerator
{
    public string FormatName => "Json";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,       // JSON đẹp, dễ đọc
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public Task<string> GenerateAsync(SprintReport report)
    {
        // TODO: Anh tự implement
        // Gợi ý: Tạo một anonymous object hoặc DTO chứa data cần thiết,
        // rồi dùng JsonSerializer.Serialize()
        //
        // Output mong muốn:
        // {
        //   "sprintName": "Sprint 23",
        //   "generatedAt": "2026-03-11T10:00:00",
        //   "totalStoryPoints": 60,
        //   "completedStoryPoints": 45,
        //   "completionRate": 75.0,
        //   "members": [
        //     {
        //       "name": "Nguyen Van A",
        //       "completedSP": 13,
        //       "totalSP": 18,
        //       "completionRate": 72.2
        //     }
        //   ]
        // }

        throw new NotImplementedException("Anh tự implement phần này!");
    }
}
```

**Sau khi implement xong:**

1. Đổi dòng DI trong `Program.cs`:
   ```csharp
   services.AddTransient<IReportGenerator, JsonReportGenerator>();
   ```
2. Chạy app → output sẽ ra JSON thay vì bảng text
3. **Không sửa bất kỳ class nào khác** — đây là sức mạnh của Strategy

## Nâng cao: Factory cho nhiều Strategy

Khi có 3-4 format, anh có thể thêm một Factory để chọn strategy theo tham số:

```csharp
// Đăng ký tất cả strategies
services.AddTransient<ConsoleReportGenerator>();
services.AddTransient<JsonReportGenerator>();

// Factory chọn strategy phù hợp
services.AddTransient<Func<string, IReportGenerator>>(provider => formatName =>
{
    return formatName.ToLower() switch
    {
        "console" => provider.GetRequiredService<ConsoleReportGenerator>(),
        "json"    => provider.GetRequiredService<JsonReportGenerator>(),
        _         => throw new ArgumentException($"Không hỗ trợ format: {formatName}")
    };
});

// Sử dụng:
// dotnet run -- --format json
var generator = formatFactory(selectedFormat);
var output = await generator.GenerateAsync(report);
```

Đây là sự kết hợp **Strategy Pattern + Factory Pattern** — anh sẽ gặp lại ở giai đoạn 2 khi cần nhiều output format.

## So sánh: Strategy vs. If-Else vs. Switch

| Tiêu chí | If-Else / Switch | Strategy Pattern |
|----------|-------------------|-----------------|
| Thêm format mới | Sửa class hiện tại | Tạo class mới, không sửa code cũ |
| Đọc code | Phải đọc toàn bộ method dài | Mỗi class nhỏ, rõ trách nhiệm |
| Unit test | Test cả method lớn | Test từng strategy riêng biệt |
| Rủi ro khi sửa | Có thể ảnh hưởng format khác | Mỗi format hoàn toàn độc lập |
| Phù hợp khi | Chỉ có 2-3 option, ít thay đổi | Nhiều option, dự kiến sẽ thêm |

## Bài tập thực hành

1. **Tạo `JsonReportGenerator`** theo skeleton ở trên. Chạy thử.

2. **Viết unit test** cho `ConsoleReportGenerator`:
   ```csharp
   [Fact]
   public async Task ConsoleReport_ShouldContainMemberName()
   {
       var generator = new ConsoleReportGenerator();
       var report = CreateTestSprintReport(); // Tạo data giả
       var output = await generator.GenerateAsync(report);
       output.Should().Contain("Nguyen Van A");
   }
   ```

3. **Thử nghĩ:** Nếu anh muốn tạo `MarkdownReportGenerator` xuất file `.md` để paste vào Confluence — anh cần làm gì? Cần sửa bao nhiêu file cũ?

> **Đáp án câu 3:** Tạo 1 file mới, sửa 1 dòng DI trong Program.cs. Không sửa file cũ nào. Open-Closed Principle: "Open for extension, Closed for modification."

---

**Đọc tiếp:** [04-composition-root.md](./04-composition-root.md) — Nơi tất cả được nối lại với nhau
