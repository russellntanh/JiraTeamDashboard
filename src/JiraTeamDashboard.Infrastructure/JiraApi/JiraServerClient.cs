using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using JiraTeamDashboard.Core.Enums;
using JiraTeamDashboard.Core.Interfaces;
using JiraTeamDashboard.Core.Models;
using JiraTeamDashboard.Infrastructure.Configuration;

namespace JiraTeamDashboard.Infrastructure.JiraApi;

/// <summary>
/// Implementation của IJiraClient cho Jira Server / Data Center.
/// 
/// SỬ DỤNG:
/// - Jira REST API v2 (cho issue search)
/// - Jira Agile REST API (cho sprint/board)
/// - Basic Authentication (username:password base64)
/// 
/// DEPENDENCY INVERSION PRINCIPLE:
/// Class này implement interface từ Core layer.
/// Core layer không biết class này tồn tại.
/// </summary>
public class JiraServerClient : IJiraClient, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly JiraSettings _settings;
    private readonly ILogger<JiraServerClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public JiraServerClient(
        HttpClient httpClient,
        IOptions<JiraSettings> settings,
        ILogger<JiraServerClient> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        _httpClient = httpClient;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        ConfigureHttpClient();
    }

    /// <summary>
    /// Cấu hình HttpClient với Base URL và Authentication header.
    /// Jira Server dùng Basic Auth (base64 encode username:password).
    /// </summary>
    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_settings.BaseUrl.TrimEnd('/'));

        var credentials = Convert.ToBase64String(
            Encoding.ASCII.GetBytes($"{_settings.Username}:{_settings.Password}"));

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", credentials);

        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }

    /// <inheritdoc />
    public async Task<IEnumerable<Sprint>> GetSprintsAsync(int boardId, string? state = null)
    {
        var url = $"/rest/agile/1.0/board/{boardId}/sprint";
        if (!string.IsNullOrEmpty(state))
        {
            url += $"?state={state}";
        }

        _logger.LogInformation("Đang lấy danh sách sprint từ board {BoardId}...", boardId);

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JiraSprintResponse>(json, _jsonOptions);

        var sprints = result?.Values?.Select(MapToSprint) ?? Enumerable.Empty<Sprint>();

        _logger.LogInformation("Tìm thấy {Count} sprint(s).", sprints.Count());
        return sprints;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<JiraIssue>> GetSprintIssuesAsync(int sprintId)
    {
        var allIssues = new List<JiraIssue>();
        var startAt = 0;
        const int maxResults = 50; // Jira Server mặc định max 50

        _logger.LogInformation("Đang lấy issues từ sprint {SprintId}...", sprintId);

        // Jira API phân trang — cần loop cho đến khi hết data
        while (true)
        {
            var url = $"/rest/agile/1.0/sprint/{sprintId}/issue" +
                      $"?startAt={startAt}&maxResults={maxResults}" +
                      $"&fields=summary,status,issuetype,assignee,priority," +
                      $"{_settings.StoryPointField},created,updated";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JiraSearchResponse>(json, _jsonOptions);

            if (result?.Issues == null || result.Issues.Count == 0)
                break;

            foreach (var issue in result.Issues)
            {
                allIssues.Add(MapToJiraIssue(issue));
            }

            startAt += result.Issues.Count;

            // Đã lấy hết
            if (startAt >= result.Total)
                break;
        }

        _logger.LogInformation("Tìm thấy {Count} issue(s) trong sprint {SprintId}.",
            allIssues.Count, sprintId);

        return allIssues;
    }

    // ===== Mapping methods =====

    private static Sprint MapToSprint(JiraSprintDto dto)
    {
        return new Sprint
        {
            Id = dto.Id,
            Name = dto.Name ?? string.Empty,
            State = dto.State ?? string.Empty,
            StartDate = ParseDateTime(dto.StartDate),
            EndDate = ParseDateTime(dto.EndDate)
        };
    }

    private JiraIssue MapToJiraIssue(JiraIssueDto dto)
    {
        var fields = dto.Fields;
        return new JiraIssue
        {
            Key = dto.Key ?? string.Empty,
            Summary = fields?.Summary ?? string.Empty,
            Status = MapStatus(fields?.Status?.StatusCategory?.Key),
            IssueType = fields?.IssueType?.Name ?? string.Empty,
            StoryPoints = GetStoryPoints(fields),
            AssigneeName = fields?.Assignee?.DisplayName ?? string.Empty,
            AssigneeEmail = fields?.Assignee?.EmailAddress ?? string.Empty,
            Priority = fields?.Priority?.Name ?? string.Empty,
            Created = ParseDateTime(fields?.Created),
            Updated = ParseDateTime(fields?.Updated)
        };
    }

    /// <summary>
    /// Map Jira status category sang enum của chúng ta.
    /// Jira Server dùng statusCategory.key: "new", "indeterminate", "done".
    /// </summary>
    private static IssueStatus MapStatus(string? statusCategoryKey)
    {
        return statusCategoryKey?.ToLowerInvariant() switch
        {
            "new" => IssueStatus.ToDo,
            "indeterminate" => IssueStatus.InProgress,
            "done" => IssueStatus.Done,
            _ => IssueStatus.ToDo
        };
    }

    /// <summary>
    /// Lấy story points từ custom field.
    /// Jira trả về dạng JsonElement nên cần xử lý cẩn thận.
    /// </summary>
    private double GetStoryPoints(JiraFieldsDto? fields)
    {
        if (fields?.AdditionalFields == null) return 0;

        if (fields.AdditionalFields.TryGetValue(_settings.StoryPointField, out var value))
        {
            if (value is JsonElement element)
            {
                return element.ValueKind switch
                {
                    JsonValueKind.Number => element.GetDouble(),
                    JsonValueKind.String when double.TryParse(element.GetString(), out var sp) => sp,
                    _ => 0
                };
            }
        }

        return 0;
    }

    private static DateTime? ParseDateTime(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        return DateTime.TryParse(value, out var result) ? result : null;
    }

    public void Dispose()
    {
        // HttpClient được quản lý bởi DI container, không dispose ở đây
        // Nếu tự tạo HttpClient thì cần dispose
        GC.SuppressFinalize(this);
    }
}

