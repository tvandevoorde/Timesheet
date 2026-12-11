# 06: Afwezigheden voor een hele dag

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 04 (Registraties invoeren en tonen), 05 (Belgische feestdagen)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** op het afwezigheidsscherm voer ik een **Afwezigheid** voor een hele dag in, van het soort **Ziekte**, **Verlof** of **Opleiding** (nog zonder klant),
voor één dag of voor een periode. Een afwezigheid geldt voor alle klanten: die dag zijn er geen **Te presteren uren** en het jaaroverzicht toont
een gekleurd label in plaats van de klantregels. Afwezigheden en registraties kunnen elkaar niet tegenspreken.

- [ ] Migratie voegt afwezigheden toe (datum, soort, deel, optionele klant; één rij per dag). In dit ticket is deel altijd hele dag en is er nooit een klant
- [ ] Afwezigheidsdienst: losse dag of periode (van–tot) toevoegen; periode opgesplitst in één afwezigheid per dag; resultaat bevat aangemaakte en overgeslagen dagen; aanpassen, verwijderen; afwezigheden per jaar; totaal per soort in dagen
- [ ] Periode slaat weekends en feestdagen over; losse dag op weekend of feestdag geweigerd met melding
- [ ] Per dag hoogstens één afwezigheid voor een hele dag; een periode met één conflicterende dag wordt volledig geweigerd met de lijst van conflicterende dagen (niets half opgeslagen)
- [ ] Afwezigheid geweigerd op een dag met registraties; de foutmelding bevat die registraties
- [ ] Registratiedienst weigert een registratie op een dag met een hele dag afwezigheid
- [ ] Feestdag toevoegen op een dag met een afwezigheid geeft ook een waarschuwing
- [ ] Rekenmodule: hele dag afwezigheid → te presteren 0 voor alle klanten; telt niet als gepresteerd
- [ ] Jaaroverzicht: label `Ziek` (rood), `Verlof` (groen), `Opl.` (blauw) vervangt de klantregels; maandtotalen dalen mee
- [ ] Registratiescherm toont een melding als de dag een afwezigheid heeft
- [ ] Afwezigheidsscherm: route met optioneel jaar, jaarnavigatie, formulier soort / van / tot, lijst (datum, weekdag, soort), aanpassen en verwijderen, totaal per soort in dagen (bv. `Verlof 3 dagen`); feestdagen van het jaar worden gegenereerd bij openen
- [ ] Scenariotests: verlof op dinsdag → 0 te presteren voor alle klanten en maandtotaal daalt met één dag; periode ma–zo slaat het weekend over (5 aangemaakt, 2 overgeslagen); periode over 21/7 slaat de feestdag over; losse zaterdag geweigerd; tweede afwezigheid op dezelfde dag geweigerd; periode met één bezette dag volledig geweigerd; afwezigheid op een dag met registraties geweigerd; registratie op een verlofdag geweigerd; totaal per soort klopt
- [ ] `dotnet build` en `dotnet test` slagen
