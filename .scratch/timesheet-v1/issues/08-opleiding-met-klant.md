# 08: Opleiding met klant

**Status:** closed
Closed: 2026-12-12
**Category:** enhancement
**Blocked by:** 07 (Daghelften)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** bij een **Opleiding** kan ik optioneel één **Klant** aanduiden. Voor die klant tellen de **Te presteren uren** van die (halve) dag
dan als **Gepresteerde uren**; voor de andere klanten valt die (halve) dag weg uit de te presteren uren.

- [x] Afwezigheidsdienst: optionele klant, alleen toegestaan bij Opleiding en alleen een niet-gearchiveerde klant; zichtbaar en aanpasbaar in de lijst
- [x] Een klant waarnaar een afwezigheid verwijst kan niet verwijderd worden
- [x] Rekenmodule: bij Opleiding met klant K en minuten m (hele dag of daghelft): voor K blijft te presteren ongewijzigd en komt m bij gepresteerd; voor andere klanten te presteren − m
- [x] Registraties op een opleidingsdag volgen dezelfde regels als bij elke andere afwezigheid (ook voor klant K)
- [x] Jaaroverzicht: bij een hele dag opleiding met klant blijft de regel van K zichtbaar (bv. `A 8:00/8:00`) naast het label `Opl.`; andere klanten verdwijnen; maandtotalen nemen de opleidingsminuten mee als gepresteerd voor K
- [x] Afwezigheidsscherm: klantkeuze alleen zichtbaar bij soort Opleiding
- [x] Scenariotests: A 40 u, B 16 u, opleiding hele dag dinsdag met klant A → A `8:00/8:00`, B te presteren 0; opleiding VM met klant A → A krijgt 4:00 gepresteerd en behoudt 8:00 te presteren, B houdt de helft; opleiding zonder klant → alle klanten 0; klant bij Ziekte of Verlof geweigerd; gearchiveerde klant geweigerd; maandtotaal van A bevat de opleidingsuren
- [x] `dotnet build` en `dotnet test` slagen

## Comments

**2026-12-12 (implementatie):** op branch `integratie/07-daghelften`. `6f1c52c` + `bee0ce7`, merge `2c6315e`; review-fixes samen met ticket 07 in `fff912b`, merge `35bc406`.

- **Geen migratie:** `Afwezigheid.KlantId` bestond al.
- **Rekenregel:** `TePresterenBerekening` volgt plan.md §4.3 per afwezigheid:
  - klant K: te presteren blijft gelijk, gepresteerd + m;
  - andere klanten: te presteren − m.
  De regel van K blijft in het jaaroverzicht staan omdat er gepresteerde uren zijn.
- **Interpretaties:**
  - Een bestaande opleiding mag haar intussen gearchiveerde klant behouden bij aanpassen, naar analogie met registraties op een gearchiveerd project (§5.1).
  - Naar een andere gearchiveerde klant wisselen wordt geweigerd.
  - `AfwezigheidDienst.KiesbareKlantenAsync` geeft de klanten die gekozen kunnen worden.
- **Extra:** de tooltip van het label noemt de klant ("…, voor A").
- **Bewust weggelaten:** de melding op het registratiescherm zegt niet "geen te presteren uren", omdat dat bij een opleiding met klant niet klopt.
- **Mee opgelost in de review-ronde (uit de review van de volledige repo):**
  - Het jaaroverzicht en het registratiescherm crashen niet meer bij jaren of dagen buiten 1–9999 (`Kalenderdag`).
  - Een afwezigheid op een latere feestdag telt niet meer mee in het totaal per soort.
  - Het deel van de dag wordt gevalideerd.
- **Tests:**
  - Na de review-ronde: 167 unittests en 17 E2E-tests groen; de E2E-suite is herhaald.
  - Eén keer faalden twee E2E-tests in de eerste run meteen na een build: een timeout en een screenshot. Daarna bleef alles groen.