# 09: Afwezigheden per gebruiker

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 07

Spec: [../spec.md](../spec.md) (User stories 14–15, 22)

**What to build:** op het afwezigheidsscherm zie je alleen je eigen **Afwezigheden** en totalen per soort. De controles rond bezette dagen en conflicterende registraties kijken alleen naar je eigen gegevens. Een **Opleiding** kan alleen aan een eigen klant gekoppeld worden.

- [ ] De afwezigheidsdienst filtert de lijst, de totalen per soort, de controle op bezette dagen (ook bij een periode) en de controle op conflicterende registraties op de huidige gebruiker.
- [ ] Een opleiding met de klant van een andere gebruiker wordt geweigerd alsof de klant niet bestaat.
- [ ] Een afwezigheid van een andere gebruiker aanpassen of verwijderen wordt geweigerd alsof ze niet bestaat.
- [ ] Dienst-tests met A en B:
  - A's verlof op een dag blokkeert B's verlof en B's registratie op die dag niet;
  - A's registraties blokkeren B's afwezigheid niet;
  - B's opleiding met A's klant wordt geweigerd;
  - de totalen per soort van B bevatten A's afwezigheden niet.
- [ ] De bestaande tests blijven groen.

## Comments
