namespace JiraTeamDashboard.Core.Models;

/// <summary>
/// Báo cáo tổng hợp của một Sprint.
/// Bao gồm thông tin sprint + báo cáo từng thành viên.
/// </summary>
public class SprintReport
{
    public Sprint Sprint { get; set; } = new();
    public List<MemberReport> MemberReports { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.Now;

    // --- Tổng hợp toàn sprint ---
    public double TotalStoryPoints => MemberReports.Sum(m => m.TotalStoryPoints);
    public double CompletedStoryPoints => MemberReports.Sum(m => m.CompletedStoryPoints);
    public int TotalIssueCount => MemberReports.Sum(m => m.TotalIssueCount);
    public int CompletedIssueCount => MemberReports.Sum(m => m.CompletedIssueCount);

    public double OverallCompletionRate =>
        TotalStoryPoints > 0
            ? Math.Round(CompletedStoryPoints / TotalStoryPoints * 100, 1)
            : 0;
}
