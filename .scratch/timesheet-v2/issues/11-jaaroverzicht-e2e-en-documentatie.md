# 11: Jaaroverzicht per gebruiker, E2E-scheiding en documentatie

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 08, 09, 10

Spec: [../spec.md](../spec.md) (User stories 1–9, 20 · Testing Decisions · Documentatie)

**What to build:** het jaaroverzicht en de maandtotalen tonen alleen je eigen gegevens. Een E2E-test bewijst met twee echte browsersessies dat twee gebruikers elkaars gegevens niet zien. `plan.md` en `GLOSSARY.md` beschrijven de app als een app voor meerdere gebruikers, met versienummer.

- [ ] Het jaaroverzicht laadt alleen de registraties, afwezigheden, feestdagen en weekregelingen van de huidige gebruiker.
- [ ] Dienst-test: het jaaroverzicht van B bevat geen klanten, uren, afwezigheden of brugdagen van A.
- [ ] Een audit: alle query's in Timesheet.Core lezen alleen gegevens van de huidige gebruiker (of via een klant die van de huidige gebruiker is). Geen enkele dienst leest nog ongefilterd. Gevonden gaten worden in dit ticket opgelost, met een test.
- [ ] E2E (bestaande `AppFixture` met een tweede toegelaten adres, beide op `@timesheet.test`):
  - A maakt een klant aan en registreert uren;
  - B meldt aan in een aparte browsercontext en ziet een lege klantenlijst en een leeg jaaroverzicht;
  - de detail-URL van A's klant toont bij B niets.
- [ ] `plan.md`:
  - "meerdere gebruikers met eigen gegevens" schuift van "buiten scope" naar de scope;
  - de rij Gebruikers in de technische keuzes, het datamodel (`Gebruiker`, `GebruikerId`, uniciteit per gebruiker) en de instelling `Timesheet:EigenaarBestaandeGegevens` worden bijgewerkt;
  - het versienummer en gitleaks worden vermeld.
- [ ] `GLOSSARY.md` krijgt **Gebruiker** en **Versie**, in de bestaande vorm (definitie plus _Vermijd_). De zin "Persoonlijke tijdsregistratie" wordt aangepast.
- [ ] `dotnet build`, `dotnet test` en de E2E-tests zijn groen.

## Comments
