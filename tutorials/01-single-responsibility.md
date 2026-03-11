# Single Responsibility Principle (SRP)

> "Một class chỉ nên có MỘT lý do để thay đổi."
> — Robert C. Martin

## Vấn đề: Class làm quá nhiều việc

Khi mới viết code, ta hay nhét mọi thứ vào một class cho tiện. Ví dụ trong project này, nếu không áp dụng SRP, ta sẽ viết kiểu:

```csharp
// ❌ VI PHẠM SRP — class này có 3 lý do để thay đổi
public class SprintReportManager
{
    private readonly HttpClient _httpClient;

    public SprintReportManager()
    {
        _httpClient = new HttpClient();
        _httpClient.BaseAddress = new Uri("https://jira.kohyoung.com");
        // Setup authentication...
    }

    // Lý do thay đổi #1: Jira API thay đổi endpoint/format
    public async Task<List<JiraIssue>> GetIssuesFromJira(int sprintId)
    {
        var response = await _httpClient.GetAsync($"/rest/agile/1.0/sprint/{sprintId}/issue");
        var json = await response.Content.ReadAsStringAsync();
        // Parse JSON...
        return issues;
    }

    // Lý do thay đổi #2: Logic tính toán report thay đổi
    public SprintReport BuildReport(List<JiraIssue> issues)
    {
        // Nhóm theo assignee, tính story points...
        return report;
    }

    // Lý do thay đổi #3: Format output thay đổi
    public void PrintReport(SprintReport report)
    {
        Console.WriteLine("=== WEEKLY REPORT ===");
        foreach (var member in report.MemberReports)
        {
            Console.WriteLine($"{member.MemberName}: {member.CompletedStoryPoints} SP");
        }
    }
}
```

**Tại sao đây là vấn đề?**

Giả sử Jira Server upgrade lên version mới, API endpoint thay đổi. Anh phải sửa `SprintReportManager`. Nhưng class này cũng chứa logic tính report và format output — anh vô tình có thể làm hỏng những phần không liên quan. Khi viết test, anh cũng không thể test riêng phần tính toán mà không cần Jira server thật.

## Giải pháp: Tách thành 3 class

```csharp
// ✅ ÁP DỤNG SRP — mỗi class có đúng 1 trách nhiệm

// Class 1: Chỉ lo việc gọi Jira API
// → Thay đổi khi: Jira API thay đổi
public class JiraServerClient : IJiraClient
{
    public async Task<IEnumerable<JiraIssue>> GetSprintIssuesAsync(int sprintId)
    {
        // Chỉ chịu trách nhiệm: gọi API, parse JSON, trả về domain model
    }
}

// Class 2: Chỉ lo việc tổng hợp data thành report
// → Thay đổi khi: Logic tính toán thay đổi (VD: thêm cách tính velocity)
public class SprintReportService
{
    private readonly IJiraClient _jiraClient;

    public SprintReportService(IJiraClient jiraClient)
    {
        _jiraClient = jiraClient;  // Nhận data từ bên ngoài, không tự gọi API
    }

    public async Task<SprintReport> GetActiveSprintReportAsync(int boardId)
    {
        // Chỉ chịu trách nhiệm: lấy data → nhóm → tính toán → trả về report
    }
}

// Class 3: Chỉ lo việc format output
// → Thay đổi khi: Format báo cáo thay đổi (VD: từ text sang JSON)
public class ConsoleReportGenerator : IReportGenerator
{
    public Task<string> GenerateAsync(SprintReport report)
    {
        // Chỉ chịu trách nhiệm: nhận SprintReport → format thành string
    }
}
```

## Trong project JiraTeamDashboard

Mở các file sau để thấy SRP hoạt động:

| File | Trách nhiệm duy nhất | Khi nào cần sửa |
|------|----------------------|-----------------|
| `Infrastructure/JiraApi/JiraServerClient.cs` | Gọi Jira REST API, parse JSON | Jira API thay đổi |
| `Core/Services/SprintReportService.cs` | Tổng hợp data thành report | Logic tính toán thay đổi |
| `Core/Services/ConsoleReportGenerator.cs` | Format report thành text | Muốn đổi format output |
| `Core/Models/MemberReport.cs` | Chứa data + tính `CompletionRate` | Cấu trúc data thay đổi |

## Cách nhận biết vi phạm SRP khi review code

Khi review code của team, anh có thể dùng những dấu hiệu sau:

**Dấu hiệu vi phạm:**
1. Tên class có chữ "Manager", "Handler", "Processor", "Helper" — thường là class đang làm quá nhiều việc
2. Class có quá nhiều `using` ở đầu file — phụ thuộc nhiều namespace khác nhau
3. Khó viết tên method mà không dùng chữ "and" — VD: `GetDataAndFormatReport()`
4. Một thay đổi nhỏ ảnh hưởng nhiều test case không liên quan
5. Class dài hơn 200 dòng — không phải luôn vi phạm, nhưng đáng để xem lại

**Câu hỏi kiểm tra:**
- "Class này có bao nhiêu lý do để thay đổi?"
- "Nếu tôi sửa phần X, có phần Y nào trong cùng class bị ảnh hưởng không?"
- "Tôi có thể mô tả trách nhiệm của class trong 1 câu ngắn không?"

## Bài tập thực hành

Mở file `SprintReportService.cs`, đọc method `BuildMemberReport()`. Thử trả lời:

1. Method này có vi phạm SRP không? (Gợi ý: nó chỉ làm 1 việc — tạo MemberReport từ list issues)
2. Nếu anh muốn thêm tính năng "cảnh báo khi member có quá nhiều SP" — anh nên thêm vào class nào, hay tạo class mới?
3. Nếu anh muốn đổi từ Console output sang JSON output — anh cần sửa bao nhiêu file?

> **Đáp án câu 3:** Chỉ cần tạo 1 file mới `JsonReportGenerator.cs` implement `IReportGenerator`, rồi đổi 1 dòng trong `Program.cs`. Không sửa bất kỳ class nào đang có. Đây chính là sức mạnh của SRP kết hợp với Strategy Pattern.

---

**Đọc tiếp:** [02-dependency-inversion.md](./02-dependency-inversion.md) — Tại sao Core layer không biết gì về HttpClient hay Jira API?
