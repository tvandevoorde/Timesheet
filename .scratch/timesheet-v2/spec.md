# Spec: Timesheet v2 — meerdere gebruikers, versienummer, opkuis van de repository

Status: ready-for-agent
Category: enhancement

Bron: [plan.md](../../plan.md) · Begrippen: [GLOSSARY.md](../../GLOSSARY.md)

> Deze repository is publiek. Schrijf in issues, commits en documentatie nooit het echte server-IP, de loginnaam van de beheerder,
> het productiedomein of een persoonlijk e-mailadres; gebruik placeholders zoals `<server-ip>`, `<beheerder>`, `<domein>`
> en adressen op `@voorbeeld.be`.

## Problem Statement

De app is gebouwd voor één persoon: iedereen die mag aanmelden, ziet en wijzigt dezelfde **Klanten**, **Registraties**,
**Afwezigheden**, **Feestdagen** en instellingen. Ik wil collega's de app laten gebruiken, maar dan zouden hun uren
door de mijne lopen in het jaaroverzicht en zouden ze mijn klanten en feestdagen kunnen aanpassen.

Na een publicatie weet ik ook niet welke versie er eigenlijk draait: de app toont geen versie, en de workflow controleert
alleen dat `/health` antwoordt, niet dat de nieuwe code live staat.

Tot slot is de repository publiek, en de geschiedenis bevat persoonlijke en infrastructuurgegevens: het IP-adres van de server,
de loginnaam van de beheerder, het productiedomein en een persoonlijk e-mailadres als auteur van oudere commits.
Er staan geen echte secrets in, maar niets houdt tegen dat er later wel een binnenglipt.

## Solution

- **Meerdere gebruikers met eigen gegevens.** Elke **Gebruiker** heeft een eigen, volledig gescheiden timesheet: eigen klanten,
  projecten, weekregelingen, registraties, afwezigheden, feestdagen en daghelftgrens. Wie mag aanmelden blijft bepaald door de
  lijst toegelaten e-mailadressen in de configuratie; een gebruiker wordt aangemaakt bij de eerste aanmelding.
  De gegevens die vandaag in productie staan, gaan naar één expliciet ingestelde gebruiker.
- **Versienummer per publicatie.** Elke publicatie krijgt een versie `v<run-nummer> (<korte sha>)`. Die staat onderaan de menubalk
  en in het antwoord van `/health`. De workflow controleert na de publicatie dat de nieuwe versie live staat en zet dan een git-tag `v<run-nummer>`.
- **Opkuis en preventie.** Infrastructuurgegevens verdwijnen uit de bestanden (placeholders en GitHub-variabelen), de geschiedenis wordt
  herschreven zodat ze ook daar weg zijn, en gitleaks blokkeert nieuwe secrets en persoonlijke gegevens, lokaal (pre-commit) en in CI.

## User Stories

### Gebruikers en toegang

1. Als eigenaar wil ik een collega toegang geven door het e-mailadres aan de lijst toegelaten e-mailadressen toe te voegen, zodat ik geen beheerscherm nodig heb.
2. Als nieuwe gebruiker wil ik me met Google aanmelden en meteen een lege timesheet zien, zodat ik zonder hulp kan beginnen.
3. Als nieuwe gebruiker wil ik bij mijn eerste aanmelding automatisch als **Gebruiker** aangemaakt worden, zodat niemand mij vooraf moet aanmaken.
4. Als gebruiker wil ik bij elke volgende aanmelding mijn eigen gegevens terugvinden, zodat mijn werk bewaard blijft tussen sessies.
5. Als gebruiker wil ik dat het e-mailadres zonder onderscheid tussen hoofd- en kleine letters en zonder spaties herkend wordt, zodat `Iemand@Voorbeeld.be` en `iemand@voorbeeld.be` dezelfde gebruiker zijn.
6. Als eigenaar wil ik iemand de toegang ontnemen door het adres uit de lijst te halen, zodat die niet meer kan aanmelden.
7. Als eigenaar wil ik dat de gegevens van een gebruiker zonder toegang bewaard blijven, zodat ze terugkomen als ik het adres opnieuw toelaat.
8. Als gebruiker wil ik in de menubalk zien met welk e-mailadres ik aangemeld ben, zodat ik weet in wiens timesheet ik werk.
9. Als iemand die niet in de lijst staat, wil ik de pagina "geen toegang" zien en niets van de app, zodat gegevens niet uitlekken.

