#!/usr/bin/env bash
# Test de scripts van de workflow Publiceren zonder server of netwerk.
# curl wordt vervangen door een nep-curl die per poging het volgende antwoord
# uit een lijst geeft, in het formaat van /health (zie Toegang/Aanmelding.cs).
# Gebruik: bash tests/publiceren/controleer.sh
set -uo pipefail

map="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$map/../.." && pwd)"
wacht="$root/.github/scripts/wacht-op-versie.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

fouten=0

# Nep-curl: antwoord <n> staat in $NEP/antwoord.<n>; "FOUT" betekent dat curl
# faalt zoals bij een HTTP-fout of een onbereikbare host (exit 22). Na het
# laatste antwoord blijft het laatste gelden. Elke oproep komt in $NEP/oproepen.
mkdir -p "$tmp/bin"
cat > "$tmp/bin/curl" <<'NEP'
#!/usr/bin/env bash
n=$(( $(cat "$NEP/oproepen" 2>/dev/null | wc -l) + 1 ))
printf '%s\n' "$*" >> "$NEP/oproepen"
bestand="$NEP/antwoord.$n"
[[ -f "$bestand" ]] || bestand="$(ls "$NEP"/antwoord.* | sort -t. -k2 -n | tail -n 1)"
if [[ "$(cat "$bestand")" == FOUT ]]; then
  echo "curl: (22) The requested URL returned error: 502" >&2
  exit 22
fi
cat "$bestand"
NEP
chmod +x "$tmp/bin/curl"

# geval <naam> <verwachte exitcode> <verwacht in de uitvoer> <verwachte versie> <antwoord>...
geval() {
  local naam="$1" code="$2" tekst="$3" versie="$4"
  shift 4
  export NEP="$tmp/$naam"
  mkdir -p "$NEP"
  local i=1
  for antwoord in "$@"; do
    printf '%s' "$antwoord" > "$NEP/antwoord.$i"
    i=$((i + 1))
  done
  local uitvoer gevonden
  uitvoer="$(PATH="$tmp/bin:$PATH" WACHTTIJD=0 bash "$wacht" "https://domein.voorbeeld.be/health" "$versie" 2>&1)"
  gevonden=$?
  if [[ "$gevonden" -ne "$code" ]]; then
    echo "FOUT $naam: exitcode $gevonden, verwacht $code"
    printf '     %s\n' "$uitvoer"
    fouten=$((fouten + 1))
  elif [[ "$uitvoer" != *"$tekst"* ]]; then
    echo "FOUT $naam: uitvoer bevat niet: $tekst"
    printf '     %s\n' "$uitvoer"
    fouten=$((fouten + 1))
  else
    echo "ok   $naam"
  fi
}

geval meteen-juist 0 "v42 (a1b2c3d) is live" "v42 (a1b2c3d)" \
  '{"status":"Healthy","versie":"v42 (a1b2c3d)"}'

# Na de herstart draait eerst nog de oude versie, of antwoordt Caddy met 502.
geval eerst-oud-dan-nieuw 0 "v42 (a1b2c3d) is live" "v42 (a1b2c3d)" \
  '{"status":"Healthy","versie":"v41 (0f0f0f0)"}' \
  FOUT \
  '{"status":"Healthy","versie":"v42 (a1b2c3d)"}'

geval blijft-oud 1 "::error::Na 6 pogingen meldt https://domein.voorbeeld.be/health niet de nieuwe versie: verwacht v42 (a1b2c3d), gevonden v41 (0f0f0f0)" "v42 (a1b2c3d)" \
  '{"status":"Healthy","versie":"v41 (0f0f0f0)"}'

geval onbereikbaar 1 "verwacht v42 (a1b2c3d), gevonden geen antwoord (curl: (22) The requested URL returned error: 502)" "v42 (a1b2c3d)" \
  FOUT

# /health van vóór ticket 04 gaf alleen tekst terug, zonder versie.
geval zonder-versie 1 "verwacht v42 (a1b2c3d), gevonden geen versie in het antwoord: Healthy" "v42 (a1b2c3d)" \
  'Healthy'

# De naam van de release-map: timesheet-activeer moet hem aanvaarden. De release
# bestaat hier niet, dus een aanvaarde naam eindigt op "bestaat niet", een
# geweigerde op het gebruik.
activeer="$root/deploy/timesheet-activeer.sh"
releasenaam() {
  local naam="$1" aanvaard="$2" uitvoer verwacht
  uitvoer="$(bash "$activeer" "$naam" 2>&1)"
  if [[ "$aanvaard" == ja ]]; then verwacht="bestaat niet"; else verwacht="Gebruik:"; fi
  if [[ "$uitvoer" == *"$verwacht"* ]]; then
    echo "ok   release $naam ($aanvaard)"
  else
    echo "FOUT release $naam: verwacht \"$verwacht\", kreeg: $uitvoer"
    fouten=$((fouten + 1))
  fi
}

# Zoals de workflow hem maakt: tijd, versie, sha.
nieuw="$(GITHUB_RUN_NUMBER=42 GITHUB_SHA=a1b2c3d4e5f60718293a4b5c6d7e8f9012345678 bash "$root/.github/scripts/releasenaam.sh")"
if [[ "$nieuw" =~ ^[0-9]{14}-v42-a1b2c3d4e5f6$ ]]; then
  echo "ok   releasenaam bevat tijd, versie en sha"
else
  echo "FOUT releasenaam: $nieuw"
  fouten=$((fouten + 1))
fi
releasenaam "$nieuw" ja
# Een v1-release (zonder versie) op de gemigreerde databank toont de gegevens van
# alle gebruikers aan iedereen: terug naar v1 kan alleen met een back-up (deploy/README.md).
releasenaam 20261213120000-a1b2c3d4e5f6 nee
releasenaam 20261213120000-v-a1b2c3d4e5f6 nee
releasenaam "20261213120000-v42-a1b2c3d4e5f6;x" nee
releasenaam ../20261213120000-v42-a1b2c3d4e5f6 nee

if [[ "$fouten" -ne 0 ]]; then
  echo "$fouten geval(len) wijken af."
  exit 1
fi
echo "Alle gevallen kloppen."
