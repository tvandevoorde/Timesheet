#!/usr/bin/env bash
# Eenmalige (en herhaalbare) inrichting van de Ubuntu-server voor Timesheet. Uitvoeren als root, vanuit de map deploy:
#   DEPLOY_DOMEIN='timesheet.voorbeeld.be' DEPLOY_SLEUTEL='ssh-ed25519 AAAA… github-deploy' bash server-setup.sh
# Het domein wordt bij de eerste run bewaard in /etc/timesheet/domein; later mag DEPLOY_DOMEIN wegblijven.
# Een ander domein dan het bewaarde vraagt bovendien DEPLOY_DOMEIN_WIJZIGEN=ja.
# Zie deploy/README.md voor de volledige stappen.
set -euo pipefail

MAP="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEPLOY_SLEUTEL="${DEPLOY_SLEUTEL:-}"
DOMEIN_BESTAND=/etc/timesheet/domein

# Kleine letters, cijfers, koppeltekens en punten, zonder schema; de TLD is letters of punycode (xn--…).
# Daardoor kan het domein niets breken in de sed-vervanging (geen /, & of \).
geldig_domein() {
    [[ "$1" =~ ^([a-z0-9]([a-z0-9-]*[a-z0-9])?\.)+([a-z]{2,}|xn--[a-z0-9-]*[a-z0-9])$ ]]
}

# Zet DOMEIN uit DEPLOY_DOMEIN of het bewaarde domein (bestand $1). Weigert een afwijkend domein zonder
# DEPLOY_DOMEIN_WIJZIGEN=ja, zodat een herhaalde run de site niet stilletjes naar een ander domein zet.
kies_domein() {
    local bewaard="" gevraagd="${DEPLOY_DOMEIN:-}"
    [[ -f "$1" ]] && bewaard="$(<"$1")"
    if [[ -z "$gevraagd" ]]; then
        gevraagd="$bewaard"
    elif [[ -n "$bewaard" && "$gevraagd" != "$bewaard" && "${DEPLOY_DOMEIN_WIJZIGEN:-}" != ja ]]; then
        echo "Deze server draait al voor '$bewaard' (zie $1), niet voor '$gevraagd'." >&2
        echo "Laat DEPLOY_DOMEIN weg om het bewaarde domein te houden, of zet DEPLOY_DOMEIN_WIJZIGEN=ja om echt te wisselen." >&2
        return 1
    fi
    if ! geldig_domein "$gevraagd"; then
        echo "Geef het domein mee (kleine letters, zonder https://): DEPLOY_DOMEIN='timesheet.voorbeeld.be' bash server-setup.sh" >&2
        return 1
    fi
    DOMEIN="$gevraagd"
}

# Rendert sjabloon $1 met domein $3 naar een tijdelijk bestand naast $2, valideert dat met Caddy en zet het
# pas dan op zijn plaats. Ontbreekt het sjabloon of is het resultaat ongeldig, dan blijft $2 ongewijzigd.
installeer_caddyfile() {
    local tijdelijk
    tijdelijk="$(mktemp "$2.XXXXXX")"
    if sed "s/<domein>/$3/g" "$1" > "$tijdelijk" \
        && caddy validate --config "$tijdelijk" --adapter caddyfile \
        && chmod 0644 "$tijdelijk" \
        && mv -f "$tijdelijk" "$2"; then
        return 0
    fi
    rm -f "$tijdelijk"
    echo "Caddyfile niet geïnstalleerd; $2 is ongewijzigd." >&2
    return 1
}

if [[ $EUID -ne 0 ]]; then
    echo "Voer dit script uit als root." >&2
    exit 1
fi
if [[ ! "$DEPLOY_SLEUTEL" =~ ^ssh-(ed25519|rsa)\  ]]; then
    echo "Geef de publieke deploy-sleutel mee: DEPLOY_SLEUTEL='ssh-ed25519 AAAA…' bash server-setup.sh" >&2
    exit 1
fi
kies_domein "$DOMEIN_BESTAND" || exit 1

stap() { echo; echo "==> $*"; }

stap "Pakketten"
export DEBIAN_FRONTEND=noninteractive
apt-get update
apt-get install -y curl gnupg ca-certificates debian-keyring debian-archive-keyring apt-transport-https \
    ufw unattended-upgrades sqlite3
# ICU voor de nl-BE-cultuur (self-contained .NET gebruikt de ICU van het systeem).
icu="$(apt-cache search --names-only '^libicu[0-9]+$' | awk '{print $1}' | sort -V | tail -n 1)"
apt-get install -y "$icu"