### Scheiding van gegevens

10. Als gebruiker wil ik alleen mijn eigen **Klanten** in de lijst zien, zodat de klanten van collega's mij niet storen.
11. Als gebruiker wil ik een **Klantcode** en klantnaam kunnen kiezen die een collega ook gebruikt, zodat uniciteit alleen binnen mijn eigen klanten geldt.
12. Als gebruiker wil ik alleen mijn eigen **Projecten**, **Weekregelingen** en **Registraties** zien en beheren.
13. Als gebruiker wil ik dat de overlapcontrole van registraties alleen naar mijn eigen registraties kijkt, zodat de uren van een collega mijn invoer niet blokkeren.
14. Als gebruiker wil ik alleen mijn eigen **Afwezigheden** zien, en dat de controles van afwezigheden (bezette dagen, conflicterende registraties) alleen mijn eigen gegevens gebruiken.
15. Als gebruiker wil ik dat een **Opleiding** alleen aan één van mijn eigen klanten gekoppeld kan worden.
16. Als gebruiker wil ik een eigen lijst **Feestdagen**, zodat ik brugdagen en vervangdagen kan toevoegen zonder de te presteren uren van een collega te veranderen.
17. Als gebruiker wil ik dat de Belgische feestdagen van een jaar voor mij aangemaakt worden de eerste keer dat ik dat jaar gebruik, ook als een collega dat jaar al gebruikt heeft.
18. Als gebruiker wil ik dat een feestdag die ik verwijder alleen voor mij verdwijnt, en dat "Belgische feestdagen opnieuw toevoegen" alleen mijn lijst aanvult.
19. Als gebruiker wil ik mijn eigen **Daghelftgrens**, standaard 12:00, zodat mijn instelling die van een collega niet verandert.
20. Als gebruiker wil ik dat het jaaroverzicht en de maandtotalen alleen mijn eigen gegevens tonen.
21. Als gebruiker wil ik dat een adres met het id van iemand anders z'n klant (bv. de detailpagina van een klant) mij niets toont en niets laat wijzigen, zodat ik niet bij andermans gegevens kan door een URL te raden.
22. Als gebruiker wil ik dat aanpassen of verwijderen van een registratie, afwezigheid, feestdag, project of weekregeling met het id van een andere gebruiker geweigerd wordt alsof het niet bestaat.
23. Als gebruiker wil ik dat archiveren en de regels rond verwijderen (niet verwijderen zolang er verwijzingen zijn) ongewijzigd blijven werken binnen mijn eigen gegevens.

### Bestaande gegevens

24. Als eigenaar wil ik dat al mijn bestaande klanten, projecten, weekregelingen, registraties, afwezigheden, feestdagen en instellingen bij de eerste opstart van v2 aan mij toegewezen worden, zodat ik niets kwijt ben.
25. Als eigenaar wil ik zelf instellen aan welk e-mailadres de bestaande gegevens toegewezen worden, zodat het niet afhangt van wie zich toevallig eerst aanmeldt.
26. Als eigenaar wil ik dat de app weigert te starten als er gegevens zonder eigenaar zijn en die instelling ontbreekt, met een duidelijke Nederlandstalige melding, zodat ik het meteen merk in plaats van gegevens te verliezen.
27. Als eigenaar wil ik dat die toewijzing maar één keer gebeurt en daarna niets meer doet, zodat ik de instelling mag laten staan of weghalen.
28. Als eigenaar wil ik dat de toewijzing ook werkt als die gebruiker zich nog nooit aangemeld heeft, zodat ik na de publicatie meteen mijn gegevens zie.
29. Als nieuwe installatie (lege databank) wil ik dat de instelling niet nodig is, zodat een verse start zonder extra configuratie werkt.

### Versienummer

