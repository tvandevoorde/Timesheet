# 02: Gitleaks in CI, in Publiceren en als pre-commit hook

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 01

Spec: [../spec.md](../spec.md) (Preventie met gitleaks)

**What to build:** een commit met een secret, een echt IPv4-adres of een persoonlijk e-mailadres wordt lokaal geweigerd vóór hij gemaakt wordt, en komt ook niet door CI of door een publicatie. Een ontwikkelaar weet hoe hij de controle lokaal installeert.

- [x] Vóór toevoegen: de gitleaks-release en de GitHub Action zijn gecontroleerd op echtheid (dependency-vetting); de gekozen versie staat vast (geen `latest`).
- [x] Een gitleaks-configuratie in de root met de standaardregels plus:
  - een regel voor IPv4-adressen, behalve `127.0.0.0/8`, `0.0.0.0` en de documentatiebereiken `192.0.2.0/24`, `198.51.100.0/24`, `203.0.113.0/24`;
  - een regel voor e-mailadressen buiten `voorbeeld.be`, `timesheet.test` en `users.noreply.github.com`.
- [x] Vals-positieven in de huidige werkmap (bv. versie-achtige strings in migraties) worden met een gerichte allowlist opgelost, niet door de regel af te zwakken.
- [x] Een CI-workflow draait gitleaks bij elke push en pull request, en faalt bij een vondst.
- [x] De workflow Publiceren draait gitleaks als eerste stap; bij een vondst wordt niet getest of gepubliceerd.
- [x] Een pre-commit hook in een map in de repo, geactiveerd met `core.hooksPath`, draait gitleaks op de gestagede wijzigingen. Er komt geen Husky of Node.
- [x] De installatie (gitleaks installeren op Windows, de hook activeren) staat kort beschreven op een plek die een ontwikkelaar vindt.
- [x] Controle: gitleaks over de huidige werkmap is leeg. Een testcommit met een verzonnen e-mailadres op een niet-toegelaten domein wordt door de hook geweigerd.
- [x] Gitleaks over de **huidige geschiedenis** vindt de oude waarden wél. Zo is bewezen dat de regels werken voor ticket 03. Noteer alleen het aantal vondsten per regel, niet de waarden.

## Comments

2026-12-13, implementatie (agent):

- Vetting: gitleaks v8.30.1 (laatste release). De Action `gitleaks/gitleaks-action` is niet gebruikt; CI haalt de officiële linux-x64-release rechtstreeks op en controleert een vaste SHA-256 uit `gitleaks_8.30.1_checksums.txt` (zelf nagerekend op de download). Scoop- en winget-manifest wijzen naar hetzelfde officiële Windows-zip met dezelfde checksum als de release.
- `.gitleaks.toml`: standaardregels + `ipv4-adres` en `e-mailadres`. Eén gerichte allowlist (pad + waarde) voor het aanvalsvoorbeeld in `ToegangTests.cs`, en een padallowlist voor de build-uitvoer `src|tests/<project>/bin|obj/` (staat in .gitignore; na een build gaf `gitleaks dir .` daar honderden vondsten uit NuGet-pakketten en Playwright). De regels zijn getest met 21 gevallen via `gitleaks stdin` en een mutatiecontrole op de configuratie.
- CI: `.github/workflows/gitleaks.yml` (push, pull request, `workflow_call`), scant de volledige geschiedenis (`--all`). Publiceren roept die als eerste job aan; `testen` wacht erop.
- Hook: `.githooks/pre-commit`, uitleg in `docs/gitleaks.md` (met verwijzing vanuit `deploy/README.md`).
- Controle werkmap: 0 vondsten (ook `.scratch/` en de E2E-/unit-tests). Testcommit met een verzonnen adres op een niet-toegelaten domein: door de hook geweigerd.
- Controle geschiedenis (alle refs, `--redact`): `ipv4-adres` 15 vondsten (in 3 commits, allemaal `deploy/README.md`), `e-mailadres` 0, standaardregels 0. Het persoonlijke adres staat alleen in de auteur-/committer-gegevens, die gitleaks niet scant (ticket 03). Domein en beheerdersnaam vallen onder geen enkele regel; die moet ticket 03 apart zoeken.
- Let op: zolang de geschiedenis niet herschreven is (ticket 03), faalt de Gitleaks-workflow, en dus ook Publiceren.
