namespace JiraTeamDashboard.Core.Models;

/// <summary>
/// Đại diện cho một Sprint trong Jira.
/// </summary>
public class Sprint
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty; // active, closed, future
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int BoardId { get; set; }
}
