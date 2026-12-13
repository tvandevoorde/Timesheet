# 01: Infrastructuurgegevens uit de bestanden

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) (Opkuis van de bestanden)

> De repository is publiek. Schrijf het echte IP, de echte beheerdersnaam, het productiedomein of een persoonlijk e-mailadres nergens, ook niet in dit ticket, de commitboodschap of de comments.

**What to build:** de repository bevat in de huidige bestanden geen enkel echt IP-adres, geen echte beheerdersnaam en geen productiedomein meer. De deploy-documentatie gebruikt placeholders. Het domein komt in de workflow uit een GitHub-variabele en op de server uit het installatiescript, zodat een nieuwe installatie zonder de repo aan te passen een ander domein kan gebruiken.

- [ ] `deploy/README.md` gebruikt `<server-ip>`, `<beheerder>` en `<domein>` overal waar nu echte waarden staan, ook in de titel en in de voorbeeldcommando's.
- [ ] De README legt uit dat de GitHub-variabele `DEPLOY_DOMAIN` (naast de bestaande `DEPLOY_HOST` en `DEPLOY_USER`) ingesteld moet worden.
- [ ] De Caddyfile in de repo is een sjabloon met een domein-placeholder; `server-setup.sh` krijgt het domein mee (zoals `DEPLOY_SLEUTEL`), weigert te starten zonder, en schrijft de echte Caddyfile op de server.
- [ ] De workflow Publiceren gebruikt `vars.DEPLOY_DOMAIN` voor `environment.url` en voor de HTTPS-controle van `/health`.
- [ ] Zoeken in de werkmap (alle getrackte bestanden) op het oude IP, de oude beheerdersnaam en het oude domein levert niets meer op.
- [ ] `dotnet build` en `dotnet test` blijven groen.

## Comments
