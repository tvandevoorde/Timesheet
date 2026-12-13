# Gitleaks: geen secrets of persoonlijke gegevens in de repo

De repository is publiek. [Gitleaks](https://github.com/gitleaks/gitleaks) houdt secrets, IPv4-adressen en persoonlijke e-mailadressen tegen, op drie plaatsen:

- lokaal, met de pre-commit hook in `.githooks/pre-commit` (op de gestagede wijzigingen);
- in CI, met de workflow `Gitleaks` bij elke push en pull request (volledige geschiedenis);
- als eerste job van de workflow `Publiceren`: bij een vondst wordt niet getest of gepubliceerd.

De regels staan in `.gitleaks.toml`: de standaardregels van gitleaks, plus

- IPv4-adressen, behalve `127.0.0.0/8`, `0.0.0.0` en de documentatiebereiken `192.0.2.0/24`, `198.51.100.0/24` en `203.0.113.0/24`;
- e-mailadressen, behalve op `voorbeeld.be`, `timesheet.test` en `users.noreply.github.com`, en het adres `noreply@github.com` (de committer van commits die GitHub zelf maakt).

Gebruik in voorbeelden en tests dus die adressen en bereiken. Een vals-positief los je op met een gerichte allowlist (pad én waarde) in `.gitleaks.toml`, niet door een regel af te zwakken; een `.gitleaksignore` of een `gitleaks:allow`-commentaar telt in CI niet. Versiereeksen van vijf of meer cijfergroepen (`1.2.3.4.5`) zijn zo'n gerichte allowlist.

De build-uitvoer (`bin/` en `obj/` van de projecten) wordt niet gescand, zodat `gitleaks dir .` na een build bruikbaar blijft. Daarom faalt CI als er onder `src/*/` of `tests/*/` ooit iets in `bin/` of `obj/` gecommit is.

Gitleaks scant de auteur- en committer-gegevens van commits niet. Die controleren de hook (je `user.email`, of `GIT_AUTHOR_EMAIL`/`GIT_COMMITTER_EMAIL` als die gezet zijn) en CI (alle commits) apart, met dezelfde domeinen (`.githooks/toegelaten-adressen.sh`). Gebruik je GitHub-noreply-adres:

```powershell
git config user.email <id>+<naam>@users.noreply.github.com
```

## Installatie op Windows (eenmalig per kloon)

1. Gitleaks installeren, in dezelfde versie als CI. De versie staat op één plek: `GITLEAKS_VERSIE` in `.github/workflows/gitleaks.yml` (nu 8.30.1). De hook waarschuwt als je lokale versie afwijkt.

   ```powershell
   scoop install gitleaks@8.30.1
   # of: winget install --id Gitleaks.Gitleaks --version 8.30.1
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

## De eigen regels testen

`tests/gitleaks/gevallen/` bevat verzonnen gevallen; `tests/gitleaks/verwacht.txt` zegt per geval hoeveel vondsten van welke regel er moeten zijn. CI draait dit bij elke run. Lokaal, met de bash van Git for Windows:

```powershell
bash tests/gitleaks/controleer.sh
```

De gevallen gaan via `gitleaks stdin` (zonder pad); de gewone scans slaan die map over met een padallowlist. Een nieuw geval voeg je aan beide bestanden toe; een bestand dat niet in `verwacht.txt` staat, laat de test falen.
