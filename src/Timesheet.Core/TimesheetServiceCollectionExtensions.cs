using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Timesheet.Core.Data;
using Timesheet.Core.Diensten;

namespace Timesheet.Core;

public static class TimesheetServiceCollectionExtensions
{
    /// <summary>Standaardlocatie van het databankbestand: %LOCALAPPDATA%\Timesheet\timesheet.db.</summary>
    public static string StandaardDatabankPad() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Timesheet", "timesheet.db");

    public static IServiceCollection AddTimesheetCore(this IServiceCollection services, string databankPad)
    {
        services.AddDbContextFactory<TimesheetDbContext>(o => o.UseSqlite($"Data Source={databankPad}"));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<KlantDienst>();
        services.AddScoped<JaaroverzichtDienst>();
        services.AddScoped<RegistratieDienst>();
        services.AddScoped<FeestdagDienst>();
        services.AddScoped<AfwezigheidDienst>();
        services.AddScoped<InstellingenDienst>();
        return services;
    }
}
