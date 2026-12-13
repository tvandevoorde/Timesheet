# 04: Versie in de app en in /health

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) (Versienummer)

**What to build:** onderaan de menubalk staat klein en grijs de versie van de app, bv. `v42 (a1b2c3d)`. Lokaal staat er `dev`. `/health` geeft zonder aanmelding JSON terug met de status en dezelfde versie. De workflow Publiceren geeft bij `dotnet publish` de versie mee, opgebouwd uit het run-nummer en de korte sha.

- [ ] De versie wordt één keer uit de informational version van de assembly gelezen. Zonder ingestelde waarde is ze `dev`.
- [ ] De versie staat onderaan de menubalk, ook op de aanmeldpagina en de pagina "geen toegang".
- [ ] `/health` blijft publiek, geeft 200 als de app gezond is, en antwoordt met JSON die minstens de status en de `versie` bevat.
- [ ] De stap `dotnet publish` in de workflow zet de informational version op `v<GITHUB_RUN_NUMBER> (<sha 7 tekens>)`.
- [ ] E2E (bestaande `AppFixture`, uitgebreid zodat een versie ingesteld kan worden):
  - de menubalk toont de ingestelde versie, en `dev` zonder ingestelde versie;
  - `/health` zonder aanmelding bevat de versie in JSON.
- [ ] `/health` blijft compatibel met de bestaande `WachtTotBereikbaarAsync` van de fixture en met `timesheet-activeer.sh` (die kijken naar status 200).
- [ ] `dotnet build` en `dotnet test` blijven groen.

## Comments
