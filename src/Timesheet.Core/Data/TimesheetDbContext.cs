using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Domein;

namespace Timesheet.Core.Data;

public class TimesheetDbContext(DbContextOptions<TimesheetDbContext> options) : DbContext(options)
{
    public DbSet<Klant> Klanten => Set<Klant>();
    public DbSet<Project> Projecten => Set<Project>();
    public DbSet<Weekregeling> Weekregelingen => Set<Weekregeling>();
    public DbSet<Registratie> Registraties => Set<Registratie>();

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

        modelBuilder.Entity<Project>(project =>
        {
            project.ToTable("Projecten");
            project.Property(p => p.Naam).HasMaxLength(KlantRegels.MaxProjectNaamLengte).UseCollation("NOCASE");
            project.HasOne(p => p.Klant).WithMany(k => k.Projecten).HasForeignKey(p => p.KlantId)
                .OnDelete(DeleteBehavior.Restrict);
            project.HasIndex(p => new { p.KlantId, p.Naam }).IsUnique();
        });

        modelBuilder.Entity<Weekregeling>(regeling =>
        {
            regeling.ToTable("Weekregelingen");
            regeling.HasOne(w => w.Klant).WithMany(k => k.Weekregelingen).HasForeignKey(w => w.KlantId)
                .OnDelete(DeleteBehavior.Restrict);
            regeling.HasIndex(w => new { w.KlantId, w.GeldigVanaf }).IsUnique();
        });

        modelBuilder.Entity<Registratie>(registratie =>
        {
            registratie.ToTable("Registraties");
            registratie.Property(r => r.Omschrijving).HasMaxLength(RegistratieRegels.MaxOmschrijvingLengte);
            registratie.HasOne(r => r.Project).WithMany(p => p.Registraties).HasForeignKey(r => r.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            registratie.HasIndex(r => r.Datum);
        });
    }
}
