using JiraTeamDashboard.Core.Models;

namespace JiraTeamDashboard.Core.Interfaces;

/// <summary>
/// Interface cho việc giao tiếp với Jira API.
/// 
/// ĐÂY LÀ ĐIỂM QUAN TRỌNG VỀ SOLID:
/// - Dependency Inversion Principle: Core layer định nghĩa interface,
///   Infrastructure layer implement nó.
/// - Core KHÔNG biết về HttpClient, JSON, hay Jira REST API.
/// - Khi viết Unit Test, ta có thể mock interface này dễ dàng.
/// </summary>
public interface IJiraClient
{
    /// <summary>
    /// Lấy danh sách Sprint từ một Board.
    /// </summary>
    /// <param name="boardId">ID của Jira Board (Scrum board)</param>
    /// <param name="state">Lọc theo trạng thái: "active", "closed", "future"</param>
    Task<IEnumerable<Sprint>> GetSprintsAsync(int boardId, string? state = null);

    /// <summary>
    /// Lấy tất cả issues trong một Sprint.
    /// </summary>
    /// <param name="sprintId">ID của Sprint</param>
    Task<IEnumerable<JiraIssue>> GetSprintIssuesAsync(int sprintId);
}
