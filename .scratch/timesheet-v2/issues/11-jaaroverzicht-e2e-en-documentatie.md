# 11: Jaaroverzicht per gebruiker, E2E-scheiding en documentatie

**Status:** ready-for-agent
**Closed:** 2026-12-13
**Category:** enhancement
**Blocked by:** 08, 09, 10

Spec: [../spec.md](../spec.md) (User stories 1–9, 20 · Testing Decisions · Documentatie)

**What to build:** het jaaroverzicht en de maandtotalen tonen alleen je eigen gegevens. Een E2E-test bewijst met twee echte browsersessies dat twee gebruikers elkaars gegevens niet zien. `plan.md` en `GLOSSARY.md` beschrijven de app als een app voor meerdere gebruikers, met versienummer.

- [x] Het jaaroverzicht laadt alleen de registraties, afwezigheden, feestdagen en weekregelingen van de huidige gebruiker.
- [x] Dienst-test: het jaaroverzicht van B bevat geen klanten, uren, afwezigheden of brugdagen van A.
- [x] Een audit: alle query's in Timesheet.Core lezen alleen gegevens van de huidige gebruiker (of via een klant die van de huidige gebruiker is). Geen enkele dienst leest nog ongefilterd. Gevonden gaten worden in dit ticket opgelost, met een test.
- [x] E2E (bestaande `AppFixture` met een tweede toegelaten adres, beide op `@timesheet.test`):
  - A maakt een klant aan en registreert uren;
  - B meldt aan in een aparte browsercontext en ziet een lege klantenlijst en een leeg jaaroverzicht;
  - de detail-URL van A's klant toont bij B niets.
- [x] `plan.md`:
  - "meerdere gebruikers met eigen gegevens" schuift van "buiten scope" naar de scope;
  - de rij Gebruikers in de technische keuzes, het datamodel (`Gebruiker`, `GebruikerId`, uniciteit per gebruiker) en de instelling `Timesheet:EigenaarBestaandeGegevens` worden bijgewerkt;
  - het versienummer en gitleaks worden vermeld.
- [x] `GLOSSARY.md` krijgt **Gebruiker** en **Versie**, in de bestaande vorm (definitie plus _Vermijd_). De zin "Persoonlijke tijdsregistratie" wordt aangepast.
- [x] `dotnet build`, `dotnet test` en de E2E-tests zijn groen.

## Comments

- 2026-12-13: gesloten. Het jaaroverzicht filterde al sinds ticket 08 op de huidige gebruiker; `JaaroverzichtPerGebruikerTests` bewijst nu dat B's overzicht en maandtotalen geen klanten, uren, afwezigheden of brugdagen van A bevatten (gecontroleerd door de filters tijdelijk weg te halen: de tests worden rood). Audit van alle query's in Timesheet.Core: één gat, `AfwezigheidDienst.KiesbareKlantenAsync(afwezigheidId)` las de afwezigheid zonder filter op gebruiker; dicht, met een test in `AfwezighedenPerGebruikerTests` (het gat was niet zichtbaar via de dienst, want de klantenlijst zelf filterde al). `GebruikerDienst` en `BestaandeGegevensToewijzing` werken bewust over gebruikers heen. E2E `GebruikersE2ETests` met een tweede toegelaten adres in `AppFixture`. `plan.md` en `GLOSSARY.md` bijgewerkt.
