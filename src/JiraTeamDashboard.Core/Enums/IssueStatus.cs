namespace JiraTeamDashboard.Core.Enums;

/// <summary>
/// Trạng thái của một Jira issue.
/// Mapping với status category trong Jira Server.
/// </summary>
public enum IssueStatus
{
    ToDo,
    InProgress,
    InReview,
    Resolved,
    Closed,
    Done
}
