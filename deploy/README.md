# Publiceren naar <domein>

De app draait self-contained (`linux-x64`, zonder .NET op de server) als systemd-service `timesheet` op
`127.0.0.1:5000`, achter Caddy dat HTTPS regelt. Publiceren gebeurt manueel vanuit GitHub Actions (workflow **Publiceren**).

| Wat | Waar op de server |
|---|---|
| Releases (laatste 5) | `/opt/timesheet/releases/<jjjjmmdduummss-commit>` |
| Live release | `/opt/timesheet/current` (symlink) |
| Databank en login-sleutels | `/var/lib/timesheet` (alleen voor de service) |
| Google-gegevens, toegelaten e-mailadressen | `/etc/timesheet/timesheet.env` (alleen root) |
| Back-ups (dagelijks, 14 dagen) | `/var/backups/timesheet` |
| Logs | `journalctl -u timesheet -f` en `journalctl -u caddy -f` |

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

### 4. Server inrichten (als <beheerder>, met sudo)

Kopieer de map `deploy` vanuit de root van de repo naar de server en kopieer je publieke deploy-sleutel naar het klembord:

```powershell
ssh <beheerder>@<server-ip> "rm -rf ~/timesheet-deploy"
scp -r deploy <beheerder>@<server-ip>:timesheet-deploy
Get-Content "$HOME\.ssh\timesheet-deploy.pub" | Set-Clipboard
```

Meld aan op de server en start het script; plak de sleutel tussen de enkele aanhalingstekens. `DEPLOY_SLEUTEL` staat
**na** `sudo`, anders geeft sudo hem niet door:

```bash
ssh <beheerder>@<server-ip>
cd ~/timesheet-deploy
sudo DEPLOY_SLEUTEL='ssh-ed25519 AAAA… github-deploy' bash server-setup.sh 2>&1 | tee setup.log
```

`server-setup.sh` is herhaalbaar en:

- installeert Caddy (officiële apt-bron), ICU (voor nl-BE), sqlite3, ufw en unattended-upgrades;
- maakt de servicegebruiker `timesheet` en de gebruiker `deploy` (alleen sleutel, `restrict`), die via sudo enkel
  `/usr/local/bin/timesheet-activeer` mag uitvoeren;
- installeert de service, de Caddy-configuratie en de dagelijkse back-up;
- zet de firewall op SSH, 80 en 443;
- zet wachtwoordlogin en root-login via SSH uit, **alleen** als de gebruiker die het script startte (<beheerder>) al een SSH-sleutel heeft (anders sluit je jezelf buiten);
- toont op het einde de regel voor het GitHub-secret `DEPLOY_KNOWN_HOSTS`.

Vul daarna de Google-gegevens en je e-mailadres in:

```bash
sudo nano /etc/timesheet/timesheet.env
```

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

## Publiceren

**Actions → Publiceren → Run workflow**, kies `main`. De workflow:

1. bouwt en draait de unit- en E2E-tests;
2. publiceert self-contained voor `linux-x64`;
3. uploadt naar `/opt/timesheet/releases/<release>` en roept `timesheet-activeer` aan, dat de symlink omzet,
   de service herstart en `/health` controleert; faalt dat, dan gaat de vorige release terug live;
4. controleert `https://<domein>/health`.

## Terugrollen

```bash
ssh <beheerder>@<server-ip>
ls -1t /opt/timesheet/releases
sudo timesheet-activeer <release>
```

## Lokaal ontwikkelen met Google

```powershell
dotnet user-secrets set "Authenticatie:Google:ClientId" "<client id>" --project src/Timesheet.Web
dotnet user-secrets set "Authenticatie:Google:ClientSecret" "<client secret>" --project src/Timesheet.Web
dotnet user-secrets set "Authenticatie:ToegelatenEmails:0" "<jouw e-mailadres>" --project src/Timesheet.Web
dotnet run --project src/Timesheet.Web --launch-profile https
```
