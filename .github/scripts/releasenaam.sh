#!/usr/bin/env bash
# Naam van de release-map op de server: <jjjjmmdduummss>-v<run-nummer>-<sha 12 tekens>.
# deploy/timesheet-activeer.sh aanvaardt alleen dit formaat (en het oude zonder versie).
set -euo pipefail
echo "$(date -u +%Y%m%d%H%M%S)-v${GITHUB_RUN_NUMBER}-${GITHUB_SHA::12}"
