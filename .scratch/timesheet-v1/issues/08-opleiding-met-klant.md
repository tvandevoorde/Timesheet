# 08: Opleiding met klant

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 07 (Daghelften)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** bij een **Opleiding** kan ik optioneel één **Klant** aanduiden. Voor die klant tellen de **Te presteren uren** van die (halve) dag
dan als **Gepresteerde uren**; voor de andere klanten valt die (halve) dag weg uit de te presteren uren.

- [ ] Afwezigheidsdienst: optionele klant, alleen toegestaan bij Opleiding en alleen een niet-gearchiveerde klant; zichtbaar en aanpasbaar in de lijst
- [ ] Een klant waarnaar een afwezigheid verwijst kan niet verwijderd worden
- [ ] Rekenmodule: bij Opleiding met klant K en minuten m (hele dag of daghelft): voor K blijft te presteren ongewijzigd en komt m bij gepresteerd; voor andere klanten te presteren − m
- [ ] Registraties op een opleidingsdag volgen dezelfde regels als bij elke andere afwezigheid (ook voor klant K)
- [ ] Jaaroverzicht: bij een hele dag opleiding met klant blijft de regel van K zichtbaar (bv. `A 8:00/8:00`) naast het label `Opl.`; andere klanten verdwijnen; maandtotalen nemen de opleidingsminuten mee als gepresteerd voor K
- [ ] Afwezigheidsscherm: klantkeuze alleen zichtbaar bij soort Opleiding
- [ ] Scenariotests: A 40 u, B 16 u, opleiding hele dag dinsdag met klant A → A `8:00/8:00`, B te presteren 0; opleiding VM met klant A → A krijgt 4:00 gepresteerd en behoudt 8:00 te presteren, B houdt de helft; opleiding zonder klant → alle klanten 0; klant bij Ziekte of Verlof geweigerd; gearchiveerde klant geweigerd; maandtotaal van A bevat de opleidingsuren
- [ ] `dotnet build` en `dotnet test` slagen
