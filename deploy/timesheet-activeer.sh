#!/usr/bin/env bash
# Zet een geüploade release live: /opt/timesheet/current → releases/<release>, herstart, controleert /health.
# Faalt de controle, dan gaat de vorige release terug live. Bewaart de laatste 5 releases.
# Geïnstalleerd als /usr/local/bin/timesheet-activeer (root); de deploy-gebruiker mag alleen dit via sudo uitvoeren.
set -euo pipefail

BASIS=/opt/timesheet
RELEASES="$BASIS/releases"
HEALTH_URL=http://127.0.0.1:5000/health
BEWAREN=5

release="${1:-}"
# <jjjjmmdduummss>-v<run-nummer>-<commit>. Releases van vóór de versie (v1, zonder -v<run-nummer>) weigert het:
# ze kennen geen gebruikers en tonen op de gemigreerde databank alle gegevens aan iedereen.
# Terug naar v1 kan alleen met een back-up van de databank (zie deploy/README.md, "Terugrollen").
if [[ ! "$release" =~ ^[0-9]{14}-v[0-9]+-[0-9a-f]{7,40}$ ]]; then
    echo "Gebruik: timesheet-activeer <jjjjmmdduummss-v<run-nummer>-commit>" >&2
    exit 2
fi
doel="$RELEASES/$release"
if [[ ! -x "$doel/Timesheet.Web" ]]; then
    echo "Release $release bestaat niet of mist Timesheet.Web." >&2
    exit 2
fi

# Na activatie kan de deploy-gebruiker de code niet meer wijzigen.
chown -R root:root "$doel"
chmod -R u+rwX,go+rX,go-w "$doel"

vorige="$(readlink -f "$BASIS/current" 2>/dev/null || true)"

zet_live() {
    ln -sfn "$1" "$BASIS/current.nieuw"
    mv -Tf "$BASIS/current.nieuw" "$BASIS/current"
    systemctl restart timesheet
}

gezond() {
    for _ in $(seq 1 30); do
        if curl -fsS --max-time 2 "$HEALTH_URL" >/dev/null 2>&1; then
            return 0
        fi
        sleep 2
    done
    return 1
}

echo "Release $release activeren…"
zet_live "$doel"
if gezond; then
    echo "Release $release is live en gezond."
else
    echo "Release $release is niet gezond; laatste logregels:" >&2
    journalctl -u timesheet -n 30 --no-pager >&2 || true
    if [[ -n "$vorige" && -d "$vorige" && "$vorige" != "$doel" ]]; then
        echo "Terug naar $(basename "$vorige")…" >&2
        zet_live "$vorige"
        gezond && echo "Vorige release draait opnieuw." >&2
    fi
    exit 1
fi

# Oude releases opruimen (de live release blijft altijd staan).
huidige="$(readlink -f "$BASIS/current")"
ls -1dt "$RELEASES"/*/ 2>/dev/null | tail -n +$((BEWAREN + 1)) | while read -r map; do
    map="${map%/}"
    [[ "$map" == "$huidige" ]] || rm -rf -- "$map"
done
