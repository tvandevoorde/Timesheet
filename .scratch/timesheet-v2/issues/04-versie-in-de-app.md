# 04: Versie in de app en in /health

**Status:** ready-for-agent
Closed: 2026-12-13
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) (Versienummer)

**What to build:** onderaan de menubalk staat klein en grijs de versie van de app, bv. `v42 (a1b2c3d)`. Lokaal staat er `dev`. `/health` geeft zonder aanmelding JSON terug met de status en dezelfde versie. De workflow Publiceren geeft bij `dotnet publish` de versie mee, opgebouwd uit het run-nummer en de korte sha.

- [x] De versie wordt één keer uit de informational version van de assembly gelezen. Zonder ingestelde waarde is ze `dev`.
- [x] De versie staat onderaan de menubalk, ook op de aanmeldpagina en de pagina "geen toegang".
- [x] `/health` blijft publiek, geeft 200 als de app gezond is, en antwoordt met JSON die minstens de status en de `versie` bevat.
- [x] De stap `dotnet publish` in de workflow zet de informational version op `v<GITHUB_RUN_NUMBER> (<sha 7 tekens>)`.
- [x] E2E (bestaande `AppFixture`, uitgebreid zodat een versie ingesteld kan worden):
  - de menubalk toont de ingestelde versie, en `dev` zonder ingestelde versie;
  - `/health` zonder aanmelding bevat de versie in JSON.
- [x] `/health` blijft compatibel met de bestaande `WachtTotBereikbaarAsync` van de fixture en met `timesheet-activeer.sh` (die kijken naar status 200).
- [x] `dotnet build` en `dotnet test` blijven groen.

## Comments

Gebouwd op branch ticket-04. Versie via `AppVersie` (informational version, standaard `dev`; `Timesheet:Versie` gaat voor, gebruikt door `AppMetVersieFixture`). `/health` geeft `{"status":"Healthy","versie":"..."}` met ongewijzigde statuscode. De workflow geeft `-p:InformationalVersion` mee.

- 2026-12-13: gesloten; alle criteria gebouwd en getest (`VersieE2ETests`/`AppMetVersieFixture`, workflow Publiceren).
