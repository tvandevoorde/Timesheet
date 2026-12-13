# 03: Geschiedenis herschrijven

**Status:** ready-for-human
**Category:** enhancement
**Blocked by:** 01, 02

Spec: [../spec.md](../spec.md) (Opkuis van de geschiedenis)

> Onomkeerbaar. Een agent mag alles voorbereiden en lokaal controleren, maar de force-push gebeurt alleen na expliciete toestemming van de eigenaar. Dit ticket, de commitboodschap en de comments mogen de oude waarden niet bevatten. Bestanden met de oude waarden (vervanglijst, mailmap, lijst oude hashes) staan buiten de repository.

**What to build:** in de volledige git-geschiedenis van de publieke repository komen het server-IP, de beheerdersnaam, het productiedomein en het persoonlijke auteursadres niet meer voor. De eigenaar heeft een stappenplan om GitHub te laten opruimen wat nog in de cache zit.

- [ ] Vóór het herschrijven: een volledige backup (mirror-kloon) en de lijst van oude commit-hashes die de waarden bevatten, buiten de repository.
- [ ] Een mailmap zet het persoonlijke auteurs- en committer-adres om naar het GitHub-noreply-adres dat al in recente commits staat.
- [ ] Een vervanglijst voor `git filter-repo` zet het IP, de beheerdersnaam en het domein om naar `<server-ip>`, `<beheerder>` en `<domein>`, dezelfde placeholders als in ticket 01.
- [ ] Na het herschrijven, nog vóór de push:
  - gitleaks met de configuratie uit ticket 02 over de volledige geschiedenis is leeg;
  - zoeken op de oude waarden in alle commits, de auteurs en de commitboodschappen levert niets op.
- [ ] De eigenaar geeft akkoord. Daarna volgt de force-push van alle branches en tags.
- [ ] Een stappenplan voor GitHub Support ("remove sensitive data"):
  - wat je aanvraagt (gecachte commitviews en pull-request-refs);
  - welke gegevens je meegeeft (de lijst oude hashes);
  - de controle dat een oude hash daarna niet meer opent.
- [ ] Een stappenplan voor de lokale klonen (opnieuw klonen of hard reset) en voor het opruimen van de reflog en de oude objecten.
- [ ] De workflows draaien nog op de herschreven `main` (gitleaks groen).

## Comments
