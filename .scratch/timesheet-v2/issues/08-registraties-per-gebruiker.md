# 08: Registraties per gebruiker

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 07

Spec: [../spec.md](../spec.md) (User stories 12–13, 22)

**What to build:** op het registratiescherm zie je alleen je eigen **Registraties**, en het dagtotaal per klant telt alleen die. Een collega die op hetzelfde moment uren heeft geregistreerd, blokkeert jouw registratie niet. Een registratie van een andere gebruiker kun je niet aanpassen of verwijderen.

- [ ] De registratiedienst filtert de lijst per dag, het dagtotaal en de overlapcontrole op de huidige gebruiker, via de klant van het project.
- [ ] Een nieuwe registratie op een project van een andere gebruiker wordt geweigerd alsof het project niet bestaat.
- [ ] De controle van afwezigheden bij een registratie gebruikt alleen de eigen afwezigheden. Zolang ticket 09 niet af is, kijkt ze naar de afwezigheden met het eigen `GebruikerId`.
- [ ] Dienst-tests met A en B:
  - B registreert 10:00–12:00 terwijl A dat op dezelfde dag ook doet: toegestaan;
  - B kan A's registratie niet aanpassen of verwijderen;
  - het dagtotaal van B bevat A's uren niet.
- [ ] De bestaande tests blijven groen.

## Comments
