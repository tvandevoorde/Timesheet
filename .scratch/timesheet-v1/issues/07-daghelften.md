# 07: Daghelften

**Status:** closed
Closed: 2026-12-12
**Category:** enhancement
**Blocked by:** 06 (Afwezigheden voor een hele dag)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** een **Afwezigheid** kan ook alleen de voormiddag of de namiddag beslaan (**Daghelft**). Een halve dag halveert de **Te presteren uren**;
registraties op die dag moeten in de andere daghelft vallen. De grens tussen voormiddag en namiddag stel ik in op het algemene instellingenscherm (standaard 12:00).

- [x] Migratie voegt instellingen toe (één rij, daghelftgrens, standaard 12:00)
- [x] Instellingendienst en scherm Instellingen → Algemeen: daghelftgrens opvragen en aanpassen in stappen van 5 minuten; aanpassen controleert bestaande registraties niet opnieuw
- [x] Afwezigheidsdienst: deel hele dag / voormiddag / namiddag; VM/NM alleen bij een losse dag (van = tot); een hele dag sluit elke andere afwezigheid op die dag uit; per daghelft hoogstens één afwezigheid; VM + NM op dezelfde dag toegestaan
- [x] Rekenmodule: voormiddag = `round(basis / 2)`, namiddag = `basis − voormiddag`; elke halve afwezigheid trekt zijn deel af; VM + NM → 0
- [x] Registratiedienst: VM afwezig → start ≥ grens; NM afwezig → stop ≤ grens; VM + NM → geweigerd
- [x] Afwezigheidsdienst: een halve dag afwezigheid wordt geweigerd als bestaande registraties daardoor in de afwezige daghelft vallen (foutmelding met die registraties)
- [x] Jaaroverzicht: bij een halve dag blijven de klantregels staan met markering `½V` of `½N` en het label van de soort; bij VM + NM beide labels
- [x] Afwezigheidsscherm: keuze deel (VM/NM alleen als van = tot), deel zichtbaar in de lijst, halve dag telt 0,5 in de totalen
- [x] Scenariotests: 38 u + verlof VM op dinsdag + registratie 13:00–17:00 → dagoverzicht `4:00/3:48`; basis met oneven minuten (bv. 457) → VM 229 en NM 228; VM + NM → 0 te presteren; tweede VM geweigerd; hele dag + VM geweigerd; VM bij een periode geweigerd; VM afwezig en registratie 11:00–13:00 geweigerd; NM afwezig en registratie 08:00–12:00 toegestaan, 08:00–12:05 geweigerd; grens op 12:30 zetten verandert de controle voor nieuwe registraties; VM-afwezigheid toevoegen op een dag met registratie 09:00–10:00 geweigerd, met registratie 13:00–14:00 toegestaan; totaal per soort met halve dagen (`12,5 dagen`)
- [x] `dotnet build` en `dotnet test` slagen

## Comments

**2026-12-12 (implementatie):** op branch `integratie/07-daghelften`. `164708e` (ticket), merge `84eefd4`; review-fixes samen met ticket 08 in `fff912b`, merge `35bc406`.

- **Instellingen:** één rij met de daghelftgrens, standaard 12:00 (migratie `AlgemeneInstellingen`). De grens is verplicht en een veelvoud van 5 minuten. Ze aanpassen controleert bestaande registraties niet opnieuw.
- **Rekenregels:** `TePresterenBerekening.DeelMinuten`: VM = round(basis/2), NM = de rest. `TePresteren` trekt elke afwezigheid af.
- **Hele dag of halve dag:** wat een afwezigheid voor registraties betekent (hele dag, VM of NM) beslist `AfwezigheidRegels`. De tekst staat in `Afwezigheidsweergave` en wordt gebruikt in zowel de melding als de foutmelding.
- **Interpretaties:**
  - VM + NM telt als een hele dag, zowel voor registraties als voor een nieuwe afwezigheid.
  - Een nieuwe halve dag wordt getoetst samen met de afwezigheid in de andere daghelft.
- **Extra:**
  - Het registratiescherm meldt de grens bij een halve dag.
  - Het begrip **Daghelftgrens** staat in `GLOSSARY.md`.