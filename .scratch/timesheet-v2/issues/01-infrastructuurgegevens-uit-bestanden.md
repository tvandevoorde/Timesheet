# 01: Infrastructuurgegevens uit de bestanden

**Status:** ready-for-agent
Closed: 2026-12-13
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) (Opkuis van de bestanden)

> De repository is publiek. Schrijf het echte IP, de echte beheerdersnaam, het productiedomein of een persoonlijk e-mailadres nergens, ook niet in dit ticket, de commitboodschap of de comments.

**What to build:** de repository bevat in de huidige bestanden geen enkel echt IP-adres, geen echte beheerdersnaam en geen productiedomein meer. De deploy-documentatie gebruikt placeholders. Het domein komt in de workflow uit een GitHub-variabele en op de server uit het installatiescript, zodat een nieuwe installatie zonder de repo aan te passen een ander domein kan gebruiken.

- [x] `deploy/README.md` gebruikt `<server-ip>`, `<beheerder>` en `<domein>` overal waar nu echte waarden staan, ook in de titel en in de voorbeeldcommando's.
- [x] De README legt uit dat de GitHub-variabele `DEPLOY_DOMAIN` (naast de bestaande `DEPLOY_HOST` en `DEPLOY_USER`) ingesteld moet worden.
- [x] De Caddyfile in de repo is een sjabloon met een domein-placeholder; `server-setup.sh` krijgt het domein mee (zoals `DEPLOY_SLEUTEL`), weigert te starten zonder, en schrijft de echte Caddyfile op de server.
- [x] De workflow Publiceren gebruikt `vars.DEPLOY_DOMAIN` voor `environment.url` en voor de HTTPS-controle van `/health`.
- [x] Zoeken in de werkmap (alle getrackte bestanden) op het oude IP, de oude beheerdersnaam en het oude domein levert niets meer op.
- [x] `dotnet build` en `dotnet test` blijven groen.

## Comments

- Geïmplementeerd. `deploy/Caddyfile` is een sjabloon met `<domein>`; `server-setup.sh` krijgt het domein via `DEPLOY_DOMEIN` (naast `DEPLOY_SLEUTEL`), weigert zonder of met een ongeldig domein (alleen kleine letters, cijfers, koppeltekens en punten, zodat de `sed`-vervanging veilig is) en schrijft `/etc/caddy/Caddyfile`. Let op de naam: op de server heet de variabele `DEPLOY_DOMEIN` (Nederlands, zoals `DEPLOY_SLEUTEL`), in GitHub `DEPLOY_DOMAIN` (zoals de ticket vraagt, naast `DEPLOY_HOST`/`DEPLOY_USER`).
- De oude beheerdersnaam stond niet meer in de huidige bestanden (alleen in de geschiedenis, via een teruggedraaide commit); de README vermeldt `<beheerder>` als alternatief voor root-login. De geschiedenis zelf is voor het ticket over het herschrijven.
- Geverifieerd: `bash -n` op `server-setup.sh`, de domeincontrole en de `sed`-vervanging los getest, YAML-parse van de workflow, `dotnet build` en `dotnet test tests/Timesheet.Tests` groen, `git grep` op de oude waarden leeg (ook in `.scratch/`).
- Bij een volgende publicatie: eerst de omgevingsvariabele `DEPLOY_DOMAIN` in de environment `productie` aanmaken, anders faalt de HTTPS-controle.
- Review-fixes: `server-setup.sh` bewaart het domein in `/etc/timesheet/domein`; een volgende run zonder `DEPLOY_DOMEIN` gebruikt dat, een afwijkend domein wordt geweigerd tenzij `DEPLOY_DOMEIN_WIJZIGEN=ja`. De Caddyfile wordt naar een tijdelijk bestand gerenderd, met `caddy validate` gecontroleerd en pas dan over `/etc/caddy/Caddyfile` gezet (ontbrekend of ongeldig sjabloon laat de live config staan). De domeinregex laat een punycode-TLD (`xn--…`) toe, nog steeds zonder `/`, `&` of `\`. De workflow Publiceren stopt als eerste stap met een `::error::` als `DEPLOY_DOMAIN`, `DEPLOY_HOST` of `DEPLOY_USER` leeg is. README bijgewerkt. Geverifieerd met Git Bash in een tijdelijke map: de functies `kies_domein` en `installeer_caddyfile` uit het script (met een `caddy`-stub) over 22 gevallen, het echte sjabloon gerenderd, `bash -n`, de controlestap van de workflow los gedraaid en de YAML geparsed.
- Gesloten: alle acceptatiecriteria gehaald, code-review (Standards, Spec, Adversarial) verwerkt op branch `timesheet-v2`. Er is bewust geen geautomatiseerde test voor `server-setup.sh` (plan.md §8 kent geen deploy-tests).