30. Als gebruiker wil ik onderaan de menubalk klein de versie zien, bv. `v42 (a1b2c3d)`, zodat ik weet welke versie draait.
31. Als ontwikkelaar wil ik lokaal `dev` zien als versie, zodat ik een lokale build niet verwar met een publicatie.
32. Als eigenaar wil ik dat het versienummer bij elke publicatie automatisch stijgt, zonder dat ik iets moet aanpassen.
33. Als eigenaar wil ik via de korte sha in de versie meteen de bijhorende commit kunnen terugvinden.
34. Als eigenaar wil ik dat `/health` de versie teruggeeft, zonder aanmelding, zodat een controle van buitenaf kan zien wat er draait.
35. Als eigenaar wil ik dat de publicatieworkflow faalt als `/health` na de activatie niet de nieuwe versie meldt, zodat een mislukte of half uitgerolde publicatie opvalt.
36. Als eigenaar wil ik dat een geslaagde publicatie een git-tag `v<run-nummer>` op de gepubliceerde commit zet, zodat ik in GitHub kan zien welke commit wanneer live ging.
37. Als eigenaar wil ik dat er geen tag gezet wordt als de publicatie of de controle faalt.
38. Als eigenaar wil ik dat de releasemap op de server de versie bevat, zodat ik op de server ook ziet welke release welke versie is.

### Opkuis en preventie

39. Als eigenaar wil ik dat de documentatie en scripts in `deploy/` geen echt IP-adres, geen echte beheerdersnaam en geen productiedomein meer bevatten, maar placeholders.
40. Als eigenaar wil ik dat de Caddy-configuratie het domein uit een variabele haalt die het installatiescript invult, zodat het domein niet in de repo hoeft.
41. Als eigenaar wil ik dat de workflow het domein (environment-url en health-check) uit een GitHub-variabele haalt, net zoals de host en de deploy-gebruiker al doen.
42. Als eigenaar wil ik dat het IP-adres, de beheerdersnaam, het domein en mijn persoonlijke e-mailadres ook uit de volledige git-geschiedenis verdwijnen.
43. Als eigenaar wil ik dat mijn persoonlijke e-mailadres als auteur in oude commits vervangen wordt door mijn GitHub-noreply-adres.
44. Als eigenaar wil ik een uitgeschreven stappenplan om GitHub Support te vragen de gecachte oude commits te verwijderen, zodat ik dat zelf kan indienen.
45. Als ontwikkelaar wil ik dat een commit met een secret, een IPv4-adres (buiten loopback en voorbeeldbereiken) of een e-mailadres buiten de toegestane domeinen lokaal geweigerd wordt door een pre-commit hook.
46. Als eigenaar wil ik dat dezelfde controle in CI draait bij elke push en als eerste stap van de publicatie, zodat een overgeslagen hook niets doorlaat.
47. Als ontwikkelaar wil ik een korte uitleg hoe ik gitleaks en de hook lokaal installeer.
48. Als ontwikkelaar wil ik dat testadressen zoals `@voorbeeld.be` en `@timesheet.test` en het GitHub-noreply-domein toegestaan zijn, zodat de bestaande tests niet als lek gezien worden.

## Implementation Decisions

### Domein en datamodel

- Nieuw begrip **Gebruiker** in `GLOSSARY.md`: de persoon die aanmeldt en een eigen, afgescheiden timesheet heeft; herkend aan het e-mailadres. _Vermijd_: account, eigenaar (behalve voor de beheerder van de installatie), user.
- Nieuwe entiteit `Gebruiker`: `Id`, `Email` (genormaliseerd: getrimd, kleine letters; uniek), `AangemaaktOp`.
- `GebruikerId` (verplicht, verwijzing naar `Gebruiker`) op: `Klant`, `Feestdag`, `FeestdagJaar`, `Instellingen`.
  - `Project`, `Weekregeling` en `Registratie` hangen via de klant aan een gebruiker en krijgen geen eigen kolom.
  - `Afwezigheid` krijgt een eigen `GebruikerId`, omdat de klant optioneel is.
- Uniciteit wordt per gebruiker:
  - `Klant`: `(GebruikerId, Code)` en `(GebruikerId, Naam)`.
  - `Feestdag`: `(GebruikerId, Datum)`.
  - `FeestdagJaar`: sleutel `(GebruikerId, Jaar)`.
  - `Instellingen`: één rij per gebruiker. De vaste `Id = 1` verdwijnt; de rij wordt aangemaakt met standaard 12:00 bij het eerste gebruik.
- Eén EF-migratie voegt de tabel en de kolommen toe. Bestaande rijen hebben na de migratie nog geen eigenaar (de kolom is nullable in de migratie, of een tussenwaarde). De toewijzing bij de opstart (hieronder) maakt ze compleet. Het implementatiedetail (nullable plus een tweede stap, of een andere aanpak die SQLite toelaat) ligt bij de implementer, zolang een databank met v1-gegevens zonder verlies overgaat.

