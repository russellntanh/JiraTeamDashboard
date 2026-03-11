# Unit Testing với Mocks

> "Code không có test là code đã hỏng — chỉ là anh chưa biết nó hỏng chỗ nào."
> — Dựa theo ý của Michael Feathers

## Tại sao cần Unit Test trong project này?

Là quản lý 30 dev, anh cần set tiêu chuẩn code quality. Unit test là tiêu chuẩn cơ bản nhất. Nhưng trước khi yêu cầu team viết test, anh phải hiểu nó đủ sâu để review test code.

## Cấu trúc test: Arrange-Act-Assert (AAA)

Mọi test case đều theo 3 bước:

```csharp
[Fact]
public async Task GetActiveSprintReport_ShouldGroupIssuesByAssignee()
{
    // ARRANGE — Chuẩn bị data và mock
    var mockJiraClient = new Mock<IJiraClient>();
    mockJiraClient
        .Setup(c => c.GetSprintsAsync(It.IsAny<int>(), "active"))
        .ReturnsAsync(new[] { testSprint });

    var service = new SprintReportService(mockJiraClient.Object);

    // ACT — Thực hiện hành động cần test
    var report = await service.GetActiveSprintReportAsync(boardId: 1);

    // ASSERT — Kiểm tra kết quả
    report.MemberReports.Should().HaveCount(2);
}
```

## Mock là gì?

Mock = object giả, giả lập hành vi của dependency mà không cần dependency thật.

**Không có mock:**
```
Test → SprintReportService → JiraServerClient → Jira Server (cần network!)
```

**Có mock:**
```
Test → SprintReportService → Mock<IJiraClient> (trả data giả, không cần network)
```

### Cú pháp Moq cơ bản

```csharp
// 1. Tạo mock
var mock = new Mock<IJiraClient>();

// 2. Setup: "Khi gọi method X với tham số Y, trả về Z"
mock.Setup(c => c.GetSprintsAsync(
        It.IsAny<int>(),    // Bất kỳ boardId nào
        "active"             // Nhưng state phải là "active"
    ))
    .ReturnsAsync(new[] { testSprint });  // Trả về data test

// 3. Lấy object giả để inject
var fakeClient = mock.Object;  // Đây implement IJiraClient
var service = new SprintReportService(fakeClient);

// 4. (Tùy chọn) Verify: kiểm tra method có được gọi không
mock.Verify(c => c.GetSprintsAsync(1, "active"), Times.Once);
```

### Matchers phổ biến

```csharp
It.IsAny<int>()              // Bất kỳ int nào
It.Is<int>(id => id > 0)     // Int > 0
It.IsIn(1, 2, 3)             // 1, 2, hoặc 3
It.IsNotNull<string>()       // Không null
```

## FluentAssertions: Đọc test như đọc tiếng Anh

Thay vì `Assert.Equal()` khô khan, FluentAssertions cho phép:

```csharp
// ❌ xUnit Assert — đọc từ trong ra ngoài, không tự nhiên
Assert.Equal(2, report.MemberReports.Count);
Assert.True(report.OverallCompletionRate > 50);
Assert.Contains(report.MemberReports, m => m.MemberName == "Nguyen Van A");

// ✅ FluentAssertions — đọc từ trái sang phải, như câu tiếng Anh
report.MemberReports.Should().HaveCount(2);
report.OverallCompletionRate.Should().BeGreaterThan(50);
report.MemberReports.Should().Contain(m => m.MemberName == "Nguyen Van A");
```

### Assertions phổ biến

```csharp
// Số
value.Should().Be(42);
value.Should().BeGreaterThan(0);
value.Should().BeInRange(1, 100);
value.Should().BeApproximately(3.14, 0.01);

// String
name.Should().Be("Nguyen Van A");
name.Should().Contain("Nguyen");
name.Should().StartWith("Nguyen");
name.Should().NotBeNullOrEmpty();

// Collection
list.Should().HaveCount(5);
list.Should().BeEmpty();
list.Should().Contain(x => x.Status == IssueStatus.Done);
list.Should().BeInDescendingOrder(x => x.StoryPoints);
list.Should().OnlyContain(x => x.StoryPoints > 0);

// Exception
var act = () => service.GetActiveSprintReportAsync(boardId: 1);
await act.Should().ThrowAsync<InvalidOperationException>()
    .WithMessage("*không tìm thấy*");  // Wildcard matching
```

## Phân tích test trong project

Mở file `Tests/Services/SprintReportServiceTests.cs`:

### Test 1: Nhóm issues theo assignee

```csharp
[Fact]
public async Task GetActiveSprintReport_ShouldGroupIssuesByAssignee()
{
    // Input: 4 issues, 2 assignees
    var testIssues = new List<JiraIssue>
    {
        CreateTestIssue("PROJ-1", "Nguyen Van A", 5, IssueStatus.Done),
        CreateTestIssue("PROJ-2", "Nguyen Van A", 3, IssueStatus.InProgress),
        CreateTestIssue("PROJ-3", "Tran Thi B",   8, IssueStatus.Done),
        CreateTestIssue("PROJ-4", "Tran Thi B",   2, IssueStatus.ToDo),
    };

    // Expected: 2 member reports, total SP = 18, completed SP = 13
    report.MemberReports.Should().HaveCount(2);
    report.TotalStoryPoints.Should().Be(18);
    report.CompletedStoryPoints.Should().Be(13);
}
```

