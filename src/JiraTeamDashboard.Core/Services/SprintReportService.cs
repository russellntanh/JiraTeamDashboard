using JiraTeamDashboard.Core.Enums;
using JiraTeamDashboard.Core.Interfaces;
using JiraTeamDashboard.Core.Models;

namespace JiraTeamDashboard.Core.Services;

/// <summary>
/// Service chính xử lý business logic: lấy data từ Jira → tổng hợp thành report.
/// 
/// SINGLE RESPONSIBILITY PRINCIPLE:
/// - Service này CHỈ chịu trách nhiệm tổng hợp data.
/// - Việc gọi API là của IJiraClient.
/// - Việc format output là của IReportGenerator.
/// </summary>
public class SprintReportService
{
    private readonly IJiraClient _jiraClient;

    public SprintReportService(IJiraClient jiraClient)
    {
        _jiraClient = jiraClient ?? throw new ArgumentNullException(nameof(jiraClient));
    }

    /// <summary>
    /// Tạo report cho sprint đang active của một board.
    /// </summary>
    public async Task<SprintReport> GetActiveSprintReportAsync(int boardId)
    {
        var sprints = await _jiraClient.GetSprintsAsync(boardId, state: "active");
        var activeSprint = sprints.FirstOrDefault();

        if (activeSprint == null)
        {
            throw new InvalidOperationException(
                $"Không tìm thấy sprint đang active cho board {boardId}.");
        }

        return await BuildSprintReportAsync(activeSprint);
    }

    /// <summary>
    /// Tạo report cho một sprint cụ thể theo ID.
    /// </summary>
    public async Task<SprintReport> GetSprintReportAsync(int sprintId, int boardId)
    {
        var sprints = await _jiraClient.GetSprintsAsync(boardId);
        var sprint = sprints.FirstOrDefault(s => s.Id == sprintId);

        if (sprint == null)
        {
            throw new InvalidOperationException(
                $"Không tìm thấy sprint {sprintId} trong board {boardId}.");
        }

        return await BuildSprintReportAsync(sprint);
    }

    /// <summary>
    /// Logic tổng hợp: nhóm issues theo assignee → tính story points.
    /// 
    /// ĐÂY LÀ NƠI TỐT ĐỂ VIẾT UNIT TEST:
    /// - Input rõ ràng (Sprint + list issues)
    /// - Output rõ ràng (SprintReport)
    /// - Không phụ thuộc external service (đã có data rồi)
    /// </summary>
    private async Task<SprintReport> BuildSprintReportAsync(Sprint sprint)
    {
        var issues = await _jiraClient.GetSprintIssuesAsync(sprint.Id);
        var issueList = issues.ToList();

        // Nhóm issues theo assignee
        var memberReports = issueList
            .GroupBy(issue => new { issue.AssigneeName, issue.AssigneeEmail })
            .Select(group => BuildMemberReport(group.Key.AssigneeName, group.Key.AssigneeEmail, group.ToList()))
            .OrderByDescending(m => m.TotalStoryPoints)  // Sắp xếp theo SP giảm dần
            .ToList();

        // Thêm phần "Unassigned" nếu có issues chưa gán người
        var unassignedIssues = issueList
            .Where(i => string.IsNullOrEmpty(i.AssigneeName))
            .ToList();

        if (unassignedIssues.Any())
        {
            memberReports.Add(BuildMemberReport("(Unassigned)", "", unassignedIssues));
        }

        return new SprintReport
        {
            Sprint = sprint,
            MemberReports = memberReports,
            GeneratedAt = DateTime.Now
        };
    }

    /// <summary>
    /// Tạo MemberReport từ danh sách issues của một thành viên.
    /// Method nhỏ, rõ ràng, dễ test — đúng tinh thần Clean Code.
    /// </summary>
    private static MemberReport BuildMemberReport(
        string memberName, string memberEmail, List<JiraIssue> issues)
    {
        return new MemberReport
        {
            MemberName = string.IsNullOrEmpty(memberName) ? "(Unassigned)" : memberName,
            MemberEmail = memberEmail,
            TotalStoryPoints = issues.Sum(i => i.StoryPoints),
            CompletedStoryPoints = issues
                .Where(i => i.Status == IssueStatus.Done)
                .Sum(i => i.StoryPoints),
            InProgressStoryPoints = issues
                .Where(i => i.Status == IssueStatus.InProgress || i.Status == IssueStatus.InReview)
                .Sum(i => i.StoryPoints),
            TotalIssueCount = issues.Count,
            CompletedIssueCount = issues.Count(i => i.Status == IssueStatus.Done),
            InProgressIssueCount = issues.Count(i =>
                i.Status == IssueStatus.InProgress || i.Status == IssueStatus.InReview),
            Issues = issues
        };
    }
}
