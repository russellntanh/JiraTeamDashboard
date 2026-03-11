using FluentAssertions;
using Moq;
using JiraTeamDashboard.Core.Enums;
using JiraTeamDashboard.Core.Interfaces;
using JiraTeamDashboard.Core.Models;
using JiraTeamDashboard.Core.Services;
using Xunit;

namespace JiraTeamDashboard.Tests.Services;

/// <summary>
/// Unit tests cho SprintReportService.
/// 
/// ĐIỂM HỌC:
/// 1. Mock pattern: dùng Moq để giả lập IJiraClient
///    → Không cần Jira server thật để chạy test
/// 2. Arrange-Act-Assert pattern: cấu trúc test rõ ràng
/// 3. FluentAssertions: đọc assertion như đọc tiếng Anh
/// </summary>
public class SprintReportServiceTests
{
    private readonly Mock<IJiraClient> _mockJiraClient;
    private readonly SprintReportService _service;

    public SprintReportServiceTests()
    {
        // Arrange (dùng chung cho tất cả test)
        _mockJiraClient = new Mock<IJiraClient>();
        _service = new SprintReportService(_mockJiraClient.Object);
    }

    [Fact]
    public async Task GetActiveSprintReport_ShouldGroupIssuesByAssignee()
    {
        // Arrange
        var testSprint = CreateTestSprint(id: 100, name: "Sprint 23", state: "active");
        var testIssues = new List<JiraIssue>
        {
            CreateTestIssue("PROJ-1", "Nguyen Van A", 5, IssueStatus.Done),
            CreateTestIssue("PROJ-2", "Nguyen Van A", 3, IssueStatus.InProgress),
            CreateTestIssue("PROJ-3", "Tran Thi B", 8, IssueStatus.Done),
            CreateTestIssue("PROJ-4", "Tran Thi B", 2, IssueStatus.ToDo),
        };

        _mockJiraClient
            .Setup(c => c.GetSprintsAsync(It.IsAny<int>(), "active"))
            .ReturnsAsync(new[] { testSprint });

        _mockJiraClient
            .Setup(c => c.GetSprintIssuesAsync(100))
            .ReturnsAsync(testIssues);

        // Act
        var report = await _service.GetActiveSprintReportAsync(boardId: 1);

        // Assert
        report.MemberReports.Should().HaveCount(2);
        report.TotalStoryPoints.Should().Be(18);       // 5+3+8+2
        report.CompletedStoryPoints.Should().Be(13);    // 5+8
    }

    [Fact]
    public async Task GetActiveSprintReport_MemberA_ShouldHaveCorrectStoryPoints()
    {
        // Arrange
        var testSprint = CreateTestSprint(id: 100, name: "Sprint 23", state: "active");
        var testIssues = new List<JiraIssue>
        {
            CreateTestIssue("PROJ-1", "Nguyen Van A", 5, IssueStatus.Done),
            CreateTestIssue("PROJ-2", "Nguyen Van A", 3, IssueStatus.InProgress),
            CreateTestIssue("PROJ-3", "Tran Thi B", 8, IssueStatus.Done),
        };

        _mockJiraClient
            .Setup(c => c.GetSprintsAsync(It.IsAny<int>(), "active"))
            .ReturnsAsync(new[] { testSprint });

        _mockJiraClient
            .Setup(c => c.GetSprintIssuesAsync(100))
            .ReturnsAsync(testIssues);

        // Act
        var report = await _service.GetActiveSprintReportAsync(boardId: 1);

        // Assert — kiểm tra Member A cụ thể
        var memberA = report.MemberReports
            .First(m => m.MemberName == "Nguyen Van A");

        memberA.TotalStoryPoints.Should().Be(8);        // 5 + 3
        memberA.CompletedStoryPoints.Should().Be(5);     // chỉ PROJ-1 Done
        memberA.InProgressStoryPoints.Should().Be(3);    // PROJ-2 InProgress
        memberA.CompletionRate.Should().Be(62.5);        // 5/8 * 100
    }

    [Fact]
    public async Task GetActiveSprintReport_UnassignedIssues_ShouldBeGroupedSeparately()
    {
        // Arrange
        var testSprint = CreateTestSprint(id: 100, name: "Sprint 23", state: "active");
        var testIssues = new List<JiraIssue>
        {
            CreateTestIssue("PROJ-1", "Nguyen Van A", 5, IssueStatus.Done),
            CreateTestIssue("PROJ-2", "", 3, IssueStatus.ToDo),  // Chưa gán người
        };

        _mockJiraClient
            .Setup(c => c.GetSprintsAsync(It.IsAny<int>(), "active"))
            .ReturnsAsync(new[] { testSprint });

        _mockJiraClient
            .Setup(c => c.GetSprintIssuesAsync(100))
            .ReturnsAsync(testIssues);

        // Act
        var report = await _service.GetActiveSprintReportAsync(boardId: 1);

        // Assert
        report.MemberReports.Should().Contain(m => m.MemberName == "(Unassigned)");
        var unassigned = report.MemberReports.First(m => m.MemberName == "(Unassigned)");
        unassigned.TotalStoryPoints.Should().Be(3);
    }

    [Fact]
    public async Task GetActiveSprintReport_NoActiveSprint_ShouldThrowException()
    {
        // Arrange — trả về list rỗng (không có sprint active)
        _mockJiraClient
            .Setup(c => c.GetSprintsAsync(It.IsAny<int>(), "active"))
            .ReturnsAsync(Enumerable.Empty<Sprint>());

        // Act & Assert
        var act = () => _service.GetActiveSprintReportAsync(boardId: 1);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*không tìm thấy*");
    }

    // ===== Helper methods để tạo test data =====

    private static Sprint CreateTestSprint(int id, string name, string state)
    {
        return new Sprint
        {
            Id = id,
            Name = name,
            State = state,
            StartDate = DateTime.Now.AddDays(-7),
            EndDate = DateTime.Now.AddDays(7),
            BoardId = 1
        };
    }

    private static JiraIssue CreateTestIssue(
        string key, string assignee, double storyPoints, IssueStatus status)
    {
        return new JiraIssue
        {
            Key = key,
            Summary = $"Test issue {key}",
            Status = status,
            IssueType = "Story",
            StoryPoints = storyPoints,
            AssigneeName = assignee,
            AssigneeEmail = string.IsNullOrEmpty(assignee)
                ? ""
                : $"{assignee.ToLower().Replace(" ", ".")}@kohyoung.com",
            Priority = "Medium",
            Created = DateTime.Now.AddDays(-5),
            Updated = DateTime.Now
        };
    }
}
