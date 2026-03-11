using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using JiraTeamDashboard.Core.Interfaces;
using JiraTeamDashboard.Core.Services;
using JiraTeamDashboard.Infrastructure.Configuration;
using JiraTeamDashboard.Infrastructure.JiraApi;
using JiraTeamDashboard.Core.Models;

namespace JiraTeamDashboard.Console;

/// <summary>
/// Entry point của ứng dụng.
/// 
/// DEPENDENCY INJECTION SETUP:
/// Đây là nơi DUY NHẤT biết về tất cả các layer.
/// - Core layer: chứa interfaces + business logic
/// - Infrastructure layer: implement interfaces
/// - Console layer: wiring (nối) tất cả lại với nhau
/// 
/// Đây gọi là "Composition Root" pattern.
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        var services = ConfigureServices();
        var serviceProvider = services.BuildServiceProvider();

        try
        {
            await RunAsync(serviceProvider, args);
        }
        catch (Exception ex)
        {
            var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "Lỗi khi chạy ứng dụng.");
            System.Console.ForegroundColor = ConsoleColor.Red;
            System.Console.WriteLine($"\nLỗi: {ex.Message}");
            System.Console.ResetColor();
            Environment.ExitCode = 1;
        }
    }

    private static async Task RunAsync(ServiceProvider serviceProvider, string[] args)
    {
        var reportService = serviceProvider.GetRequiredService<SprintReportService>();
        var reportGenerator = serviceProvider.GetRequiredService<IReportGenerator>();
        var settings = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<JiraSettings>>();

        var boardId = settings.Value.DefaultBoardId;

        // Parse command line args
        // Usage: dotnet run                         → active sprint
        //        dotnet run --sprint-id 123          → sprint cụ thể
        //        dotnet run --board-id 456           → board khác
        var sprintId = GetArgValue(args, "--sprint-id");
        var boardArg = GetArgValue(args, "--board-id");

        if (boardArg != null && int.TryParse(boardArg, out var parsedBoardId))
        {
            boardId = parsedBoardId;
        }

        SprintReport report;

        if (sprintId != null && int.TryParse(sprintId, out var parsedSprintId))
        {
            System.Console.WriteLine($"Đang tạo report cho Sprint ID: {parsedSprintId}...");
            report = await reportService.GetSprintReportAsync(parsedSprintId, boardId);
        }
        else
        {
            System.Console.WriteLine($"Đang tạo report cho Active Sprint (Board: {boardId})...");
            report = await reportService.GetActiveSprintReportAsync(boardId);
        }

        // Generate và hiển thị report
        var output = await reportGenerator.GenerateAsync(report);
        System.Console.WriteLine();
        System.Console.WriteLine(output);
    }

    /// <summary>
    /// Cấu hình Dependency Injection container.
    /// Tất cả "wiring" nằm ở đây — rất dễ thay đổi implementation.
    /// </summary>
    private static IServiceCollection ConfigureServices()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables(prefix: "JIRA_")
            .Build();

        var services = new ServiceCollection();

        // Logging
        services.AddLogging(builder =>
        {
            builder.AddConfiguration(configuration.GetSection("Logging"));
            builder.AddConsole();
        });

        // Configuration — bind "Jira" section vào JiraSettings
        services.Configure<JiraSettings>(configuration.GetSection("Jira"));

        // HttpClient — dùng IHttpClientFactory (best practice)
        services.AddHttpClient<IJiraClient, JiraServerClient>();

        // Services
        services.AddTransient<SprintReportService>();
        services.AddTransient<IReportGenerator, ConsoleReportGenerator>();

        return services;
    }

    private static string? GetArgValue(string[] args, string key)
    {
        var index = Array.IndexOf(args, key);
        if (index >= 0 && index + 1 < args.Length)
        {
            return args[index + 1];
        }
        return null;
    }
}