### Huidige gebruiker in de diensten

- Nieuwe, kleine abstractie in Timesheet.Core: de **huidige gebruiker** (bv. een interface die het `GebruikerId` levert). Elke dienst krijgt die mee naast de bestaande `IDbContextFactory` en `TimeProvider`, en filtert en schrijft elke query op dat id. Dit is de enige nieuwe seam.
- Elke dienst behandelt een id van een andere gebruiker als "niet gevonden": dezelfde melding en hetzelfde gedrag als een onbestaand id.
- Validaties die over gegevens heen kijken, gebruiken alleen de gegevens van de huidige gebruiker:
  - overlap van registraties;
  - afwezigheid tegenover registraties;
  - een opleiding met een klant;
  - feestdagen in de berekening;
  - de daghelftgrens.
- De feestdaggeneratie per jaar gebeurt per gebruiker.
- In Timesheet.Web levert een implementatie de huidige gebruiker uit de authenticatiestatus: het e-mailadres uit de claims, opgezocht of aangemaakt als `Gebruiker`. Het aanmaken gebeurt bij de aanmelding (Google en test-login), zodat de diensten altijd een bestaande gebruiker krijgen.

### Toegang

- `Authenticatie:ToegelatenEmails` blijft de enige bron van toegang. Er komt geen beheerscherm en geen rol.
- Bij elke aanmelding wordt de `Gebruiker` met dat genormaliseerde e-mailadres opgezocht of aangemaakt.
- Een adres uit de lijst halen blokkeert de aanmelding. De gebruiker en de gegevens blijven in de databank.
- Bestaande aanmeldcookies van een geweigerd adres hoeven niet actief ongeldig gemaakt te worden. De bestaande controle bij de aanmelding blijft zoals ze is.

### Bestaande gegevens toewijzen

- Nieuwe instelling `Timesheet:EigenaarBestaandeGegevens` (een e-mailadres).
- Bij de opstart, na de migratie: als er rijen zonder `GebruikerId` zijn, worden ze allemaal in één transactie toegewezen aan de gebruiker met dat adres. Bestaat die gebruiker nog niet, dan wordt hij aangemaakt.
- Zijn er rijen zonder eigenaar en ontbreekt de instelling of is ze leeg, dan stopt de opstart met een Nederlandstalige foutmelding, zoals de bestaande ongeldige aanmeldconfiguratie.
- Zonder rijen zonder eigenaar doet de stap niets, en dan is de instelling ook niet nodig.
- Het adres hoeft niet in `ToegelatenEmails` te staan om de toewijzing te laten slagen. Wie wil aanmelden, moet er natuurlijk wel in staan.
- `deploy/timesheet.env.voorbeeld` en `deploy/README.md` krijgen de nieuwe instelling met een voorbeeldadres.

### Versienummer

- Bij `dotnet publish` in de workflow wordt de informational version gezet op `v<GITHUB_RUN_NUMBER> (<sha 7 tekens>)`. Zonder die waarde (lokaal, tests) is de versie `dev`.
- Een kleine voorziening in Timesheet.Web leest de versie één keer uit de assembly.
- Onderaan de menubalk staat de versie klein en grijs, ook als je niet aangemeld bent.
- `/health` blijft publiek en geeft JSON terug met minstens de status en de versie (bv. `{"status":"Healthy","versie":"v42 (a1b2c3d)"}`). De HTTP-statuscode blijft het bestaande gedrag volgen: 200 als gezond.
- De E2E-fixture kan de versie meegeven (via configuratie of een build-eigenschap; de implementer kiest wat het eenvoudigst testbaar is) om de weergave te controleren.

### Workflow Publiceren

- De release-map krijgt de versie in de naam, naast de tijd en de sha. Het precieze formaat kiest de implementer.
- De HTTPS-controle na de activatie vraagt `/health` op `https://<vars.DEPLOY_DOMAIN>/health`. Ze probeert opnieuw tot de JSON de nieuwe versie bevat, en faalt na de bestaande herhaalpogingen.
- De `environment.url` gebruikt `vars.DEPLOY_DOMAIN`.
- Na een geslaagde controle zet een stap een tag `v<GITHUB_RUN_NUMBER>` op de gepubliceerde commit en pusht die. Alleen die job krijgt het recht `contents: write`; de testjob blijft op `read`.
- Eerste stap van de workflow: gitleaks over de repository (zie hieronder).

