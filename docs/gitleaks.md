# Gitleaks: geen secrets of persoonlijke gegevens in de repo

De repository is publiek. [Gitleaks](https://github.com/gitleaks/gitleaks) houdt secrets, IPv4-adressen en persoonlijke e-mailadressen tegen, op drie plaatsen:

- lokaal, met de pre-commit hook in `.githooks/pre-commit` (op de gestagede wijzigingen);
- in CI, met de workflow `Gitleaks` bij elke push en pull request (volledige geschiedenis);
- als eerste job van de workflow `Publiceren`: bij een vondst wordt niet getest of gepubliceerd.

De regels staan in `.gitleaks.toml`: de standaardregels van gitleaks, plus

- IPv4-adressen, behalve `127.0.0.0/8`, `0.0.0.0` en de documentatiebereiken `192.0.2.0/24`, `198.51.100.0/24` en `203.0.113.0/24`;
- e-mailadressen, behalve op `voorbeeld.be`, `timesheet.test` en `users.noreply.github.com`.

Gebruik in voorbeelden en tests dus die adressen en bereiken. Een vals-positief los je op met een gerichte allowlist (pad én waarde) in `.gitleaks.toml`, niet door een regel af te zwakken. De build-uitvoer (`bin/` en `obj/` van de projecten) wordt niet gescand.

## Installatie op Windows (eenmalig per kloon)

1. Gitleaks installeren, versie 8.30.1 (dezelfde als in CI):

   ```powershell
   scoop install gitleaks
   # of: winget install --id Gitleaks.Gitleaks
   gitleaks version
   ```

   Scoop en winget halen het officiële zip-bestand van de [GitHub-releases](https://github.com/gitleaks/gitleaks/releases) en controleren de checksum.

2. De hook activeren, in de root van de kloon:

   ```powershell
   git config core.hooksPath .githooks
   ```

Git for Windows draait de hook met zijn eigen bash; Husky of Node is niet nodig. Zonder gitleaks weigert de hook elke commit, met een verwijzing naar deze pagina.

## Handmatig scannen

Gebruik altijd `--redact`, zodat gevonden waarden niet in je terminal of rapport belanden, en schrijf rapporten buiten de repo.

```powershell
gitleaks dir . --redact          # de werkmap
gitleaks git . --redact          # de geschiedenis van de huidige branch
gitleaks git . --redact --log-opts="--all"   # alle branches en tags
```

De pre-commit hook overslaan kan met `git commit --no-verify`, maar CI vindt de waarde dan alsnog.