**Test này kiểm tra:** Logic GroupBy trong `BuildSprintReportAsync()` có hoạt động đúng không.

### Test 2: Tính story points chính xác cho từng member

```csharp
[Fact]
public async Task GetActiveSprintReport_MemberA_ShouldHaveCorrectStoryPoints()
{
    // Kiểm tra chi tiết: Member A có 2 issues (5 SP Done + 3 SP InProgress)
    memberA.TotalStoryPoints.Should().Be(8);
    memberA.CompletedStoryPoints.Should().Be(5);
    memberA.InProgressStoryPoints.Should().Be(3);
    memberA.CompletionRate.Should().Be(62.5);  // 5/8 * 100
}
```

**Test này kiểm tra:** Logic tính toán trong `BuildMemberReport()`.

### Test 3: Issues chưa gán người

```csharp
[Fact]
public async Task GetActiveSprintReport_UnassignedIssues_ShouldBeGroupedSeparately()
{
    // Issue với AssigneeName = "" → nhóm vào "(Unassigned)"
    report.MemberReports.Should().Contain(m => m.MemberName == "(Unassigned)");
}
```

**Test này kiểm tra:** Edge case — issue không có assignee.

### Test 4: Không có active sprint

```csharp
[Fact]
public async Task GetActiveSprintReport_NoActiveSprint_ShouldThrowException()
{
    // Mock trả về list rỗng
    mockJiraClient.Setup(...).ReturnsAsync(Enumerable.Empty<Sprint>());

    // Expected: throw InvalidOperationException
    var act = () => service.GetActiveSprintReportAsync(boardId: 1);
    await act.Should().ThrowAsync<InvalidOperationException>();
}
```

**Test này kiểm tra:** Error handling — app không crash mà throw exception rõ ràng.

## Đặt tên test case

Quy ước: `MethodName_Scenario_ExpectedResult`

```csharp
// Tốt — đọc tên hiểu ngay test gì
GetActiveSprintReport_ShouldGroupIssuesByAssignee
GetActiveSprintReport_NoActiveSprint_ShouldThrowException
GetActiveSprintReport_UnassignedIssues_ShouldBeGroupedSeparately

// Tệ — không rõ ràng
TestReport()
Test1()
ShouldWork()
```

## Bài tập: Viết thêm test cases

Dưới đây là các test case anh nên tự viết. Mình đưa skeleton, anh điền logic:

### Test 5: Sprint không có issue nào

```csharp
[Fact]
public async Task GetActiveSprintReport_EmptySprint_ShouldReturnZeroStoryPoints()
{
    // Arrange: setup mock trả về list rỗng cho GetSprintIssuesAsync
    // ...

    // Act
    var report = await _service.GetActiveSprintReportAsync(boardId: 1);

    // Assert
    report.TotalStoryPoints.Should().Be(0);
    report.MemberReports.Should().BeEmpty();
    // Hoặc HaveCount(0) — cả 2 cách đều đúng
}
```

### Test 6: Tất cả issues đều Done

```csharp
[Fact]
public async Task GetActiveSprintReport_AllDone_CompletionRateShouldBe100()
{
    // Arrange: tạo 3 issues, tất cả status = Done
    // ...

    // Act & Assert
    report.OverallCompletionRate.Should().Be(100);
}
```

### Test 7: Story points = 0

```csharp
[Fact]
public async Task GetActiveSprintReport_ZeroStoryPoints_CompletionRateShouldBeZero()
{
    // Edge case: issues có SP = 0 → CompletionRate phải là 0, không phải NaN hay chia cho 0
    // ...
}
```

## Chạy tests

Trong Visual Studio 2022:
- `Test → Run All Tests` (Ctrl+R, A)
- Hoặc mở Test Explorer: `Test → Test Explorer`

Từ command line:
```bash
dotnet test
```

Kết quả mong đợi:
```
Passed!  - Failed: 0, Passed: 4, Skipped: 0, Total: 4
```

## Khi nào nên viết test, khi nào không?

| Nên viết test | Không cần test |
|---|---|
| Business logic (tính toán, validation) | DTOs / Models chỉ chứa properties |
| Edge cases (null, empty, divide by zero) | Code chỉ gọi thẳng 1 dependency |
| Mapping logic phức tạp | Configuration / DI wiring |
| Public API methods | Private methods (test gián tiếp qua public) |

## Tip cho code review

Khi review test code của team, anh kiểm tra:

1. **Test có đúng 1 assert không?** Mỗi test nên kiểm tra 1 điều. Nhiều assert → tách thành nhiều test.
2. **Test có independent không?** Test A không được phụ thuộc vào kết quả Test B.
3. **Tên test có descriptive không?** Đọc tên phải hiểu test gì mà không cần mở code.
4. **Có test edge cases không?** Null, empty, boundary values.
5. **Mock có hợp lý không?** Chỉ mock external dependencies, không mock logic đang test.

---

Đây là tutorial cuối của giai đoạn 1. Sau khi hoàn thành tất cả bài tập, anh sẽ có:
- Hiểu SOLID đủ sâu để review code
- Project chạy được kết nối Jira thật
- Unit tests đạt chuẩn
- Sẵn sàng cho giai đoạn 2: Web API + Database