### Opkuis van de bestanden

- In `deploy/README.md`, `deploy/Caddyfile` en de workflow komen geen echt IP-adres, geen echte beheerdersnaam en geen productiedomein meer voor.
- `deploy/README.md` gebruikt placeholders (`<server-ip>`, `<beheerder>`, `<domein>`). Het legt uit dat het domein als GitHub-variabele `DEPLOY_DOMAIN` ingesteld moet worden.
- De Caddyfile in de repo is een sjabloon met een domein-placeholder. `server-setup.sh` krijgt het domein mee (zoals het de deploy-sleutel al meekrijgt) en schrijft de echte Caddyfile op de server.

### Opkuis van de geschiedenis (ready-for-human)

- Dit deel is onomkeerbaar en vraagt telkens de expliciete toestemming van de eigenaar. Een agent bereidt alles voor (vervangbestand voor `git filter-repo`, mailmap, stappenplan) maar voert de force-push niet zelf uit zonder bevestiging.
- `git filter-repo` met:
  - een mailmap die het persoonlijke auteursadres vervangt door het GitHub-noreply-adres dat al in recente commits staat;
  - een tekstvervanging van het echte IP, de beheerdersnaam en het domein door dezelfde placeholders als in de opgekuiste bestanden.
- Na het herschrijven:
  - gitleaks draait over de volledige nieuwe geschiedenis, met de eigen regels hieronder, en moet leeg zijn;
  - zoeken op de oude waarden levert niets meer op.
- Pas daarna volgt de force-push van alle branches en tags.
- Bestaande tags (als die er dan al zijn) worden mee herschreven.
- De bestanden van `.scratch/` worden ook herschreven. Deze spec bevat de oude waarden bewust niet.
- Stappenplan voor GitHub Support: de aanvraag om gecachte views en pull-request-refs van de oude commits te verwijderen, met de lijst van betrokken oude commit-hashes. Die lijst is vóór het herschrijven te bewaren, en enkel lokaal.
- Lokale klonen en de eigen werkmap worden na de force-push opnieuw gekloond of hard gereset. Het stappenplan beschrijft dat.

### Preventie met gitleaks

- Een gitleaks-configuratie in de root:
  - de standaardregels;
  - een regel voor IPv4-adressen, met uitzondering van `127.0.0.0/8`, `0.0.0.0` en de documentatiebereiken `192.0.2.0/24`, `198.51.100.0/24` en `203.0.113.0/24`;
  - een regel voor e-mailadressen buiten de toegestane domeinen `voorbeeld.be`, `timesheet.test` en `users.noreply.github.com`.
- Vals-positieven die toch voorkomen (bv. versienummers of IP-achtige strings in migraties of lockbestanden) worden met een allowlist in de configuratie opgelost, niet door de regel af te zwakken.
- Een CI-workflow draait gitleaks bij elke push en elke pull request. De workflow Publiceren draait gitleaks als eerste stap.
- Een pre-commit hook draait gitleaks op de gestagede wijzigingen. De hook staat in de repo (een map met hooks, geactiveerd via `core.hooksPath`), en de installatie staat in de README of in een korte ontwikkelaarsnotitie. Er komt geen Husky of Node-afhankelijkheid.
- De gebruikte gitleaks-versie en de GitHub Action worden vóór toevoegen gecontroleerd op echtheid.

### Documentatie

- `plan.md`:
  - "meerdere gebruikers met eigen gegevens" schuift van buiten scope naar de scope;
  - de rij Gebruikers in de technische keuzes en het datamodel (nieuwe entiteit, `GebruikerId`, uniciteit per gebruiker) worden bijgewerkt;
  - het versienummer en gitleaks komen erbij.
- `GLOSSARY.md` krijgt **Gebruiker** en **Versie**: `v<run-nummer> (<korte sha>)` van een publicatie.

## Testing Decisions

