# Toegelaten e-mailadressen voor auteur en committer van een commit.
# Gebruikt door de pre-commit hook en door de workflow Gitleaks (source dit bestand).
# De domeinen zijn dezelfde als in de regel e-mailadres van .gitleaks.toml;
# noreply@github.com is de committer van commits die GitHub zelf maakt
# (bv. een merge via de website).

email_toegelaten() {
  local adres="${1,,}"
  [[ "$adres" =~ ^[^@[:space:]]+@(voorbeeld\.be|timesheet\.test|users\.noreply\.github\.com)$ ]] ||
    [[ "$adres" == "noreply@github.com" ]]
}
