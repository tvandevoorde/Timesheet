# 02: Gitleaks in CI, in Publiceren en als pre-commit hook

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 01

Spec: [../spec.md](../spec.md) (Preventie met gitleaks)

**What to build:** een commit met een secret, een echt IPv4-adres of een persoonlijk e-mailadres wordt lokaal geweigerd vóór hij gemaakt wordt, en komt ook niet door CI of door een publicatie. Een ontwikkelaar weet hoe hij de controle lokaal installeert.

- [ ] Vóór toevoegen: de gitleaks-release en de GitHub Action zijn gecontroleerd op echtheid (dependency-vetting); de gekozen versie staat vast (geen `latest`).
- [ ] Een gitleaks-configuratie in de root met de standaardregels plus:
  - een regel voor IPv4-adressen, behalve `127.0.0.0/8`, `0.0.0.0` en de documentatiebereiken `192.0.2.0/24`, `198.51.100.0/24`, `203.0.113.0/24`;
  - een regel voor e-mailadressen buiten `voorbeeld.be`, `timesheet.test` en `users.noreply.github.com`.
- [ ] Vals-positieven in de huidige werkmap (bv. versie-achtige strings in migraties) worden met een gerichte allowlist opgelost, niet door de regel af te zwakken.
- [ ] Een CI-workflow draait gitleaks bij elke push en pull request, en faalt bij een vondst.
- [ ] De workflow Publiceren draait gitleaks als eerste stap; bij een vondst wordt niet getest of gepubliceerd.
- [ ] Een pre-commit hook in een map in de repo, geactiveerd met `core.hooksPath`, draait gitleaks op de gestagede wijzigingen. Er komt geen Husky of Node.
- [ ] De installatie (gitleaks installeren op Windows, de hook activeren) staat kort beschreven op een plek die een ontwikkelaar vindt.
- [ ] Controle: gitleaks over de huidige werkmap is leeg. Een testcommit met een verzonnen e-mailadres op een niet-toegelaten domein wordt door de hook geweigerd.
- [ ] Gitleaks over de **huidige geschiedenis** vindt de oude waarden wél. Zo is bewezen dat de regels werken voor ticket 03. Noteer alleen het aantal vondsten per regel, niet de waarden.

## Comments
