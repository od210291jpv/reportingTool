using Microsoft.EntityFrameworkCore;
using ReportingTool.Data;
using ReportingTool.Models;
using System.Globalization;
using System.Xml.Linq;

namespace ReportingTool.Services;

public interface INUnitParserService
{
    Task<bool> ParseAndSaveResultsAsync(string xmlContent, string buildId);
}

public class NUnitParserService : INUnitParserService
{
    private readonly ReportingDbContext _context;

    public NUnitParserService(ReportingDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ParseAndSaveResultsAsync(string xmlContent, string buildId)
    {
        try
        {
            var doc = XDocument.Parse(xmlContent);
            var root = doc.Element("test-run");
            if (root == null) return false;

            // 1. Find or Create Build
            var build = await _context.Builds.FirstOrDefaultAsync(b => b.BuildId == buildId);
            if (build == null)
            {
                build = new Build
                {
                    BuildId = buildId,
                    Date = DateTime.UtcNow,
                    OverallStatus = "Unknown"
                };
                _context.Builds.Add(build);
                await _context.SaveChangesAsync();
            }

            // 2. Parse Test Cases
            // NUnit XML can have nested test-suites. We need to traverse them.
            var testResults = new List<TestResult>();
            var allTestCases = doc.Descendants("test-case");

            foreach (var testCase in allTestCases)
            {
                var outcome = testCase.Attribute("result")?.Value ?? "Unknown";
                var duration = double.Parse(testCase.Attribute("duration")?.Value ?? "0", CultureInfo.InvariantCulture);
                var name = testCase.Attribute("name")?.Value ?? "Unknown";
                
                // Extracting Module/Class from name or parent suite
                // For simplicity, we'll use the parent suite name as the class/module
                var parentSuite = testCase.Parent;
                var testClass = parentSuite?.Attribute("name")?.Value ?? "Default";
                var module = testClass.Split('.').FirstOrDefault() ?? "General";

                var status = outcome switch
                {
                    "Passed" => "Pass",
                    "Failed" => "Fail",
                    "Inconclusive" => "Skipped",
                    _ => "Skipped"
                };

                // Extract Severity from properties if available
                var severity = testCase.Elements("property")
                    .FirstOrDefault(p => p.Attribute("name")?.Value == "severity")
                    ?.Attribute("value")?.Value ?? "Medium";

                var stackTrace = testCase.Element("failure")?.Element("message")?.Value 
                                 ?? testCase.Element("failure")?.Element("stack-trace")?.Value;

                var testResult = new TestResult
                {
                    BuildId = build.Id,
                    Module = module,
                    TestClass = testClass,
                    TestName = name,
                    Status = status,
                    Severity = severity,
                    Duration = duration,
                    StackTrace = stackTrace,
                    Logs = testCase.Element("system-out")?.Value, // NUnit logs to system-out
                    Timestamp = DateTime.UtcNow
                };

                testResults.Add(testResult);
            }

            // 3. Update Build Status
            if (testResults.Any())
            {
                build.OverallStatus = testResults.All(r => r.Status == "Pass") ? "Pass" : 
                                     testResults.Any(r => r.Status == "Fail") ? "Fail" : "Skipped";
                
                _context.TestResults.AddRange(testResults);
                await _context.SaveChangesAsync();
            }

            return true;
        }
        catch (Exception ex)
        {
            // In a real app, log this exception
            Console.WriteLine($"Error parsing NUnit XML: {ex.Message}");
            return false;
        }
    }
}
