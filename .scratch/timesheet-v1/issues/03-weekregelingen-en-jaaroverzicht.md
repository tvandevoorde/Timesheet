# 03: Weekregelingen en jaaroverzicht met te presteren uren

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 01 (Skelet en klanten aanmaken)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** per **Klant** stel ik **Weekregelingen** in (geldig vanaf een datum, weekuren als decimaal getal). Het jaaroverzicht toont bovenaan
het actieve jaar met knoppen voor vorig en volgend jaar, daaronder 12 maandkolommen naast elkaar, en per dag per klant `gepresteerd/te presteren` in `uu:mm`
(gepresteerd is voorlopig altijd `0:00`). Onderaan elke maand staat per klant het maandtotaal. Dit is de tracer bullet door de rekenmodule en de jaaroverzichtsdienst.

- [ ] Migratie voegt weekregelingen toe (klant, geldig vanaf, weekminuten; uniek per klant en datum)
- [ ] Klantdienst: weekregeling toevoegen, aanpassen, verwijderen; weekuren ingevoerd als decimaal (bv. `37,5`) en bewaard als minuten; een klant met weekregelingen kan niet verwijderd worden
- [ ] Klantdetailscherm toont de weekregelingen met afgeleide dagwaarde (bv. `38 u → 7:36/dag`); klantenlijst toont de huidige weekuren
- [ ] Rekenmodule (puur, geen databank): basis = weekregeling met grootste geldig-vanaf ≤ dag; geen regeling → 0; zaterdag/zondag → 0; anders `round(weekminuten / 5)` weg van nul
- [ ] Tijdformattering `uu:mm`, uren mogen > 24 (`152:30`)
- [ ] Jaaroverzichtsdienst: per dag per klant gepresteerd en te presteren, weekend-vlag, en per maand per klant de totalen; laadt de jaargegevens in een paar queries
- [ ] Een klant verschijnt in een dagcel als te presteren > 0 of gepresteerd > 0; in het maandtotaal als een van beide sommen > 0
- [ ] Jaaroverzichtsscherm: `/` opent het huidige jaar, aparte route per jaar, knoppen `◀ vorig` en `volgend ▶`; CSS-grid met 12 kolommen (januari links), per dag dagnummer + weekdagletter, regels `CODE x/y` met de code in de klantkleur; weekends grijs, vandaag gemarkeerd; horizontaal scrollen op smalle schermen; maandtotalen onderaan
- [ ] Zonder klanten toont het jaaroverzicht de boodschap dat er eerst een klant aangemaakt moet worden, met een link naar Klanten
- [ ] Scenariotests (via de diensten): 40 u → 8:00 op ma–vr en 0 in het weekend; 38 u → 7:36; 37,75 u → correct afgerond op de minuut; regeling die midden in een week wisselt; geen te presteren vóór de eerste geldig-vanaf; maandtotaal = som van de dagen; klant zonder regeling verschijnt niet
- [ ] `dotnet build` en `dotnet test` slagen
