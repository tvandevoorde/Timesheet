# 09: Afwezigheden per gebruiker

**Status:** ready-for-agent
**Closed:** 2026-12-13
**Category:** enhancement
**Blocked by:** 07

Spec: [../spec.md](../spec.md) (User stories 14–15, 22)

**What to build:** op het afwezigheidsscherm zie je alleen je eigen **Afwezigheden** en totalen per soort. De controles rond bezette dagen en conflicterende registraties kijken alleen naar je eigen gegevens. Een **Opleiding** kan alleen aan een eigen klant gekoppeld worden.

- [x] De afwezigheidsdienst filtert de lijst, de totalen per soort, de controle op bezette dagen (ook bij een periode) en de controle op conflicterende registraties op de huidige gebruiker.
- [x] Een opleiding met de klant van een andere gebruiker wordt geweigerd alsof de klant niet bestaat.
- [x] Een afwezigheid van een andere gebruiker aanpassen of verwijderen wordt geweigerd alsof ze niet bestaat.
- [x] Dienst-tests met A en B:
  - A's verlof op een dag blokkeert B's verlof en B's registratie op die dag niet;
  - A's registraties blokkeren B's afwezigheid niet;
  - B's opleiding met A's klant wordt geweigerd;
  - de totalen per soort van B bevatten A's afwezigheden niet.
- [x] De bestaande tests blijven groen.

## Comments

- 2026-12-13: gesloten. AfwezigheidDienst filtert lijst, totalen, bezette dagen (ook bij periode en aanpassen) en conflicterende registraties op de huidige gebruiker; een afwezigheid van een ander aanpassen of verwijderen geeft dezelfde fout als een onbestaand id. Migratie `AfwezigheidUniekPerGebruiker`: unieke index `(GebruikerId, Datum, Deel)` in plaats van `(Datum, Deel)`, zodat twee gebruikers op dezelfde dag afwezig kunnen zijn. `DagInhoud` vraagt nu verplicht een gebruiker, en de waarschuwingen bij een nieuwe of verplaatste feestdag noemen alleen de eigen registraties en afwezigheden. Tests in `AfwezighedenPerGebruikerTests` (gebruikers A en B).
