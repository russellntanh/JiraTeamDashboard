using JiraTeamDashboard.Core.Enums;

namespace JiraTeamDashboard.Core.Models;

/// <summary>
/// Đại diện cho một Issue trong Jira.
/// Chỉ giữ những field cần thiết cho việc tính report.
/// </summary>
public class JiraIssue
{
    public string Key { get; set; } = string.Empty;         // VD: "PROJ-123"
    public string Summary { get; set; } = string.Empty;
    public IssueStatus Status { get; set; }
    public string IssueType { get; set; } = string.Empty;   // Bug, Story, Task...
    public double StoryPoints { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public string AssigneeEmail { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;     // Critical, Major, Minor...
    public DateTime? Created { get; set; }
    public DateTime? Updated { get; set; }
}
