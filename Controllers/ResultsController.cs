using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportingTool.Data;
using ReportingTool.Services;

namespace ReportingTool.Controllers;

[ApiController]
[Route("api/results")]
public class ResultsController : ControllerBase
{
    private readonly ReportingDbContext _context;
    private readonly INUnitParserService _parserService;

    public ResultsController(ReportingDbContext context, INUnitParserService parserService)
    {
        _context = context;
        _parserService = parserService;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile xmlFile, string buildId)
    {
        if (xmlFile == null || string.IsNullOrEmpty(buildId))
            return BadRequest("Missing file or buildId.");

        using var reader = new StreamReader(xmlFile.OpenReadStream());
        var content = await reader.ReadToEndAsync();

        var success = await _parserService.ParseAndSaveResultsAsync(content, buildFolder(buildId));
        
        if (success)
            return Ok(new { message = $"Build {buildId} processed successfully." });
        
        return BadRequest("Failed to parse NUnit XML.");
    }

    [HttpGet("builds")]
    public async Task<IActionResult> GetBuilds()
    {
        var builds = await _context.Builds
            .OrderByDescending(b => b.Date)
            .Select(b => new { b.Id, b.BuildId, b.Date, b.OverallStatus })
            .ToListAsync();
        return Ok(builds);
    }

    [HttpGet("get")]
    public async Task<IActionResult> GetBuildSummary([FromQuery] int buildId)
    {
        var build = await _context.Builds.FindAsync(buildId);
        if (build == null) return NotFound();

        var results = await _context.TestResults
            .Where(r => r.BuildId == buildId)
            .ToListAsync();

        return Ok(new
        {
            build.BuildId,
            build.Date,
            build.OverallStatus,
            Total = results.Count,
            Passed = results.Count(r => r.Status == "Pass"),
            Failed = results.Count(r => r.Status == "Fail"),
            Skipped = results.Count(r => r.Status == "Skipped"),
            Failures = results.Where(r => r.Status == "Fail").Select(r => new { r.TestName, r.StackTrace }).ToList()
        });
    }

    private string buildFolder(string id) => id; // Placeholder for logic
}
