namespace JiraTeamDashboard.Infrastructure.Configuration;

/// <summary>
/// Cấu hình kết nối tới Jira Server / Data Center.
/// Mapping từ appsettings.json section "Jira".
/// </summary>
public class JiraSettings
{
    /// <summary>
    /// Base URL của Jira Server. VD: "https://jira.kohyoung.com"
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Username đăng nhập Jira.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Password hoặc Personal Access Token.
    /// Jira Server hỗ trợ cả 2. Recommend dùng PAT cho bảo mật.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Tên custom field chứa Story Points.
    /// Jira Server thường dùng "customfield_10016" hoặc tương tự.
    /// Anh cần kiểm tra trong Jira Admin để biết đúng field ID.
    /// </summary>
    public string StoryPointField { get; set; } = "customfield_10016";

    /// <summary>
    /// Board ID mặc định (Scrum board của team anh).
    /// </summary>
    public int DefaultBoardId { get; set; }
}
