using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Data;

public class TimesheetDbContext(DbContextOptions<TimesheetDbContext> options) : DbContext(options)
{
    public DbSet<Klant> Klanten => Set<Klant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Klant>(klant =>
        {
            klant.ToTable("Klanten");
            klant.Property(k => k.Naam).HasMaxLength(KlantRegels.MaxNaamLengte).UseCollation("NOCASE");
            klant.Property(k => k.Code).HasMaxLength(KlantRegels.MaxCodeLengte).UseCollation("NOCASE");
            klant.Property(k => k.Kleur).HasMaxLength(KlantRegels.KleurLengte);
            klant.HasIndex(k => k.Naam).IsUnique();
            klant.HasIndex(k => k.Code).IsUnique();
        });
    }
}
