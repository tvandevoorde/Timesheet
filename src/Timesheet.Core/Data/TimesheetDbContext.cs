using Microsoft.EntityFrameworkCore;
using Timesheet.Core.Domein;
using Timesheet.Core.Gebruikers;

namespace Timesheet.Core.Data;

public class TimesheetDbContext(DbContextOptions<TimesheetDbContext> options) : DbContext(options)
{
    public DbSet<Klant> Klanten => Set<Klant>();
    public DbSet<Project> Projecten => Set<Project>();
    public DbSet<Weekregeling> Weekregelingen => Set<Weekregeling>();
    public DbSet<Registratie> Registraties => Set<Registratie>();
    public DbSet<Feestdag> Feestdagen => Set<Feestdag>();
    public DbSet<FeestdagJaar> FeestdagJaren => Set<FeestdagJaar>();
    public DbSet<Afwezigheid> Afwezigheden => Set<Afwezigheid>();
    public DbSet<Instellingen> Instellingen => Set<Instellingen>();
    public DbSet<Gebruiker> Gebruikers => Set<Gebruiker>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Klant>(klant =>
        {
            klant.ToTable("Klanten");
            klant.Property(k => k.Naam).HasMaxLength(KlantRegels.MaxNaamLengte).UseCollation("NOCASE");
            klant.Property(k => k.Code).HasMaxLength(KlantRegels.MaxCodeLengte).UseCollation("NOCASE");
            klant.Property(k => k.Kleur).HasMaxLength(KlantRegels.KleurLengte);
            // Uniek per gebruiker: een collega mag dezelfde naam en klantcode kiezen.
            klant.HasIndex(k => new { k.GebruikerId, k.Naam }).IsUnique();
            klant.HasIndex(k => new { k.GebruikerId, k.Code }).IsUnique();
            klant.HasOne<Gebruiker>().WithMany().HasForeignKey(k => k.GebruikerId).OnDelete(DeleteBehavior.Restrict);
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

        modelBuilder.Entity<Feestdag>(feestdag =>
        {
            feestdag.ToTable("Feestdagen");
            feestdag.Property(f => f.Naam).HasMaxLength(FeestdagRegels.MaxNaamLengte);
            feestdag.HasIndex(f => new { f.GebruikerId, f.Datum }).IsUnique();
            feestdag.HasOne<Gebruiker>().WithMany().HasForeignKey(f => f.GebruikerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Afwezigheid>(afwezigheid =>
        {
            afwezigheid.ToTable("Afwezigheden");
            afwezigheid.Property(a => a.Soort).HasConversion<string>().HasMaxLength(20);
            afwezigheid.Property(a => a.Deel).HasConversion<string>().HasMaxLength(20);
            afwezigheid.HasOne(a => a.Klant).WithMany().HasForeignKey(a => a.KlantId)
                .OnDelete(DeleteBehavior.Restrict);
            // Vangnet voor "per gebruiker per dag één hele dag, per daghelft één afwezigheid"; de dienst valideert de rest.
            afwezigheid.HasIndex(a => new { a.GebruikerId, a.Datum, a.Deel }).IsUnique();
            afwezigheid.HasOne<Gebruiker>().WithMany().HasForeignKey(a => a.GebruikerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Instellingen>(instellingen =>
        {
            instellingen.ToTable("Instellingen");
            // Eén rij per gebruiker, aangemaakt bij het eerste gebruik; geen vaste rij (HasData) en geen vaste Id meer.
            instellingen.HasIndex(i => i.GebruikerId).IsUnique();
            instellingen.HasOne<Gebruiker>().WithMany().HasForeignKey(i => i.GebruikerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FeestdagJaar>(jaar =>
        {
            jaar.ToTable("FeestdagJaren");
            jaar.HasIndex(j => new { j.GebruikerId, j.Jaar }).IsUnique();
            jaar.HasOne<Gebruiker>().WithMany().HasForeignKey(j => j.GebruikerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Gebruiker>(gebruiker =>
        {
            gebruiker.ToTable("Gebruikers");
            gebruiker.Property(g => g.Email).HasMaxLength(GebruikerRegels.MaxEmailLengte);
            gebruiker.HasIndex(g => g.Email).IsUnique();
        });
    }
}
