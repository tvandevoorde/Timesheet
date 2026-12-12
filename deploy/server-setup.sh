#!/usr/bin/env bash
# Eenmalige (en herhaalbare) inrichting van de Ubuntu-server voor Timesheet. Uitvoeren met sudo, vanuit de map deploy:
#   sudo DEPLOY_SLEUTEL='ssh-ed25519 AAAA… github-deploy' bash server-setup.sh
# (DEPLOY_SLEUTEL na sudo: sudo geeft omgevingsvariabelen van ervoor niet door.)
# Zie deploy/README.md voor de volledige stappen.
set -euo pipefail

MAP="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEPLOY_SLEUTEL="${DEPLOY_SLEUTEL:-}"

if [[ $EUID -ne 0 ]]; then
    echo "Voer dit script uit met sudo: sudo DEPLOY_SLEUTEL='…' bash server-setup.sh" >&2
    exit 1
fi
if [[ ! "$DEPLOY_SLEUTEL" =~ ^ssh-(ed25519|rsa)\  ]]; then
    echo "Geef de publieke deploy-sleutel mee: sudo DEPLOY_SLEUTEL='ssh-ed25519 AAAA…' bash server-setup.sh" >&2
    exit 1
fi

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
install -m 0644 "$MAP/Caddyfile" /etc/caddy/Caddyfile
caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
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
# De beheerder is wie het script startte: via sudo (bv. <beheerder>) of rechtstreeks als root.
beheerder="${SUDO_USER:-root}"
beheerder_home="$(getent passwd "$beheerder" | cut -d: -f6)"
sleutels="$beheerder_home/.ssh/authorized_keys"
if [[ -s "$sleutels" ]] && grep -qE '^(ssh-|ecdsa-|sk-)' "$sleutels"; then
    if [[ "$beheerder" == root ]]; then root_login=prohibit-password; else root_login=no; fi
    cat > /etc/ssh/sshd_config.d/10-timesheet.conf <<EOF
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin $root_login
EOF
    sshd -t
    systemctl reload ssh
    echo "Wachtwoordlogin via SSH staat uit; $beheerder meldt aan met zijn SSH-sleutel (PermitRootLogin $root_login)."
else
    echo "LET OP: $beheerder heeft geen SSH-sleutel in $sleutels."
    echo "Wachtwoordlogin blijft aan, anders zou je jezelf buitensluiten."
    echo "Zet eerst je sleutel op de server (ssh-copy-id of authorized_keys) en draai het script opnieuw."
fi

stap "Klaar. Voor GitHub-secret DEPLOY_KNOWN_HOSTS:"
echo "$(hostname -I | awk '{print $1}') $(cut -d' ' -f1,2 /etc/ssh/ssh_host_ed25519_key.pub)"
echo "(Controleer dat het IP-adres vooraan het publieke adres van de server is.)"
