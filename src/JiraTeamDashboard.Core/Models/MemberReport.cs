namespace JiraTeamDashboard.Core.Models;

/// <summary>
/// Tổng hợp story point và số lượng issue của một thành viên trong sprint.
/// Đây là output chính cho weekly report.
/// </summary>
public class MemberReport
{
    public string MemberName { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;

    public double TotalStoryPoints { get; set; }
    public double CompletedStoryPoints { get; set; }
    public double InProgressStoryPoints { get; set; }

    public int TotalIssueCount { get; set; }
    public int CompletedIssueCount { get; set; }
    public int InProgressIssueCount { get; set; }

    public List<JiraIssue> Issues { get; set; } = new();

    /// <summary>
    /// Tỷ lệ hoàn thành (%) dựa trên story points.
    /// </summary>
    public double CompletionRate =>
        TotalStoryPoints > 0
            ? Math.Round(CompletedStoryPoints / TotalStoryPoints * 100, 1)
            : 0;
}
