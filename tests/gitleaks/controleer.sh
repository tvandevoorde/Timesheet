#!/usr/bin/env bash
# Test de eigen regels van .gitleaks.toml op de gevallen in gevallen/ en
# vergelijkt het aantal vondsten per geval met verwacht.txt.
# Elk geval gaat via `gitleaks stdin`: er is dan geen pad, dus de
# padallowlist voor tests/gitleaks/gevallen/ speelt hier niet mee.
# Gebruik: bash tests/gitleaks/controleer.sh [pad-naar-gitleaks]
set -euo pipefail

map="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$map/../.." && pwd)"
gitleaks="${1:-gitleaks}"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

fouten=0
declare -A verwacht=()

while read -r geval regel aantal _; do
  [[ -z "${geval:-}" || "$geval" == \#* ]] && continue
  aantal="${aantal%$'\r'}"
  verwacht["$geval"]=1
  bestand="$map/gevallen/$geval"
  if [[ ! -f "$bestand" ]]; then
    echo "FOUT $geval: bestand ontbreekt"
    fouten=$((fouten + 1))
    continue
  fi

  # --redact en een rapport in een tijdelijke map: geen waarden in de uitvoer.
  "$gitleaks" stdin --config "$root/.gitleaks.toml" --redact --no-banner \
    --log-level error --exit-code 0 --ignore-gitleaks-allow \
    --report-format template --report-template "$map/regels.tmpl" --report-path "$tmp/regels.txt" \
    < "$bestand"

  gevonden="$(grep -c . "$tmp/regels.txt" || true)"
  andere="$(grep -vcx -- "$regel" "$tmp/regels.txt" || true)"
  if [[ "$gevonden" -ne "$aantal" || "$andere" -ne 0 ]]; then
    echo "FOUT $geval: verwacht $aantal x $regel, gevonden $gevonden ($andere van een andere regel)"
    fouten=$((fouten + 1))
  else
    echo "ok   $geval: $gevonden x $regel"
  fi
done < "$map/verwacht.txt"

for bestand in "$map"/gevallen/*; do
  naam="$(basename "$bestand")"
  if [[ -z "${verwacht[$naam]:-}" ]]; then
    echo "FOUT $naam: staat niet in verwacht.txt"
    fouten=$((fouten + 1))
  fi
done

if [[ "$fouten" -ne 0 ]]; then
  echo "$fouten geval(len) wijken af."
  exit 1
fi
echo "Alle gevallen kloppen."
