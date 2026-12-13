# Publiceren naar <domein>

De app draait self-contained (`linux-x64`, zonder .NET op de server) als systemd-service `timesheet` op
`127.0.0.1:5000`, achter Caddy dat HTTPS regelt. Publiceren gebeurt manueel vanuit GitHub Actions (workflow **Publiceren**).

| Wat | Waar op de server |
|---|---|
| Releases (laatste 5) | `/opt/timesheet/releases/<jjjjmmdduummss>-v<run-nummer>-<commit>` |
| Live release | `/opt/timesheet/current` (symlink) |
| Databank en login-sleutels | `/var/lib/timesheet` (alleen voor de service) |
| Google-gegevens, toegelaten e-mailadressen, eigenaar bestaande gegevens | `/etc/timesheet/timesheet.env` (alleen root) |
| Back-ups (dagelijks, 14 dagen) | `/var/backups/timesheet` |
| Logs | `journalctl -u timesheet -f` en `journalctl -u caddy -f` |

Vervang in de commando's hieronder `<domein>` door het domein van de app (bv. `timesheet.voorbeeld.be`) en
`<server-ip>` door het publieke IP-adres van de server. Wie niet als root inlogt maar als beheerder met sudo, gebruikt
`<beheerder>@<server-ip>` en zet `sudo` voor de commando's op de server.

## Eenmalig instellen

### 1. DNS

Maak bij je DNS-beheerder een **A-record** `<domein>` → `<server-ip>`.
Controle: `Resolve-DnsName <domein>` geeft dat adres. Caddy haalt het certificaat pas als dit klopt.

### 2. Google-aanmelding