stap "Caddy (officiële apt-bron)"
if [[ ! -f /usr/share/keyrings/caddy-stable-archive-keyring.gpg ]]; then
    curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' \
        | gpg --dearmor -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
    curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' \
        > /etc/apt/sources.list.d/caddy-stable.list
    apt-get update
fi
apt-get install -y caddy
# De Caddyfile in de repo is een sjabloon; het domein is hierboven gecontroleerd, dus veilig voor sed.
installeer_caddyfile "$MAP/Caddyfile" /etc/caddy/Caddyfile "$DOMEIN"
install -d -m 0750 -o root -g root /etc/timesheet
printf '%s\n' "$DOMEIN" > "$DOMEIN_BESTAND"
chmod 0644 "$DOMEIN_BESTAND"
echo "Domein: $DOMEIN (bewaard in $DOMEIN_BESTAND)"
systemctl enable caddy
systemctl reload-or-restart caddy

stap "Gebruikers"
id timesheet &>/dev/null || useradd --system --no-create-home --home-dir /nonexistent --shell /usr/sbin/nologin timesheet
id deploy &>/dev/null || useradd --create-home --shell /bin/bash deploy
install -d -m 0700 -o deploy -g deploy /home/deploy/.ssh
# restrict: geen port forwarding, agent forwarding of pty; alleen commando's.
echo "restrict $DEPLOY_SLEUTEL" > /home/deploy/.ssh/authorized_keys
chown deploy:deploy /home/deploy/.ssh/authorized_keys
chmod 0600 /home/deploy/.ssh/authorized_keys

stap "Mappen"
install -d -m 0755 -o root -g root /opt/timesheet
install -d -m 0755 -o deploy -g deploy /opt/timesheet/releases
install -d -m 0750 -o root -g root /etc/timesheet
if [[ ! -f /etc/timesheet/timesheet.env ]]; then
    install -m 0600 -o root -g root "$MAP/timesheet.env.voorbeeld" /etc/timesheet/timesheet.env
    echo "Nieuw: /etc/timesheet/timesheet.env — vul de Google-gegevens en je e-mailadres in."
fi

stap "Activeringsscript en sudo-recht voor deploy"
install -m 0755 -o root -g root "$MAP/timesheet-activeer.sh" /usr/local/bin/timesheet-activeer
echo 'deploy ALL=(root) NOPASSWD: /usr/local/bin/timesheet-activeer' > /etc/sudoers.d/timesheet-deploy
chmod 0440 /etc/sudoers.d/timesheet-deploy
visudo -cf /etc/sudoers.d/timesheet-deploy

stap "systemd-service"
install -m 0644 "$MAP/timesheet.service" /etc/systemd/system/timesheet.service
systemctl daemon-reload
systemctl enable timesheet # start pas bij de eerste publicatie

stap "Dagelijkse back-up van de databank (14 dagen)"
install -d -m 0700 -o root -g root /var/backups/timesheet
cat > /etc/cron.daily/timesheet-backup <<'EOF'
#!/bin/sh
set -e
db=/var/lib/timesheet/timesheet.db
[ -f "$db" ] || exit 0
sqlite3 "$db" ".backup '/var/backups/timesheet/timesheet-$(date +%F).db'"
find /var/backups/timesheet -name 'timesheet-*.db' -mtime +14 -delete
EOF
chmod 0755 /etc/cron.daily/timesheet-backup

stap "Firewall"
ufw allow OpenSSH
ufw allow 80/tcp
ufw allow 443/tcp
ufw allow 443/udp
ufw --force enable

stap "Automatische beveiligingsupdates"
echo 'unattended-upgrades unattended-upgrades/enable_auto_updates boolean true' | debconf-set-selections
dpkg-reconfigure -f noninteractive unattended-upgrades

stap "SSH: alleen sleutels"
if [[ -s /root/.ssh/authorized_keys ]] && grep -qE '^(ssh-|ecdsa-)' /root/.ssh/authorized_keys; then
    cat > /etc/ssh/sshd_config.d/10-timesheet.conf <<'EOF'
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin prohibit-password
EOF
    sshd -t
    systemctl reload ssh
    echo "Wachtwoordlogin via SSH staat uit."
else
    echo "LET OP: root heeft geen SSH-sleutel in /root/.ssh/authorized_keys."
    echo "Wachtwoordlogin blijft aan, anders zou je jezelf buitensluiten. Voeg eerst je sleutel toe en draai het script opnieuw."
fi

stap "Klaar. Voor GitHub-secret DEPLOY_KNOWN_HOSTS:"
echo "$(hostname -I | awk '{print $1}') $(cut -d' ' -f1,2 /etc/ssh/ssh_host_ed25519_key.pub)"
echo "(Controleer dat het IP-adres vooraan het publieke adres van de server is.)"
