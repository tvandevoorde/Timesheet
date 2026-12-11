# 01: Skelet en klanten aanmaken

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) · Plan: [../../../plan.md](../../../plan.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** de app opent lokaal in de browser met een menubalk (Jaaroverzicht, Registraties, Afwezigheden, Instellingen).
Onder Instellingen → Klanten kan ik **Klanten** aanmaken en aanpassen met een naam, een unieke **Klantcode** van maximaal 4 tekens en een kleur,
en zie ik de lijst van klanten. Gegevens blijven bewaard in een lokaal SQLite-bestand. Dit ticket legt ook de basis waar alle volgende tickets op bouwen:
de oplossing met drie projecten (Core, Web, Tests), de databank met migraties en de testopstelling.

- [ ] Git-repo geïnitialiseerd met een `.gitignore` voor .NET (bin/obj, databankbestand)
- [ ] Oplossing met een Core-bibliotheek, een Blazor Web App (.NET 11, Interactive Server) en een xUnit-testproject; Web en Tests verwijzen naar Core
- [ ] EF Core met SQLite; databankbestand in de lokale app-datamap onder `Timesheet`; map aangemaakt en migraties automatisch toegepast bij opstart
- [ ] Eerste migratie bevat de tabel voor klanten (latere tickets voegen hun eigen tabellen toe via nieuwe migraties)
- [ ] Cultuur `nl-BE`; alle teksten in het Nederlands; menubalk met de vier hoofdonderdelen (lege pagina's voor wat nog niet gebouwd is)
- [ ] Klantdienst: klant aanmaken, aanpassen, lijst opvragen; resultaat bevat Nederlandstalige foutmeldingen bij ongeldige invoer
- [ ] Validatie: naam verplicht en uniek; code verplicht, max. 4 tekens en uniek; kleur verplicht (hex)
- [ ] Klantenscherm: lijst (naam, code in klantkleur) en formulier aanmaken/aanpassen met kleurkiezer; fouten bij het formulier
- [ ] Testopstelling: elke test krijgt een verse SQLite in-memory databank met het echte schema; tests praten alleen met de publieke diensten
- [ ] Scenariotests: klant aanmaken en terugvinden in de lijst; dubbele code geweigerd; dubbele naam geweigerd; code van 5 tekens geweigerd
- [ ] `dotnet build` en `dotnet test` slagen
