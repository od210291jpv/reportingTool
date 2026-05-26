namespace ReportingTool.Models;

public class TestResult
{
    public int Id { get; set; }
    public int BuildId { get; set; }
    public Build Build { get; set; } = null!;

    public string Module { get; set; } = string.Empty;
    public string TestClass { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // Pass, Fail, Skipped
    public string Severity { get; set; } = "Medium"; // Low, Medium, High, Critical
    public double Duration { get; set; }
    public string? StackTrace { get; set; }
    public string? Logs { get; set; }
    public string? ArtifactPath { get; set; }
    public DateTime Timestamp { get; set; }
}
