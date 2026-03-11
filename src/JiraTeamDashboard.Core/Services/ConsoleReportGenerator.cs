using JiraTeamDashboard.Core.Interfaces;
using JiraTeamDashboard.Core.Models;

namespace JiraTeamDashboard.Core.Services;

/// <summary>
/// Tạo báo cáo dạng text hiển thị trên Console.
/// 
/// STRATEGY PATTERN:
/// Đây là một "strategy" cụ thể cho IReportGenerator.
/// Sau này anh sẽ thêm JsonReportGenerator, HtmlReportGenerator...
/// mà không cần sửa code ở đây.
/// </summary>
public class ConsoleReportGenerator : IReportGenerator
{
    public string FormatName => "Console";

    public Task<string> GenerateAsync(SprintReport report)
    {
        var separator = new string('=', 60);
        var thinSeparator = new string('-', 60);
        var lines = new List<string>
        {
            separator,
            $"  WEEKLY REPORT — {report.Sprint.Name}",
            $"  Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm}",
            $"  Sprint: {report.Sprint.StartDate:MM/dd} → {report.Sprint.EndDate:MM/dd}",
            separator,
            "",
            "  TEAM SUMMARY",
            thinSeparator,
            $"  {"Member",-25} {"SP Done",-10} {"SP Total",-10} {"Issues",-10} {"Rate",-8}",
            thinSeparator
        };

        foreach (var member in report.MemberReports)
        {
            var name = TruncateName(member.MemberName, 24);
            lines.Add(
                $"  {name,-25} " +
                $"{member.CompletedStoryPoints,7:F0}   " +
                $"{member.TotalStoryPoints,7:F0}   " +
                $"{member.CompletedIssueCount + "/" + member.TotalIssueCount,-8}  " +
                $"{member.CompletionRate,5:F1}%");
        }

        lines.Add(thinSeparator);
        lines.Add(
            $"  {"TOTAL",-25} " +
            $"{report.CompletedStoryPoints,7:F0}   " +
            $"{report.TotalStoryPoints,7:F0}   " +
            $"{report.CompletedIssueCount + "/" + report.TotalIssueCount,-8}  " +
            $"{report.OverallCompletionRate,5:F1}%");
        lines.Add(separator);

        var result = string.Join(Environment.NewLine, lines);
        return Task.FromResult(result);
    }

    private static string TruncateName(string name, int maxLength)
    {
        if (name.Length <= maxLength) return name;
        return name[..(maxLength - 2)] + "..";
    }
}
