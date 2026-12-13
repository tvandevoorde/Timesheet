#!/usr/bin/env bash
# Vraagt /health op tot de JSON de verwachte versie meldt; faalt anders met de
# verwachte en de laatst gevonden versie.
# Gebruik: wacht-op-versie.sh <health-url> <verwachte versie>
# POGINGEN (standaard 6) en WACHTTIJD in seconden (standaard 3) zijn instelbaar.
# Getest door tests/publiceren/controleer.sh.
set -uo pipefail

url="$1"
verwacht="$2"
pogingen="${POGINGEN:-6}"
wachttijd="${WACHTTIJD:-3}"
gevonden="geen antwoord"

for poging in $(seq 1 "$pogingen"); do
  if antwoord="$(curl -fsS --max-time 10 "$url" 2>&1)"; then
    # De versie bevat geen aanhalingstekens of escapes (v<run> (<sha>)), dus sed volstaat.
    versie="$(printf '%s' "$antwoord" | sed -n 's/.*"versie"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p')"
    if [[ "$versie" == "$verwacht" ]]; then
      echo "Versie $verwacht is live."
      exit 0
    fi
    if [[ -n "$versie" ]]; then
      gevonden="$versie"
    else
      gevonden="geen versie in het antwoord: $(printf '%s' "$antwoord" | head -c 200)"
    fi
  else
    gevonden="geen antwoord ($(printf '%s' "$antwoord" | tail -n 1))"
  fi
  echo "Poging $poging/$pogingen: verwacht $verwacht, gevonden $gevonden"
  [[ "$poging" -lt "$pogingen" ]] && sleep "$wachttijd"
done

echo "::error::Na $pogingen pogingen meldt $url niet de nieuwe versie: verwacht $verwacht, gevonden $gevonden"
exit 1
