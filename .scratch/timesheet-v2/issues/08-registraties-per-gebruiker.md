# 08: Registraties per gebruiker

**Status:** ready-for-agent
**Closed:** 2026-12-13
**Category:** enhancement
**Blocked by:** 07

Spec: [../spec.md](../spec.md) (User stories 12–13, 22)

**What to build:** op het registratiescherm zie je alleen je eigen **Registraties**, en het dagtotaal per klant telt alleen die. Een collega die op hetzelfde moment uren heeft geregistreerd, blokkeert jouw registratie niet. Een registratie van een andere gebruiker kun je niet aanpassen of verwijderen.

- [x] De registratiedienst filtert de lijst per dag, het dagtotaal en de overlapcontrole op de huidige gebruiker, via de klant van het project.
- [x] Een nieuwe registratie op een project van een andere gebruiker wordt geweigerd alsof het project niet bestaat.
- [x] De controle van afwezigheden bij een registratie gebruikt alleen de eigen afwezigheden. Zolang ticket 09 niet af is, kijkt ze naar de afwezigheden met het eigen `GebruikerId`.
- [x] Dienst-tests met A en B:
  - B registreert 10:00–12:00 terwijl A dat op dezelfde dag ook doet: toegestaan;
  - B kan A's registratie niet aanpassen of verwijderen;
  - het dagtotaal van B bevat A's uren niet.
- [x] De bestaande tests blijven groen.

## Comments

- 2026-12-13: gesloten. RegistratieDienst filtert de lijst per dag, de overlapcontrole, aanpassen, verwijderen en de keuzelijst-lookup via de klant van het project op de huidige gebruiker; een project van een andere gebruiker geeft `Dit project bestaat niet (meer).`. De afwezigheidscontrole leest alleen afwezigheden met het eigen `GebruikerId`. Het dagtotaal (`JaaroverzichtDienst.BerekenDagenAsync`, ook gebruikt door het jaaroverzicht) leest alleen eigen klanten, weekregelingen, registraties en afwezigheden. Op vraag van de coördinator somt de waarschuwing bij een nieuwe of verplaatste feestdag alleen de eigen registraties op (`DagInhoud.RegistratiesAsync` kreeg een optionele `gebruikerId`; de aanroep in AfwezigheidDienst blijft voor ticket 09). Tests in `RegistratiesPerGebruikerTests` (gebruikers A en B). Geen migratie nodig.
