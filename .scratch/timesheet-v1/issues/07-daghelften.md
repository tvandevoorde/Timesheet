# 07: Daghelften

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 06 (Afwezigheden voor een hele dag)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** een **Afwezigheid** kan ook alleen de voormiddag of de namiddag beslaan (**Daghelft**). Een halve dag halveert de **Te presteren uren**;
registraties op die dag moeten in de andere daghelft vallen. De grens tussen voormiddag en namiddag stel ik in op het algemene instellingenscherm (standaard 12:00).

- [ ] Migratie voegt instellingen toe (één rij, daghelftgrens, standaard 12:00)
- [ ] Instellingendienst en scherm Instellingen → Algemeen: daghelftgrens opvragen en aanpassen in stappen van 5 minuten; aanpassen controleert bestaande registraties niet opnieuw
- [ ] Afwezigheidsdienst: deel hele dag / voormiddag / namiddag; VM/NM alleen bij een losse dag (van = tot); een hele dag sluit elke andere afwezigheid op die dag uit; per daghelft hoogstens één afwezigheid; VM + NM op dezelfde dag toegestaan
- [ ] Rekenmodule: voormiddag = `round(basis / 2)`, namiddag = `basis − voormiddag`; elke halve afwezigheid trekt zijn deel af; VM + NM → 0
- [ ] Registratiedienst: VM afwezig → start ≥ grens; NM afwezig → stop ≤ grens; VM + NM → geweigerd
- [ ] Afwezigheidsdienst: een halve dag afwezigheid wordt geweigerd als bestaande registraties daardoor in de afwezige daghelft vallen (foutmelding met die registraties)
- [ ] Jaaroverzicht: bij een halve dag blijven de klantregels staan met markering `½V` of `½N` en het label van de soort; bij VM + NM beide labels
- [ ] Afwezigheidsscherm: keuze deel (VM/NM alleen als van = tot), deel zichtbaar in de lijst, halve dag telt 0,5 in de totalen
- [ ] Scenariotests: 38 u + verlof VM op dinsdag + registratie 13:00–17:00 → dagoverzicht `4:00/3:48`; basis met oneven minuten (bv. 457) → VM 229 en NM 228; VM + NM → 0 te presteren; tweede VM geweigerd; hele dag + VM geweigerd; VM bij een periode geweigerd; VM afwezig en registratie 11:00–13:00 geweigerd; NM afwezig en registratie 08:00–12:00 toegestaan, 08:00–12:05 geweigerd; grens op 12:30 zetten verandert de controle voor nieuwe registraties; VM-afwezigheid toevoegen op een dag met registratie 09:00–10:00 geweigerd, met registratie 13:00–14:00 toegestaan; totaal per soort met halve dagen (`12,5 dagen`)
- [ ] `dotnet build` en `dotnet test` slagen