- Een goede test controleert extern gedrag via de publieke diensten of via de UI, niet hoe het filteren intern gebeurt (geen tests op een query-filter of op de huidige-gebruiker-implementatie zelf). Dit volgt plan.md §8: één testniveau op de diensten, plus de bestaande E2E-tests.
- **Dienst-tests (Timesheet.Tests)**:
  - Seam: de bestaande diensten met `TestDatabank`, uitgebreid met een vaste huidige gebruiker, naar het voorbeeld van `VasteKlok`.
  - Elke bestaande testklasse krijgt een standaardgebruiker, zodat de bestaande scenario's ongewijzigd blijven werken.
  - Nieuwe scenario's met twee gebruikers A en B, per dienst:
    - Klanten: B ziet de klanten van A niet en mag dezelfde code en naam gebruiken. Aanpassen of archiveren met A's id lukt niet voor B.
    - Projecten en weekregelingen: dezelfde scheiding.
    - Registraties: B's registratie overlapt niet met A's registratie op dezelfde tijd. B kan A's registratie niet aanpassen of verwijderen.
    - Afwezigheden: A's afwezigheid blokkeert B's registratie niet. Een opleiding van B met A's klant wordt geweigerd.
    - Feestdagen: beide krijgen de Belgische feestdagen. Een feestdag die A verwijdert, blijft bij B. Een brugdag van A telt niet in B's te presteren uren.
    - Instellingen: A's daghelftgrens verandert die van B niet.
    - Jaaroverzicht: alleen de eigen gegevens tellen mee.
  - Toewijzing van bestaande gegevens:
    - Een databank met rijen zonder eigenaar plus een ingesteld adres: alles staat daarna bij die gebruiker, en een tweede run verandert niets.
    - Zonder adres: een fout met een duidelijke melding.
    - Een lege databank zonder adres: geen fout.
  - Prior art: `KlantenTests`, `RegistratiesTests`, `FeestdagenTests`, `AfwezighedenTests`, `ToegangTests`.
- **E2E-tests (Timesheet.E2E)**:
  - Seam: de bestaande `AppFixture`, uitgebreid met een tweede toegelaten e-mailadres en een instelbare versie.
  - Scenario's:
    - A maakt een klant aan. B meldt aan in een aparte browsercontext en ziet een lege klantenlijst. Het jaaroverzicht van B is leeg.
    - De menubalk toont de ingestelde versie, en zonder ingestelde versie `dev`.
    - `/health` geeft zonder aanmelding de versie in JSON terug.
  - Prior art: `AanmeldenE2ETests`, `KlantenE2ETests`.
- **Geen geautomatiseerde test** voor:
  - de workflow, die zichzelf controleert via de versie in `/health`;
  - gitleaks, gecontroleerd met een handmatige run op de werkmap en op de geschiedenis;
  - de opkuis van de geschiedenis, gecontroleerd met gitleaks en met zoeken op de oude waarden voor de force-push.

## Out of Scope

- Een beheerscherm voor gebruikers, rollen of rechten.
- Gegevens delen tussen gebruikers (een gedeelde klant, een team-overzicht, een gebruiker die andermans uren bekijkt).
- Gedeelde of centraal beheerde feestdagen.
- Gegevens van een gebruiker verwijderen of exporteren, en de toegang van een actieve sessie onmiddellijk intrekken.
- Andere aanmeldproviders dan Google.
- Semantische versies, changelogs en GitHub Releases. Er komt alleen een tag.
- Het server-IP of de beheerderslogin op de server zelf veranderen. Dat staat wel in de Further Notes als aanbeveling.
- Andere repositories op deze machine.

## Further Notes

- Het server-IP en de beheerdersnaam stonden een tijd publiek. Root-login en wachtwoordlogin via SSH staan uit, dus het risico is klein. Toch is het het overwegen waard om de loginnaam van de beheerder te veranderen.
- Er is geen echt secret gevonden in de geschiedenis. De Google-clientgegevens en de deploy-sleutel staan in de server-env en in GitHub Secrets. Het deploy-secret hoeft dus niet vervangen te worden.
- Volgorde: eerst de opkuis van de bestanden en de gitleaks-preventie. Daarna het herschrijven van de geschiedenis, met de gitleaks-configuratie als controle. Dan pas de functionele wijzigingen (gebruikers, versie), zodat de tags voor de versie op de herschreven geschiedenis komen.
- Vóór de eerste publicatie van v2 moet `Timesheet:EigenaarBestaandeGegevens` in de server-env staan. Anders start de app niet: zo is het bedoeld.
