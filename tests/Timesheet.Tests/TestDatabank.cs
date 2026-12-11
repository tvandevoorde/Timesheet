using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Data;

namespace Timesheet.Tests;

/// <summary>
/// Een verse SQLite in-memory databank per test, met het echte schema (migraties).
/// </summary>
public sealed class TestDatabank : IDbContextFactory<TimesheetDbContext>, IDisposable
{
    private readonly SqliteConnection _verbinding;
    private readonly DbContextOptions<TimesheetDbContext> _opties;

    public TestDatabank()
    {
        _verbinding = new SqliteConnection("Data Source=:memory:");
        _verbinding.Open();
        _opties = new DbContextOptionsBuilder<TimesheetDbContext>().UseSqlite(_verbinding).Options;
        using var context = CreateDbContext();
        context.Database.Migrate();
    }

    public TimesheetDbContext CreateDbContext() => new(_opties);

    public void Dispose() => _verbinding.Dispose();
}
