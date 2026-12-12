# 06: Afwezigheden voor een hele dag

**Status:** closed
Closed: 2026-12-12
**Category:** enhancement
**Blocked by:** 04 (Registraties invoeren en tonen), 05 (Belgische feestdagen)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** op het afwezigheidsscherm voer ik een **Afwezigheid** voor een hele dag in, van het soort **Ziekte**, **Verlof** of **Opleiding** (nog zonder klant),
voor één dag of voor een periode. Een afwezigheid geldt voor alle klanten: die dag zijn er geen **Te presteren uren** en het jaaroverzicht toont
een gekleurd label in plaats van de klantregels. Afwezigheden en registraties kunnen elkaar niet tegenspreken.

- [x] Migratie voegt afwezigheden toe (datum, soort, deel, optionele klant; één rij per dag). In dit ticket is deel altijd hele dag en is er nooit een klant
- [x] Afwezigheidsdienst: losse dag of periode (van–tot) toevoegen; periode opgesplitst in één afwezigheid per dag; resultaat bevat aangemaakte en overgeslagen dagen; aanpassen, verwijderen; afwezigheden per jaar; totaal per soort in dagen
- [x] Periode slaat weekends en feestdagen over; losse dag op weekend of feestdag geweigerd met melding
- [x] Per dag hoogstens één afwezigheid voor een hele dag; een periode met één conflicterende dag wordt volledig geweigerd met de lijst van conflicterende dagen (niets half opgeslagen)
- [x] Afwezigheid geweigerd op een dag met registraties; de foutmelding bevat die registraties
- [x] Registratiedienst weigert een registratie op een dag met een hele dag afwezigheid
- [x] Feestdag toevoegen op een dag met een afwezigheid geeft ook een waarschuwing
- [x] Rekenmodule: hele dag afwezigheid → te presteren 0 voor alle klanten; telt niet als gepresteerd
- [x] Jaaroverzicht: label `Ziek` (rood), `Verlof` (groen), `Opl.` (blauw) vervangt de klantregels; maandtotalen dalen mee
- [x] Registratiescherm toont een melding als de dag een afwezigheid heeft
- [x] Afwezigheidsscherm: route met optioneel jaar, jaarnavigatie, formulier soort / van / tot, lijst (datum, weekdag, soort), aanpassen en verwijderen, totaal per soort in dagen (bv. `Verlof 3 dagen`); feestdagen van het jaar worden gegenereerd bij openen
- [x] Scenariotests: verlof op dinsdag → 0 te presteren voor alle klanten en maandtotaal daalt met één dag; periode ma–zo slaat het weekend over (5 aangemaakt, 2 overgeslagen); periode over 21/7 slaat de feestdag over; losse zaterdag geweigerd; tweede afwezigheid op dezelfde dag geweigerd; periode met één bezette dag volledig geweigerd; afwezigheid op een dag met registraties geweigerd; registratie op een verlofdag geweigerd; totaal per soort klopt
- [x] `dotnet build` en `dotnet test` slagen

## Comments

**2026-12-12 (implementatie):** op branch `integratie/05-feestdagen`: `889894c` (ticket), review-fixes in de commit erna.
- `AfwezigheidDienst`:
  - `ToevoegenAsync` (losse dag of periode), `AanpassenAsync` (soort en datum van één dag), `VerwijderenAsync`, `VanJaarAsync`, `TotalenAsync`.
  - Bij een periode met een bezette dag of met registraties wordt alles geweigerd en niets opgeslagen.
- Het schema heeft al `Deel` en een optionele klant (plan.md §3). Er is een unieke index op (datum, deel) als vangnet.
- Interpretaties:
  - Een periode zonder werkdagen wordt geweigerd.
  - Een periode mag hoogstens 366 dagen lang zijn. Dat is niet gevraagd, maar beschermt tegen een tikfout in het jaartal.
  - Het verplaatsen van een registratie naar een afwezigheidsdag wordt ook geweigerd.
  - Een afwezigheid waarop achteraf een feestdag komt, blijft aanpasbaar zolang de datum niet wijzigt.
- "Label vervangt de klantregels": op een afwezigheidsdag is er niets te presteren en kan er niets geregistreerd worden, dus er blijven geen klantregels over. De uitzondering voor de opleidingsklant volgt in ticket 08.
- Tests:
  - 110 unittests en 13 E2E-tests groen.
  - Het E2E-scenario voor afwezigheden dekt een periode met overgeslagen weekend, weigeringen, aanpassen, verwijderen, totalen, labels en maandtotaal in het jaaroverzicht, en de melding met geweigerde registratie op het registratiescherm.
  - De E2E-suite is herhaald en bleef groen.