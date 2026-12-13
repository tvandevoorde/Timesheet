# 05: Publiceren controleert de versie en zet een tag

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 03, 04

Spec: [../spec.md](../spec.md) (Workflow Publiceren)

**What to build:** een publicatie is pas geslaagd als de site via HTTPS de nieuwe versie meldt. Dan zet de workflow een git-tag `v<run-nummer>` op de gepubliceerde commit. Op de server zie je aan de naam van de release-map welke versie het is.

- [x] De naam van de release-map bevat de versie (`v<run-nummer>`), naast de tijd en de sha.
- [x] De HTTPS-controle vraagt `/health` op het domein uit `vars.DEPLOY_DOMAIN`. Ze probeert opnieuw tot de JSON de nieuwe versie bevat, en faalt na de bestaande herhaalpogingen met een duidelijke melding (verwachte en gevonden versie).
- [x] Na een geslaagde controle wordt de tag `v<GITHUB_RUN_NUMBER>` op de gepubliceerde commit gezet en gepusht. Bij een falende publicatie of controle komt er geen tag.
- [x] Alleen de publicatiejob krijgt `contents: write`; de testjob en de gitleaks-stap blijven op `read`.
- [x] Een publicatie van dezelfde commit opnieuw krijgt een nieuw run-nummer en dus een nieuwe tag; dat is zo bedoeld en mag niet falen.
- [ ] Manueel geverifieerd met één echte run van Publiceren: de versie in de menubalk en in `/health` komt overeen, en de tag staat in GitHub.

## Comments

- Gebouwd op branch `ticket-05`. Logica in `.github/scripts/wacht-op-versie.sh` en `.github/scripts/releasenaam.sh`,
  getest met `bash tests/publiceren/controleer.sh` (nep-curl; ook in de testjob van Publiceren). Release-map:
  `<jjjjmmdduummss>-v<run>-<sha12>`; `timesheet-activeer` aanvaardt dat en het oude formaat. Tag via
  `git push origin <sha>:refs/tags/v<run>`: een herhaalde poging van dezelfde run is "up-to-date", geen fout.
- Open voor de eigenaar: eerst `deploy/` opnieuw op de server installeren (nieuwe `timesheet-activeer`), dan de
  manuele run van Publiceren (laatste criterium).
- 2026-12-13, na de code-review: blijft open tot de echte productierun. De gebouwde criteria zijn afgevinkt. `timesheet-activeer` aanvaardt nu alleen nog releases met `-v<run-nummer>` (een v1-release op de gemigreerde databank zou alle gegevens aan iedereen tonen; terug naar v1 kan alleen met een back-up, zie `deploy/README.md`). Nog te doen: (1) `deploy/` opnieuw naar de server kopiëren en `server-setup.sh` opnieuw draaien, zodat de nieuwe `timesheet-activeer` geïnstalleerd is; (2) daarna één run van Publiceren, en nagaan dat de versie in de menubalk en in `/health` overeenkomt en de tag `v<run-nummer>` in GitHub staat. Dan het laatste criterium afvinken en sluiten.
