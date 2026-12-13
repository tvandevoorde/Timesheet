# 07: Klanten, projecten en weekregelingen per gebruiker

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 06

Spec: [../spec.md](../spec.md) (User stories 10–12, 21–23)

**What to build:** elke gebruiker ziet en beheert alleen zijn eigen **Klanten**, met hun **Projecten** en **Weekregelingen**. Een **Klantcode** of klantnaam die een collega al gebruikt, mag je ook kiezen. Een klant, project of weekregeling van een andere gebruiker opvragen, aanpassen, archiveren of verwijderen gaat niet: dat gedraagt zich alsof hij niet bestaat, ook via een geraden URL van de klantdetailpagina.

- [ ] De klantendienst filtert alle lezingen en wijzigingen op de huidige gebruiker, ook voor projecten en weekregelingen.
- [ ] Uniciteit `(GebruikerId, Code)` en `(GebruikerId, Naam)` voor klanten, in de validatie en als index (migratie).
- [ ] De keuzelijsten van klanten en projecten op andere schermen (registraties, opleiding bij afwezigheden) tonen alleen de eigen actieve klanten en projecten.
- [ ] Dienst-tests met gebruikers A en B:
  - B ziet A's klanten niet en mag dezelfde code en naam gebruiken;
  - B kan A's klant, project of weekregeling niet aanpassen, archiveren of verwijderen (dezelfde fout als bij een onbestaand id);
  - archiveren en de verwijderregels werken ongewijzigd binnen één gebruiker.
- [ ] De bestaande tests blijven groen.

## Comments
