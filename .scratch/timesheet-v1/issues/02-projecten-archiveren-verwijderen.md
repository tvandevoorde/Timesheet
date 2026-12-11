# 02: Projecten, archiveren en verwijderen

**Status:** ready-for-agent
Closed: 2026-12-11
**Category:** enhancement
**Blocked by:** 01 (Skelet en klanten aanmaken)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** op het detailscherm van een **Klant** beheer ik de lijst **Projecten** van die klant (toevoegen, hernoemen, archiveren, verwijderen).
Klanten en projecten kan ik **archiveren**; gearchiveerde items blijven bestaan maar kunnen later niet meer gekozen worden voor nieuwe **Registraties**.
Verwijderen kan alleen zolang er niets naar verwijst. In de klantenlijst kan ik gearchiveerde klanten tonen of verbergen.

- [x] Migratie voegt projecten toe (hoort bij één klant; naam uniek binnen de klant; gearchiveerd-vlag) en een gearchiveerd-vlag op klanten
- [x] Klantdienst: project toevoegen, hernoemen, archiveren/de-archiveren, verwijderen; klant archiveren/de-archiveren, verwijderen; lijsten met en zonder gearchiveerde items
- [x] Verwijderen van een klant of project wordt geweigerd zolang er verwijzingen zijn (nu: projecten bij een klant; latere tickets breiden dit uit met registraties, weekregelingen en afwezigheden) met een duidelijke melding
- [x] Archiveren verandert niets aan bestaande gegevens
- [x] Klantdetailscherm toont naam, code, kleur, gearchiveerd en de projectenlijst met acties
- [x] Klantenlijst heeft een filter "toon gearchiveerde" (standaard uit)
- [x] Scenariotests: project toevoegen en terugvinden; dubbele projectnaam binnen dezelfde klant geweigerd, bij een andere klant toegestaan; klant met projecten verwijderen geweigerd; klant zonder verwijzingen verwijderen lukt; gearchiveerde klant verdwijnt uit de standaardlijst en verschijnt met filter
- [x] `dotnet build` en `dotnet test` slagen

## Comments

- 2026-12-11: Geïmplementeerd in e3b028d, review-fixes erbovenop. Alle criteria gehaald; 26 diensttests en 8 end-to-end tests groen (E2E 8× herhaald, stabiel).
  - Klant aanpassen gebeurt nu op een klantdetailpagina, niet meer inline in de lijst.
  - De projectenlijst heeft ook een filter "Toon gearchiveerde".
  - Verwijderen vraagt eerst om bevestiging.
  - Projecten zitten in `KlantDienst`, zoals de spec voorschrijft. Een aparte `ProjectDienst` kan later als die dienst te groot wordt.