In [Google Cloud Console](https://console.cloud.google.com/):

1. Maak een project (bv. *Timesheet*).
2. **Google Auth Platform → Branding/Audience**: type *External*; laat de status op *Testing* en voeg je eigen
   Gmail-adres toe als testgebruiker (alleen testgebruikers kunnen dan aanmelden).
3. **Clients → Create client** → *Web application*, met als **Authorized redirect URIs**:
   - `https://<domein>/signin-google`
   - `https://localhost:7090/signin-google` (lokaal ontwikkelen)
4. Noteer de **Client ID** en het **Client secret**.

### 3. Deploy-sleutel (op je eigen pc, PowerShell)

```powershell
ssh-keygen -t ed25519 -f "$HOME\.ssh\timesheet-deploy" -C github-deploy
```

Druk bij *Enter passphrase* en *Enter same passphrase again* gewoon op Enter: GitHub Actions kan geen sleutel met
wachtwoord gebruiken. (Geef in PowerShell geen `-N '""'` mee: dat wordt het wachtwoord `""`.)

De publieke sleutel gaat naar de server, de private naar GitHub. Bewaar de private sleutel verder nergens.

### 4. Server inrichten (als root)

Vanuit de root van de repo:

```powershell
scp -r deploy root@<server-ip>:/root/timesheet-deploy
ssh root@<server-ip> "DEPLOY_DOMEIN='<domein>' DEPLOY_SLEUTEL='$(Get-Content $HOME\.ssh\timesheet-deploy.pub)' bash /root/timesheet-deploy/server-setup.sh"
```

`server-setup.sh` weigert te starten zonder `DEPLOY_SLEUTEL`, en bij de eerste run zonder `DEPLOY_DOMEIN`. Het domein
is alleen kleine letters, cijfers, koppeltekens en punten, zonder `https://` of `/` (een punycode-TLD als `xn--…` mag).

Het script bewaart het domein in `/etc/timesheet/domein`. Bij een volgende run mag `DEPLOY_DOMEIN` wegblijven; dan
gebruikt het het bewaarde domein. Een **ander** domein dan het bewaarde weigert het, tenzij je ook
`DEPLOY_DOMEIN_WIJZIGEN=ja` meegeeft, zodat een herhaalde run de site niet per ongeluk naar een ander domein zet.

Het script is herhaalbaar en:

- installeert Caddy (officiële apt-bron), ICU (voor nl-BE), sqlite3, ufw en unattended-upgrades;
- maakt de servicegebruiker `timesheet` en de gebruiker `deploy` (alleen sleutel, `restrict`), die via sudo enkel
  `/usr/local/bin/timesheet-activeer` mag uitvoeren;
- installeert de service en de dagelijkse back-up;
- schrijft `/etc/caddy/Caddyfile` uit het sjabloon `deploy/Caddyfile`, met het domein ingevuld: eerst naar een
  tijdelijk bestand dat `caddy validate` moet doorstaan, pas dan over de live config;
- zet de firewall op SSH, 80 en 443;
- zet wachtwoordlogin via SSH uit, **alleen** als root al een SSH-sleutel heeft (anders sluit je jezelf buiten);
- toont op het einde de regel voor het GitHub-secret `DEPLOY_KNOWN_HOSTS`.

Vul daarna de Google-gegevens en je e-mailadres in:

```bash
ssh root@<server-ip>
nano /etc/timesheet/timesheet.env
```

### Bestaande gegevens bij de overgang naar meerdere gebruikers

Elke **Gebruiker** heeft eigen gegevens. Gegevens van vóór er gebruikers waren (v1) hebben nog geen eigenaar; bij de
opstart gaan ze in één keer naar de gebruiker met het adres uit `Timesheet__EigenaarBestaandeGegevens` in
`/etc/timesheet/timesheet.env`, bv.:

```bash
Timesheet__EigenaarBestaandeGegevens=eigenaar@voorbeeld.be
```

- Zet dit **vóór** de eerste publicatie met gebruikers. Staan er gegevens zonder eigenaar en ontbreekt de instelling,
  dan start de app niet (zie `journalctl -u timesheet`) en gaat de vorige release terug live.
- De gebruiker wordt aangemaakt als hij nog niet bestaat; het adres hoeft daarvoor niet in de toegelaten
  e-mailadressen te staan (om aan te melden natuurlijk wel). Hoofdletters en spaties maken geen verschil.
- Na de toewijzing doet de stap niets meer zolang er geen rijen zonder eigenaar bijkomen. Laat de instelling
  gewoon staan: rijen zonder eigenaar ontstaan opnieuw als iemand een back-up van vóór de overgang terugzet en er
  daarna weer een release met gebruikers live gaat (zie *Terugrollen*), of als er toch een v1-release op de databank
  draait. Staat de instelling er dan niet, dan start de app niet. Haal ze pas weg als geen van beide nog kan, bv.
  zodra er in `/var/backups/timesheet` geen back-ups van vóór de overgang meer zijn en je niet meer naar v1 teruggaat.
  Een nieuwe, lege databank heeft ze niet nodig.

### 5. GitHub

In de repo: **Settings → Environments → New environment** `productie`.

- **Deployment branches and tags**: *Selected branches* → `main` (aanbevolen).
- Optioneel **Required reviewers**: jezelf, dan vraagt elke publicatie eerst je bevestiging.
- **Environment secrets**:
  - `DEPLOY_SSH_KEY`: de volledige inhoud van `$HOME\.ssh\timesheet-deploy` (de private sleutel).
  - `DEPLOY_KNOWN_HOSTS`: de regel die `server-setup.sh` op het einde toonde (`<server-ip> ssh-ed25519 AAAA…`).
- **Environment variables**:
  - `DEPLOY_HOST`: `<server-ip>`
  - `DEPLOY_USER`: `deploy`
  - `DEPLOY_DOMAIN`: `<domein>` (zonder `https://`; de workflow gebruikt het voor de link naar de omgeving en de
    controle van `/health`)

  De workflow stopt meteen, vóór er iets geüpload wordt, als een van deze drie variabelen leeg is.

## Publiceren

**Actions → Publiceren → Run workflow**, kies `main`. De workflow:

1. bouwt en draait de unit- en E2E-tests;
2. publiceert self-contained voor `linux-x64`;
3. uploadt naar `/opt/timesheet/releases/<release>` en roept `timesheet-activeer` aan, dat de symlink omzet,
   de service herstart en `/health` controleert; faalt dat, dan gaat de vorige release terug live;
4. vraagt `https://<domein>/health` op tot het de nieuwe versie `v<run-nummer> (<korte sha>)` meldt; na 6 pogingen
   (3 s ertussen) faalt de workflow met de verwachte en de gevonden versie;
5. zet daarna de git-tag `v<run-nummer>` op de gepubliceerde commit. Faalt een stap ervoor, dan komt er geen tag.
   Dezelfde commit opnieuw publiceren geeft een nieuw run-nummer en dus een extra tag.

Alleen de job die publiceert, heeft schrijfrechten op de repo (`contents: write`), voor die tag.

Een gewijzigd `deploy/timesheet-activeer.sh` (of een ander bestand uit `deploy/`) komt niet mee met een publicatie:
kopieer de map opnieuw naar de server en draai `server-setup.sh` opnieuw (stap 4 hierboven; `DEPLOY_DOMEIN` mag
wegblijven, `DEPLOY_SLEUTEL` niet). Doe dat vóór de eerste publicatie met de versie in de naam van de release-map:
een oudere `timesheet-activeer` weigert die naam.

## Terugrollen

```bash
ssh root@<server-ip>
ls -1t /opt/timesheet/releases
timesheet-activeer <release>
```

`timesheet-activeer` aanvaardt alleen releases met een versie in de naam (`<jjjjmmdduummss>-v<run-nummer>-<commit>`).
Een release van vóór de gebruikers (v1, zonder `-v<run-nummer>`) weigert het: op de gemigreerde databank zou v1 de
gegevens van alle gebruikers aan iedereen tonen en nieuwe rijen zonder eigenaar maken.

Terug naar v1 kan alleen samen met een back-up van de databank van vóór de overgang. Alles wat sindsdien ingegeven
is, gaat dan verloren.

```bash
ssh root@<server-ip>
ls -1t /var/backups/timesheet            # kies een back-up van vóór de eerste release met gebruikers
ls -1t /opt/timesheet/releases           # en een v1-release (zonder -v<run-nummer>)
systemctl stop timesheet
cp /var/lib/timesheet/timesheet.db /root/timesheet-v2-$(date +%F).db   # de huidige databank bewaren
rm -f /var/lib/timesheet/timesheet.db-wal /var/lib/timesheet/timesheet.db-shm
install -o timesheet -g timesheet -m 0600 /var/backups/timesheet/<back-up>.db /var/lib/timesheet/timesheet.db
ln -sfn /opt/timesheet/releases/<v1-release> /opt/timesheet/current
systemctl start timesheet
curl -fsS http://127.0.0.1:5000/health
```

Back-ups blijven 14 dagen staan en de laatste 5 releases blijven bewaard: zonder back-up of v1-release van vóór de
overgang kan je niet meer naar v1. Ga je later opnieuw naar een release met gebruikers, dan wijst de opstart de
v1-gegevens weer toe aan `Timesheet__EigenaarBestaandeGegevens` (zie hierboven).

## Lokaal ontwikkelen met Google

```powershell
dotnet user-secrets set "Authenticatie:Google:ClientId" "<client id>" --project src/Timesheet.Web
dotnet user-secrets set "Authenticatie:Google:ClientSecret" "<client secret>" --project src/Timesheet.Web
dotnet user-secrets set "Authenticatie:ToegelatenEmails:0" "<jouw e-mailadres>" --project src/Timesheet.Web
# Alleen nodig als je lokale databank nog gegevens van vóór de gebruikers bevat:
dotnet user-secrets set "Timesheet:EigenaarBestaandeGegevens" "<jouw e-mailadres>" --project src/Timesheet.Web
dotnet run --project src/Timesheet.Web --launch-profile https
```

## Gitleaks lokaal

Installeer gitleaks en activeer de pre-commit hook vóór je eerste commit: zie [docs/gitleaks.md](../docs/gitleaks.md).
