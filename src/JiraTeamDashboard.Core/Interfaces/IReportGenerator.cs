using JiraTeamDashboard.Core.Models;

namespace JiraTeamDashboard.Core.Interfaces;

/// <summary>
/// Interface cho việc tạo báo cáo từ SprintReport.
/// 
/// STRATEGY PATTERN:
/// - Giai đoạn 1: chỉ có ConsoleReportGenerator (in ra console)
/// - Giai đoạn 2: thêm JsonReportGenerator, HtmlReportGenerator
/// - Giai đoạn 3: thêm AiEnhancedReportGenerator
/// 
/// Nhờ interface này, ta có thể thêm format mới mà KHÔNG sửa code cũ
/// (Open-Closed Principle).
/// </summary>
public interface IReportGenerator
{
    /// <summary>
    /// Tên format báo cáo (dùng để chọn generator phù hợp).
    /// </summary>
    string FormatName { get; }

    /// <summary>
    /// Tạo báo cáo và trả về dưới dạng string.
    /// </summary>
    Task<string> GenerateAsync(SprintReport report);
}
