# 07: Klanten, projecten en weekregelingen per gebruiker

**Status:** ready-for-agent
**Closed:** 2026-12-13
**Category:** enhancement
**Blocked by:** 06

Spec: [../spec.md](../spec.md) (User stories 10–12, 21–23)

**What to build:** elke gebruiker ziet en beheert alleen zijn eigen **Klanten**, met hun **Projecten** en **Weekregelingen**. Een **Klantcode** of klantnaam die een collega al gebruikt, mag je ook kiezen. Een klant, project of weekregeling van een andere gebruiker opvragen, aanpassen, archiveren of verwijderen gaat niet: dat gedraagt zich alsof hij niet bestaat, ook via een geraden URL van de klantdetailpagina.

- [x] De klantendienst filtert alle lezingen en wijzigingen op de huidige gebruiker, ook voor projecten en weekregelingen.
- [x] Uniciteit `(GebruikerId, Code)` en `(GebruikerId, Naam)` voor klanten, in de validatie en als index (migratie).
- [x] De keuzelijsten van klanten en projecten op andere schermen (registraties, opleiding bij afwezigheden) tonen alleen de eigen actieve klanten en projecten.
- [x] Dienst-tests met gebruikers A en B:
  - B ziet A's klanten niet en mag dezelfde code en naam gebruiken;
  - B kan A's klant, project of weekregeling niet aanpassen, archiveren of verwijderen (dezelfde fout als bij een onbestaand id);
  - archiveren en de verwijderregels werken ongewijzigd binnen één gebruiker.
- [x] De bestaande tests blijven groen.

## Comments

- 2026-12-13: gesloten. KlantDienst filtert klanten, projecten en weekregelingen op de huidige gebruiker; een id van een andere gebruiker geeft dezelfde fout als een onbestaand id (ook `OphalenAsync` voor de klantdetailpagina). Migratie `KlantUniekPerGebruiker` maakt de indexen `(GebruikerId, Code)` en `(GebruikerId, Naam)`. De keuzelijsten bij registraties en opleidingen tonen alleen eigen klanten en projecten; de opleidingsvalidatie weigert een klant van een andere gebruiker als onbestaand. Tests in `KlantenPerGebruikerTests` (gebruikers A en B). De rest van RegistratieDienst en AfwezigheidDienst blijft voor tickets 08 en 09.
