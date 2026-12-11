# 04: Registraties invoeren en tonen

**Status:** closed
Closed: 2026-12-11
**Category:** enhancement
**Blocked by:** 02 (Projecten, archiveren en verwijderen), 03 (Weekregelingen en jaaroverzicht)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** op het registratiescherm voer ik voor een dag **Registraties** in: klant, project (uit de projecten van die klant), startuur, stopuur en omschrijving.
Ik zie de registraties van die dag, kan ze aanpassen en verwijderen, en zie per klant het dagtotaal `gepresteerd/te presteren`.
Het jaaroverzicht toont vanaf nu de **Gepresteerde uren**, ook op weekends, en een klik op een dag opent het registratiescherm voor die dag.

- [x] Migratie voegt registraties toe (project, datum, start, stop, omschrijving)
- [x] Registratiedienst: toevoegen, aanpassen, verwijderen, registraties van een dag (gesorteerd op start), dagtotaal per klant
- [x] Validatie: klant, project, start, stop en niet-lege omschrijving verplicht; project hoort bij de klant; nieuwe registratie niet op gearchiveerde klant of project (bestaande blijft aanpasbaar); start en stop veelvoud van 5 minuten; start < stop op dezelfde dag; geen overlap met een andere registratie van die dag over alle klanten heen (`a.start < b.stop && b.start < a.stop`, aansluitend mag)
- [x] Klanten en projecten met registraties kunnen niet verwijderd worden
- [x] Gepresteerd (klant, dag) = som van (stop − start) van de registraties op projecten van die klant; verwerkt in jaaroverzicht en maandtotalen
- [x] Registratiescherm: route met optionele datum (ISO); datumkiezer en knoppen vorige/volgende dag; formulier klant → project (gefilterd, geen gearchiveerde) → start → stop (stappen van 5 minuten) → omschrijving; live duur; lijst met tijd, klantcode, project, omschrijving, duur; aanpassen en verwijderen met bevestiging; dagtotaal per klant onder de lijst; foutmeldingen bij het formulier
- [x] Klik op een dag in het jaaroverzicht opent het registratiescherm van die datum
- [x] Scenariotests: registratie 09:00–12:30 → dagoverzicht toont 3:30 gepresteerd; overlap met dezelfde klant geweigerd; overlap met een andere klant geweigerd; aansluitend 10:00–12:00 en 12:00–13:00 toegestaan; stop vóór start geweigerd; 09:03 geweigerd; lege omschrijving geweigerd; nieuwe registratie op gearchiveerd project geweigerd, bestaande aanpassen lukt; registratie op zaterdag voor een klant met 0 te presteren is zichtbaar in de dagcel en telt mee in het maandtotaal; project met registraties verwijderen geweigerd
- [x] `dotnet build` en `dotnet test` slagen

## Comments

**2026-12-11 (implementatie):** geïmplementeerd in `0e8b659`, review-fixes in de commit erna.

- `RegistratieDienst` bevat toevoegen, aanpassen, verwijderen, `VanDagAsync` en de keuzelijsten (`KiesbareKlantenAsync` / `KiesbareProjectenAsync`). Die lijsten geven de actieve klanten en projecten terug; bij het aanpassen komen de gearchiveerde klant en het project van de registratie zelf erbij.
- Het dagtotaal per klant komt uit `JaaroverzichtDienst.DagTotaalAsync`. Zo gebruiken dagcel, maandtotaal en registratiescherm hetzelfde rekenpad (`TePresterenBerekening.GepresteerdeMinuten`). Dit wijkt bewust af van "Registratiedienst: … dagtotaal per klant".
- De uitzondering "bestaande blijft aanpasbaar" geldt zolang het project van de registratie niet wijzigt. Een registratie naar een ander, gearchiveerd project verplaatsen wordt geweigerd.
- Een klant met registraties verwijderen is geweigerd, omdat zo'n klant altijd projecten heeft. De melding noemt daarom de projecten.
- Extra, niet gevraagd:
  - De omschrijving mag maximaal 500 tekens lang zijn.
  - De overlapmelding noemt de botsende registratie (klantcode en tijden).
  - Is er maar één klant of één project, dan staat die al gekozen.
  - Na het toevoegen sluit het startuur aan op het vorige stopuur.
  - Een ongeldige datum in de route toont een boodschap.
- Tests:
  - 75 unittests en 10 E2E-tests groen. Het E2E-scenario voor registraties dekt toevoegen, live duur, overlap, aanpassen, verwijderen, dagnavigatie, de dagcel, het maandtotaal en de klik vanuit het jaaroverzicht.
  - De E2E-suite is herhaald en bleef telkens groen.