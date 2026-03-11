# Jira Team Dashboard

Công cụ tự động hóa weekly report từ Jira Server, theo dõi story points và performance của team.

## Kiến trúc

```
JiraTeamDashboard/
├── src/
│   ├── JiraTeamDashboard.Core/           ← Domain layer (KHÔNG phụ thuộc gì)
│   │   ├── Enums/
│   │   │   └── IssueStatus.cs
│   │   ├── Models/
│   │   │   ├── Sprint.cs
│   │   │   ├── JiraIssue.cs
│   │   │   ├── MemberReport.cs
│   │   │   └── SprintReport.cs
│   │   ├── Interfaces/
│   │   │   ├── IJiraClient.cs            ← Contract cho Jira API
│   │   │   └── IReportGenerator.cs       ← Strategy pattern
│   │   └── Services/
│   │       ├── SprintReportService.cs    ← Business logic chính
│   │       └── ConsoleReportGenerator.cs ← Strategy: output dạng text
│   │
│   ├── JiraTeamDashboard.Infrastructure/ ← Phụ thuộc Core
│   │   ├── Configuration/
│   │   │   └── JiraSettings.cs
│   │   └── JiraApi/
│   │       └── JiraServerClient.cs       ← Implement IJiraClient
│   │
│   └── JiraTeamDashboard.Console/        ← Entry point, DI wiring
│       ├── Program.cs                    ← Composition Root
│       ├── appsettings.json
│       └── appsettings.Development.json  ← Credentials (gitignore)
│
└── tests/
    └── JiraTeamDashboard.Tests/
        └── Services/
            └── SprintReportServiceTests.cs
```

### Dependency flow (quan trọng!)

```
Console → Core      ← Console biết Core
Console → Infra     ← Console biết Infrastructure
Infra   → Core      ← Infrastructure implement interface của Core
Core    → (nothing) ← Core KHÔNG biết ai cả
```

## Setup

### 1. Yêu cầu
- .NET 8 SDK
- Visual Studio 2022
- Jira Server / Data Center access

### 2. Cấu hình
Sửa file `src/JiraTeamDashboard.Console/appsettings.Development.json`:

```json
{
  "Jira": {
    "BaseUrl": "https://jira.kohyoung.com",
    "Username": "your-username",
    "Password": "your-personal-access-token",
    "StoryPointField": "customfield_10016",
    "DefaultBoardId": 123
  }
}
```

**Tìm StoryPointField:** Trong Jira, mở một issue có story points → gọi REST API:
`GET /rest/api/2/issue/PROJ-123` → tìm field nào chứa giá trị story points.

**Tìm BoardId:** `GET /rest/agile/1.0/board` → tìm board của team.

### 3. Chạy

```bash
# Active sprint
dotnet run --project src/JiraTeamDashboard.Console

# Sprint cụ thể
dotnet run --project src/JiraTeamDashboard.Console -- --sprint-id 123

# Board khác
dotnet run --project src/JiraTeamDashboard.Console -- --board-id 456
```

### 4. Chạy tests

```bash
dotnet test
```

## SOLID Principles áp dụng trong project

| Principle | Áp dụng ở đâu |
|-----------|---------------|
| **S**ingle Responsibility | SprintReportService chỉ tổng hợp data, không biết cách gọi API hay format output |
| **O**pen-Closed | Thêm report format mới (JSON, HTML) chỉ cần tạo class mới implement IReportGenerator |
| **L**iskov Substitution | Mọi IReportGenerator đều dùng được thay thế nhau mà không ảnh hưởng logic |
| **I**nterface Segregation | IJiraClient và IReportGenerator tách biệt, không ép implement method không cần |
| **D**ependency Inversion | Core định nghĩa interface, Infrastructure implement — Core không phụ thuộc Infrastructure |

## Design Patterns

| Pattern | Vị trí | Mục đích |
|---------|--------|----------|
| Strategy | IReportGenerator + ConsoleReportGenerator | Dễ thêm format mới |
| Repository (sơ khai) | IJiraClient | Tách biệt data access |
| Composition Root | Program.cs | Nơi duy nhất wiring DI |
| DTO | JiraApi/internal classes | Tách biệt JSON structure khỏi domain model |

## Roadmap

- [ ] Giai đoạn 1: Console app (hiện tại)
- [ ] Giai đoạn 2: Web API + Database
- [ ] Giai đoạn 3: AI Integration
- [ ] Giai đoạn 4: Dashboard UI
