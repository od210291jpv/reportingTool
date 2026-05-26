using Microsoft.EntityFrameworkCore;
using ReportingTool.Models;

namespace ReportingTool.Data;

public class ReportingDbContext : DbContext
{
    public ReportingDbContext(DbContextOptions<ReportingDbContext> options) : base(options) { }

    public DbSet<Build> Builds => Set<Build>();
    public DbSet<TestResult> TestResults => Set<TestResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Build>()
            .HasIndex(b => b.BuildId)
            .IsUnique();

        modelBuilder.Entity<TestResult>()
            .HasOne(tr => tr.Build)
            .WithMany()
            .HasForeignKey(tr => tr.BuildId);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // This is just a fallback if connection string is not provided in Program.cs
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=reportingtool.db");
        }
    }
}
