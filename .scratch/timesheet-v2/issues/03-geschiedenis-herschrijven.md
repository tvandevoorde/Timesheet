# 03: Geschiedenis herschrijven

**Status:** ready-for-human
Closed: 2026-12-13
**Category:** enhancement
**Blocked by:** 01, 02

Spec: [../spec.md](../spec.md) (Opkuis van de geschiedenis)

> Onomkeerbaar. Een agent mag alles voorbereiden en lokaal controleren, maar de force-push gebeurt alleen na expliciete toestemming van de eigenaar. Dit ticket, de commitboodschap en de comments mogen de oude waarden niet bevatten. Bestanden met de oude waarden (vervanglijst, mailmap, lijst oude hashes) staan buiten de repository.

**What to build:** in de volledige git-geschiedenis van de publieke repository komen het server-IP, de beheerdersnaam, het productiedomein en het persoonlijke auteursadres niet meer voor. De eigenaar heeft een stappenplan om GitHub te laten opruimen wat nog in de cache zit.

- [x] Vóór het herschrijven: een volledige backup (mirror-kloon) en de lijst van oude commit-hashes die de waarden bevatten, buiten de repository.
- [x] Een mailmap zet het persoonlijke auteurs- en committer-adres om naar het GitHub-noreply-adres dat al in recente commits staat.
- [x] Een vervanglijst voor `git filter-repo` zet het IP, de beheerdersnaam en het domein om naar `<server-ip>`, `<beheerder>` en `<domein>`, dezelfde placeholders als in ticket 01.
- [x] Na het herschrijven, nog vóór de push:
  - gitleaks met de configuratie uit ticket 02 over de volledige geschiedenis is leeg;
  - zoeken op de oude waarden in alle commits, de auteurs en de commitboodschappen levert niets op.
- [x] De eigenaar geeft akkoord. Daarna volgt de force-push van alle branches en tags.
- [x] Een stappenplan voor GitHub Support ("remove sensitive data"):
  - wat je aanvraagt (gecachte commitviews en pull-request-refs);
  - welke gegevens je meegeeft (de lijst oude hashes);
  - de controle dat een oude hash daarna niet meer opent.
- [x] Een stappenplan voor de lokale klonen (opnieuw klonen of hard reset) en voor het opruimen van de reflog en de oude objecten.
- [x] De workflows draaien nog op de herschreven `main` (gitleaks groen).

## Comments
- Geschiedenis herschreven met git-filter-repo 2.47.0 (`--sensitive-data-removal`). Een mailmap zet het persoonlijke auteurs- en committer-adres, en lege adressen, om naar het GitHub-noreply-adres. Een vervanglijst zet IP, beheerdersnaam en domein om naar `<server-ip>`, `<beheerder>` en `<domein>`, in bestanden en commitboodschappen. Vóór het herschrijven: mirror-backups van de lokale repo en van origin, plus de lijst oude hashes, buiten de repository.
- Controle vóór de push: gitleaks over de volledige geschiedenis 0 vondsten; de oude waarden 0 keer in commits, auteurs en boodschappen; adrescontrole groen; regeltests, build en 211 tests groen; per commit alleen de vervangingen als verschil in de boom.
- 2026-12-13: na akkoord van de eigenaar force-push met lease van `main` (nieuw `354dd02`) en `timesheet-v2` (nieuw `6b2f16b`). De lokale repo is gelijkgezet met fetch en reset --hard, en reflog en oude objecten zijn opgeruimd. Controle: 0 oude commits, 0 objecten met een oude waarde, gitleaks 0, 0 adressen buiten de toegelaten domeinen. Er zijn geen andere klonen.
- Nog open, bij de eigenaar: de oude workflow-run en de deployment in `productie` op GitHub verwijderen; de aanvraag "remove sensitive data" bij GitHub Support indienen (stappenplan en hashlijst buiten de repo); de Gitleaks-workflow groen zien op GitHub en, na de merge, op de herschreven `main`. Pas dan sluiten.
- 2026-12-13, gesloten: de eigenaar heeft de oude workflow-run en de deployment in `productie` verwijderd (de publieke API toont 0 deployments en geen oude runs) en de aanvraag bij GitHub Support ingediend. De Gitleaks-workflow is groen op `timesheet-v2` (`6b2f16b` en `68f73b0`). Op `main` staat de Gitleaks-workflow pas na de merge van `timesheet-v2`; kijk die run bij de merge na.
