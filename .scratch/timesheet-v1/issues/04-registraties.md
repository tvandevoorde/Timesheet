# 04: Registraties invoeren en tonen

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 02 (Projecten, archiveren en verwijderen), 03 (Weekregelingen en jaaroverzicht)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** op het registratiescherm voer ik voor een dag **Registraties** in: klant, project (uit de projecten van die klant), startuur, stopuur en omschrijving.
Ik zie de registraties van die dag, kan ze aanpassen en verwijderen, en zie per klant het dagtotaal `gepresteerd/te presteren`.
Het jaaroverzicht toont vanaf nu de **Gepresteerde uren**, ook op weekends, en een klik op een dag opent het registratiescherm voor die dag.

- [ ] Migratie voegt registraties toe (project, datum, start, stop, omschrijving)
- [ ] Registratiedienst: toevoegen, aanpassen, verwijderen, registraties van een dag (gesorteerd op start), dagtotaal per klant
- [ ] Validatie: klant, project, start, stop en niet-lege omschrijving verplicht; project hoort bij de klant; nieuwe registratie niet op gearchiveerde klant of project (bestaande blijft aanpasbaar); start en stop veelvoud van 5 minuten; start < stop op dezelfde dag; geen overlap met een andere registratie van die dag over alle klanten heen (`a.start < b.stop && b.start < a.stop`, aansluitend mag)
- [ ] Klanten en projecten met registraties kunnen niet verwijderd worden
- [ ] Gepresteerd (klant, dag) = som van (stop − start) van de registraties op projecten van die klant; verwerkt in jaaroverzicht en maandtotalen
- [ ] Registratiescherm: route met optionele datum (ISO); datumkiezer en knoppen vorige/volgende dag; formulier klant → project (gefilterd, geen gearchiveerde) → start → stop (stappen van 5 minuten) → omschrijving; live duur; lijst met tijd, klantcode, project, omschrijving, duur; aanpassen en verwijderen met bevestiging; dagtotaal per klant onder de lijst; foutmeldingen bij het formulier
- [ ] Klik op een dag in het jaaroverzicht opent het registratiescherm van die datum
- [ ] Scenariotests: registratie 09:00–12:30 → dagoverzicht toont 3:30 gepresteerd; overlap met dezelfde klant geweigerd; overlap met een andere klant geweigerd; aansluitend 10:00–12:00 en 12:00–13:00 toegestaan; stop vóór start geweigerd; 09:03 geweigerd; lege omschrijving geweigerd; nieuwe registratie op gearchiveerd project geweigerd, bestaande aanpassen lukt; registratie op zaterdag voor een klant met 0 te presteren is zichtbaar in de dagcel en telt mee in het maandtotaal; project met registraties verwijderen geweigerd
- [ ] `dotnet build` en `dotnet test` slagen
