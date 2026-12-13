# 05: Publiceren controleert de versie en zet een tag

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 03, 04

Spec: [../spec.md](../spec.md) (Workflow Publiceren)

**What to build:** een publicatie is pas geslaagd als de site via HTTPS de nieuwe versie meldt. Dan zet de workflow een git-tag `v<run-nummer>` op de gepubliceerde commit. Op de server zie je aan de naam van de release-map welke versie het is.

- [ ] De naam van de release-map bevat de versie (`v<run-nummer>`), naast de tijd en de sha.
- [ ] De HTTPS-controle vraagt `/health` op het domein uit `vars.DEPLOY_DOMAIN`. Ze probeert opnieuw tot de JSON de nieuwe versie bevat, en faalt na de bestaande herhaalpogingen met een duidelijke melding (verwachte en gevonden versie).
- [ ] Na een geslaagde controle wordt de tag `v<GITHUB_RUN_NUMBER>` op de gepubliceerde commit gezet en gepusht. Bij een falende publicatie of controle komt er geen tag.
- [ ] Alleen de publicatiejob krijgt `contents: write`; de testjob en de gitleaks-stap blijven op `read`.
- [ ] Een publicatie van dezelfde commit opnieuw krijgt een nieuw run-nummer en dus een nieuwe tag; dat is zo bedoeld en mag niet falen.
- [ ] Manueel geverifieerd met één echte run van Publiceren: de versie in de menubalk en in `/health` komt overeen, en de tag staat in GitHub.

## Comments
