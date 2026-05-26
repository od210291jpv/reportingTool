using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ReportingTool.Data;
using ReportingTool.Models;

namespace ReportingTool.Pages;

public class TrendData
{
    public DateTime Date { get; set; }
    public int Passed { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }
}

public class IndexModel : PageModel
{
    private readonly ReportingDbContext _context;

    public IndexModel(ReportingDbContext context)
    {
        _context = context;
    }

    public string TrendLabels { get; set; } = "";
    public string TrendPassedData { get; set; } = "";
    public string TrendFailedData { get; set; } = "";

    public List<Build> Builds { get; set; } = new();
    public List<TestResult> TestResults { get; set; } = new();
    public List<TrendData> Trends { get; set; } = new();
    public int SelectedBuildId { get; set; }

    // Summary Metrics
    public int TotalTests { get; set; }
    public int Passed { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }

    public async Task OnGetAsync(int? buildId)
    {
        // 1. Load all builds for the dropdown and trend analysis
        Builds = await _context.Builds
            .OrderByDescending(b => b.Date)
            .ToListAsync();

        // 2. Calculate Trend Data (Last 10 builds)
        var recentBuilds = Builds.Take(10).OrderBy(b => b.Date).ToList();
        foreach (var b in recentBuilds)
        {
            var results = await _context.TestResults
                .Where(r => r.BuildId == b.Id)
                .ToListAsync();

            Trends.Add(new TrendData
            {
                Date = b.Date,
                Passed = results.Count(r => r.Status == "Pass"),
                Failed = results.Count(r => r.Status == "Fail"),
                Skipped = results.Count(r => r.Status == "Skipped")
            });
        }

        if (Trends.Count > 0)
        {
            TrendLabels = string.Join(",", Trends.Select(t => $"'{t.Date:MM-dd HH:mm}'"));
            TrendPassedData = string.Join(",", Trends.Select(t => t.Passed));
            TrendFailedData = string.Join(",", Trends.Select(t => t.Failed));
        }

        // 3. Load specific build results
        if (buildId.HasValue)
        {
            SelectedBuildId = buildId.Value;
            
            TestResults = await _context.TestResults
                .Where(r => r.BuildId == SelectedBuildId)
                .OrderBy(r => r.Module)
                .ThenBy(r => r.TestClass)
                .ThenBy(r => r.TestName)
                .ToListAsync();

            TotalTests = TestResults.Count;
            Passed = TestResults.Count(r => r.Status == "Pass");
            Failed = TestResults.Count(r => r.Status == "Fail");
            Skipped = TestResults.Count(r => r.Status == "Skipped");
        }
    }
}
