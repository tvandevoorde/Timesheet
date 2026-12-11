# 01: Skelet en klanten aanmaken

**Status:** ready-for-agent
Closed: 2026-12-11
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) · Plan: [../../../plan.md](../../../plan.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** de app opent lokaal in de browser met een menubalk (Jaaroverzicht, Registraties, Afwezigheden, Instellingen).
Onder Instellingen → Klanten kan ik **Klanten** aanmaken en aanpassen met een naam, een unieke **Klantcode** van maximaal 4 tekens en een kleur,
en zie ik de lijst van klanten. Gegevens blijven bewaard in een lokaal SQLite-bestand. Dit ticket legt ook de basis waar alle volgende tickets op bouwen:
de oplossing met drie projecten (Core, Web, Tests), de databank met migraties en de testopstelling.

- [x] Git-repo geïnitialiseerd met een `.gitignore` voor .NET (bin/obj, databankbestand)
- [x] Oplossing met een Core-bibliotheek, een Blazor Web App (.NET 11, Interactive Server) en een xUnit-testproject; Web en Tests verwijzen naar Core
- [x] EF Core met SQLite; databankbestand in de lokale app-datamap onder `Timesheet`; map aangemaakt en migraties automatisch toegepast bij opstart
- [x] Eerste migratie bevat de tabel voor klanten (latere tickets voegen hun eigen tabellen toe via nieuwe migraties)
- [x] Cultuur `nl-BE`; alle teksten in het Nederlands; menubalk met de vier hoofdonderdelen (lege pagina's voor wat nog niet gebouwd is)
- [x] Klantdienst: klant aanmaken, aanpassen, lijst opvragen; resultaat bevat Nederlandstalige foutmeldingen bij ongeldige invoer
- [x] Validatie: naam verplicht en uniek; code verplicht, max. 4 tekens en uniek; kleur verplicht (hex)
- [x] Klantenscherm: lijst (naam, code in klantkleur) en formulier aanmaken/aanpassen met kleurkiezer; fouten bij het formulier
- [x] Testopstelling: elke test krijgt een verse SQLite in-memory databank met het echte schema; tests praten alleen met de publieke diensten
- [x] Scenariotests: klant aanmaken en terugvinden in de lijst; dubbele code geweigerd; dubbele naam geweigerd; code van 5 tekens geweigerd
- [x] `dotnet build` en `dotnet test` slagen

## Comments

- 2026-12-11: Geïmplementeerd in commit 6b980ef, review-fixes erbovenop. Alle acceptatiecriteria gehaald; `dotnet build` (0 waarschuwingen) en `dotnet test` (11/11) groen.
  Productkeuzes die niet expliciet in het ticket stonden: de klantcode wordt bij opslaan in hoofdletters gezet, en naam en code zijn uniek zonder onderscheid tussen hoofd- en kleine letters (SQLite NOCASE, alleen voor ASCII-tekens). Daarnaast geldt een maximale naamlengte van 100 tekens.