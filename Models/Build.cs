namespace ReportingTool.Models;

public class Build
{
    public int Id { get; set; }
    public string BuildId { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string OverallStatus { get; set; } = string.Empty; // Pass, Fail, Skipped
}