// ===== Internal DTOs cho JSON deserialization =====
// Chỉ dùng nội bộ trong Infrastructure layer

internal class JiraSprintResponse
{
    public List<JiraSprintDto>? Values { get; set; }
}

internal class JiraSprintDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? State { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
}

internal class JiraSearchResponse
{
    public int Total { get; set; }
    public List<JiraIssueDto>? Issues { get; set; }
}

internal class JiraIssueDto
{
    public string? Key { get; set; }
    public JiraFieldsDto? Fields { get; set; }
}

internal class JiraFieldsDto
{
    public string? Summary { get; set; }
    public JiraStatusDto? Status { get; set; }
    public JiraNamedDto? IssueType { get; set; }
    public JiraAssigneeDto? Assignee { get; set; }
    public JiraNamedDto? Priority { get; set; }
    public string? Created { get; set; }
    public string? Updated { get; set; }

    /// <summary>
    /// Chứa các custom field (như story points).
    /// JsonExtensionData sẽ capture tất cả field không map được.
    /// </summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, object>? AdditionalFields { get; set; }
}

internal class JiraStatusDto
{
    public string? Name { get; set; }
    public JiraStatusCategoryDto? StatusCategory { get; set; }
}

internal class JiraStatusCategoryDto
{
    public string? Key { get; set; }
}

internal class JiraAssigneeDto
{
    public string? DisplayName { get; set; }
    public string? EmailAddress { get; set; }
}

internal class JiraNamedDto
{
    public string? Name { get; set; }
}
