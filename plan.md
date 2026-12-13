# Plan: Timesheet-applicatie

Tijdsregistratie voor meerdere gebruikers, elk met een eigen timesheet, in .NET 11 (Blazor Web App, Interactive Server) met een SQLite-databank.
Begrippen volgen [GLOSSARY.md](./GLOSSARY.md); gebruik in code, UI en gesprekken dezelfde termen.

## 1. Doel en scope

Elke **Gebruiker** houdt per **Klant** bij hoeveel uren gepresteerd zijn tegenover hoeveel er te presteren waren,
en ziet dat in één jaaroverzicht met per dag en per maand `gepresteerd/te presteren`.

**In scope**

- Jaaroverzicht met 12 maandkolommen, per dag per klant `uu:mm/uu:mm`, afwezigheden en feestdagen, maandtotalen.
- Registratiescherm: uren invoeren per klant, project, start, stop en omschrijving.
- Afwezigheidsscherm: Ziekte, Verlof, Opleiding per hele dag of daghelft, ook als periode.
- Instellingen: klanten (code, kleur, weekregelingen, projecten), feestdagen, algemene instellingen.
- Meerdere gebruikers met eigen gegevens (v2): elke **Gebruiker** heeft een volledig gescheiden timesheet (klanten, projecten,
  weekregelingen, registraties, afwezigheden, feestdagen, daghelftgrens). Wie mag aanmelden, staat in de lijst toegelaten e-mailadressen;
  een gebruiker wordt aangemaakt bij de eerste aanmelding. Een id van iemand anders geeft hetzelfde als een onbestaand id.
- **Versie** per publicatie (v2): `v<run-nummer> (<korte sha>)`, onderaan de menubalk en in `/health`; lokaal `dev`.
- Gitleaks (v2): geen secrets, IP-adressen of persoonlijke e-mailadressen in de publieke repo (pre-commit hook en CI, zie `docs/gitleaks.md`).

**Buiten scope (mogelijke uitbreidingen)**

- Export (Excel/PDF), facturatie, uurtarieven, live timer.
- Een beheerscherm voor gebruikers, rollen of rechten; gegevens delen tussen gebruikers (gedeelde klanten, gedeelde feestdagen, een team-overzicht).

## 2. Technische keuzes

| Onderwerp | Keuze |
|---|---|
| Framework | .NET 11 (SDK 11.0.101 is geïnstalleerd) |
| UI | Blazor Web App, render mode Interactive Server |
| Data | EF Core 11 met `Microsoft.EntityFrameworkCore.Sqlite`, code-first migraties |
| Databankbestand | `Timesheet:DatabankPad`, standaard `%LOCALAPPDATA%\Timesheet\timesheet.db`; map wordt aangemaakt bij opstart |
| Migraties | Automatisch toegepast bij opstart (`Database.Migrate()`) |
| Gebruikers | Meerdere gebruikers, elk met eigen gegevens. Aanmelden met Google; alleen de e-mailadressen in `Authenticatie:ToegelatenEmails` komen binnen (geen beheerscherm, geen rollen). Bij elke aanmelding wordt de **Gebruiker** met het genormaliseerde adres (getrimd, kleine letters) opgezocht of aangemaakt. Een adres uit de lijst halen blokkeert de aanmelding; de gebruiker en zijn gegevens blijven bewaard. De diensten in `Timesheet.Core` krijgen de huidige gebruiker (`IHuidigeGebruiker`) mee en lezen en schrijven alleen diens gegevens. De menubalk toont het aangemelde adres. Login-cookie 30 dagen glijdend; sleutels in `Timesheet:SleutelMap` (standaard `keys` naast de databank). `/health` is publiek. |
| Bestaande gegevens | `Timesheet:EigenaarBestaandeGegevens` (een e-mailadres): bij de opstart, na de migratie, gaan alle rijen zonder eigenaar in één transactie naar die gebruiker (aangemaakt als hij nog niet bestaat). Zijn er zulke rijen en ontbreekt de instelling, dan start de app niet. Zonder rijen zonder eigenaar doet de stap niets en is de instelling niet nodig. |
| Test-login | `Authenticatie:TestLogin` alleen in Development, voor de E2E-tests; in elke andere omgeving start de app niet. |
| Versie | De workflow Publiceren zet de informational version op `v<run-nummer> (<korte sha>)`; zonder die waarde is de versie `dev`. Ze staat klein onderaan de menubalk en in `/health` (`{"status":"Healthy","versie":"…"}`). Na de publicatie controleert de workflow dat `/health` de nieuwe versie meldt en zet dan de tag `v<run-nummer>`. |
| Gitleaks | `.gitleaks.toml` met de standaardregels plus IPv4-adressen en e-mailadressen buiten `voorbeeld.be`, `timesheet.test` en `users.noreply.github.com`. Draait als pre-commit hook (`.githooks`, via `core.hooksPath`), in CI bij elke push en als eerste stap van Publiceren. Zie `docs/gitleaks.md`. |
| Hosting | Self-contained `linux-x64` achter Caddy (HTTPS) op Ubuntu; zie `deploy/README.md`. |
| Taal/cultuur | UI in het Nederlands, cultuur `nl-BE`, datums `dd/MM/yyyy` |
| Tests | xUnit; end-to-end met Playwright (`tests/Timesheet.E2E`) |
| Tijdrekening | Intern alles in **hele minuten** (`int`); tonen als `uu:mm` (uren mogen > 24, bv. `152:30`) |

### Oplossingsstructuur

```
Timesheet/
├── GLOSSARY.md
├── plan.md
├── Timesheet.slnx
├── src/
│   ├── Timesheet.Core/          # domein, rekenregels, validatie, EF Core DbContext
│   │   ├── Domein/              # entiteiten en enums
│   │   ├── Berekening/          # TePresterenBerekening, DagOverzicht, MaandTotaal
│   │   ├── Feestdagen/          # BelgischeFeestdagen (generator)
│   │   ├── Diensten/            # KlantDienst, RegistratieDienst, AfwezigheidDienst, ...
│   │   ├── Gebruikers/          # IHuidigeGebruiker, GebruikerDienst, toewijzing van bestaande gegevens
│   │   └── Data/                # TimesheetDbContext, configuraties, Migrations/
│   └── Timesheet.Web/           # Blazor-app: pagina's, componenten, CSS, aanmelding, versie
└── tests/
    ├── Timesheet.Tests/         # xUnit, op de diensten
    └── Timesheet.E2E/           # xUnit + Playwright, op de echte app
```

Aanmaken:

```powershell
dotnet new sln -n Timesheet
dotnet new classlib -n Timesheet.Core -o src/Timesheet.Core
dotnet new blazor -n Timesheet.Web -o src/Timesheet.Web --interactivity Server --empty
dotnet new xunit -n Timesheet.Tests -o tests/Timesheet.Tests
dotnet sln add src/Timesheet.Core src/Timesheet.Web tests/Timesheet.Tests
dotnet add src/Timesheet.Web reference src/Timesheet.Core
dotnet add tests/Timesheet.Tests reference src/Timesheet.Core
dotnet add src/Timesheet.Core package Microsoft.EntityFrameworkCore.Sqlite
dotnet add src/Timesheet.Web package Microsoft.EntityFrameworkCore.Design
dotnet tool install --global dotnet-ef
```

Alle domeinlogica (berekeningen, validatie) zit in `Timesheet.Core` zodat ze zonder UI testbaar is.
De Blazor-pagina's roepen enkel diensten aan en bevatten geen rekenregels.

## 3. Datamodel

| Entiteit | Velden | Regels |
|---|---|---|
| **Gebruiker** | `Id`, `Email` (genormaliseerd: getrimd, kleine letters), `AangemaaktOp` | `Email` uniek |
| **Klant** | `Id`, `GebruikerId`, `Naam`, `Code` (max. 4 tekens), `Kleur` (hex, bv. `#1f77b4`), `Gearchiveerd` (bool) | `(GebruikerId, Code)` en `(GebruikerId, Naam)` uniek |
| **Project** | `Id`, `KlantId`, `Naam`, `Gearchiveerd` | `(KlantId, Naam)` uniek; gebruiker volgt uit de klant |
| **Weekregeling** | `Id`, `KlantId`, `GeldigVanaf` (`DateOnly`), `WeekMinuten` (int), `Werkdagen` (vlaggen ma–zo, standaard ma–vr) | `(KlantId, GeldigVanaf)` uniek; elke dag toegestaan; gebruiker volgt uit de klant |
| **Registratie** | `Id`, `ProjectId`, `Datum` (`DateOnly`), `Start`, `Stop` (`TimeOnly`), `Omschrijving` | Klant en gebruiker volgen uit het project |
| **Afwezigheid** | `Id`, `GebruikerId`, `Datum`, `Soort` (`Ziekte`/`Verlof`/`Opleiding`), `Deel` (`HeleDag`/`Voormiddag`/`Namiddag`), `KlantId?` | `KlantId` enkel bij `Opleiding`, en dan een klant van dezelfde gebruiker; `(GebruikerId, Datum, Deel)` uniek. Eigen `GebruikerId` omdat de klant optioneel is |
| **Feestdag** | `Id`, `GebruikerId`, `Datum`, `Naam` | `(GebruikerId, Datum)` uniek |
| **FeestdagJaar** | `Id`, `GebruikerId`, `Jaar` | `(GebruikerId, Jaar)` uniek; onthoudt per gebruiker voor welke jaren de Belgische feestdagen al gegenereerd zijn |
| **Instellingen** | `Id`, `GebruikerId`, `DaghelftGrens` (`TimeOnly`, standaard 12:00) | Eén rij per gebruiker (`GebruikerId` uniek), aangemaakt met 12:00 bij het eerste gebruik |

- `GebruikerId` verwijst naar **Gebruiker** en is in de praktijk altijd ingevuld: nieuwe rijen krijgen de huidige gebruiker, en v1-rijen
  krijgen bij de opstart een eigenaar via `Timesheet:EigenaarBestaandeGegevens` (zie sectie 2). In de databank is de kolom nullable,
  zodat een v1-databank zonder verlies kan migreren.
- Uniciteit geldt per gebruiker: twee gebruikers mogen dezelfde klantcode, klantnaam of feestdagdatum hebben.

- Klanten en projecten worden nooit verwijderd zodra er registraties (of weekregelingen/afwezigheden) aan hangen; ze worden **gearchiveerd**.
  Een klant zonder enige verwijzing mag wel verwijderd worden.
- Archiveren verandert niets aan het verleden of aan de weekregelingen. Stoppen bij een klant = een weekregeling van 0 u toevoegen vanaf de einddatum.
- Weekuren worden ingevoerd als decimaal getal (`38`, `37,5`) en opgeslagen als minuten (`38 × 60 = 2280`).
- Een afwezigheid ingevoerd als periode wordt opgeslagen als één rij per werkdag, zodat elke dag apart aangepast of verwijderd kan worden.

## 4. Rekenregels

Alle regels in één klasse `TePresterenBerekening` (pure functies, geen databanktoegang; krijgt de nodige gegevens mee).

### 4.1 Basisdagwaarde

Voor klant *K* op datum *D*:

1. Zoek de **Weekregeling** van *K* met de grootste `GeldigVanaf ≤ D`. Geen regeling → 0.
2. Is *D* een **Feestdag**, of geen van de **Werkdagen** van die regeling → basis = 0.
3. Anders: `basis = round(WeekMinuten / aantal werkdagen)` (afgerond op de minuut, `MidpointRounding.AwayFromZero`).
   Voorbeelden: 38 u op ma–vr → 2280 / 5 = 456 min = `7:36`; 24 u op ma, wo, za → 1440 / 3 = `8:00`.

Werkdagen zijn per weekregeling te kiezen uit de zeven weekdagen (minstens één); standaard maandag tot vrijdag.

### 4.2 Daghelften

- `voormiddagDeel = round(basis / 2)`, `namiddagDeel = basis − voormiddagDeel`
  (zo is VM + NM altijd exact gelijk aan de basis).
- Hele dag = `basis`.

### 4.3 Effect van afwezigheden

Voor elke afwezigheid op *D* met deel *d* (hele dag, VM of NM) en de bijhorende minuten *m* volgens 4.2:

| Situatie | Te presteren van *K* | Gepresteerd van *K* |
|---|---|---|
| Ziekte, Verlof, Opleiding zonder klant | − *m* | — |
| Opleiding met klant *K* | ongewijzigd | + *m* |
| Opleiding met een andere klant dan *K* | − *m* | — |

Voorbeeld: opleiding hele dag op dinsdag met klant A; A heeft 40 u, B heeft 16 u →
A: `8:00/8:00 Opl.`, B: `Opl.` (te presteren 0).

### 4.4 Gepresteerde uren

`gepresteerd(K, D) = Σ (Stop − Start)` van alle registraties op projecten van *K* op *D*
\+ de opleidingsminuten uit 4.3.

### 4.5 Maandtotaal

Per klant: som van `gepresteerd` en som van `te presteren` over alle dagen van de maand.
Een klant verschijnt in het maandtotaal als één van beide sommen > 0.

In een dagcel van het jaaroverzicht verschijnt een klant alleen als er die dag iets voor geboekt is (gepresteerd > 0:
registraties of een opleiding met die klant). De te presteren uren van dagen zonder boeking tellen wel mee in het maandtotaal.
Het dagtotaal op het registratiescherm toont alle klanten met iets te presteren of gepresteerd.

## 5. Validatieregels

Validatie zit in de diensten in `Timesheet.Core` en geeft een lijst van Nederlandstalige foutmeldingen terug; de UI toont die bij het formulier.
Elke controle kijkt alleen naar de gegevens van de huidige gebruiker: de registraties, afwezigheden, klanten, feestdagen en daghelftgrens
van een collega spelen nooit mee.

### 5.1 Registratie

- Klant, project, start, stop en omschrijving zijn verplicht; omschrijving mag niet leeg of alleen spaties zijn.
- Het project hoort bij de gekozen klant.
- Bij een **nieuwe** registratie zijn klant en project niet gearchiveerd (een bestaande registratie op een gearchiveerd project blijft aanpasbaar).
- Start en stop zijn veelvouden van 5 minuten (tijdkiezer met `step="300"`, plus validatie server-side; er wordt nooit stil afgerond).
- `Start < Stop` op dezelfde dag (niet over middernacht).
- Geen overlap met een andere eigen registratie op dezelfde dag, **ongeacht de klant**:
  overlap als `nieuw.Start < ander.Stop && ander.Start < nieuw.Stop` (aansluitend 10:00–12:00 en 12:00–13:00 mag).
- Afwezigheden op die dag (grens = `Instellingen.DaghelftGrens`, standaard 12:00):
  - hele dag, of VM én NM → registratie geweigerd;
  - afwezig in de **voormiddag** → `Start ≥ grens`;
  - afwezig in de **namiddag** → `Stop ≤ grens`.
- Registreren op weekend of feestdag mag (die uren zijn zichtbaar in de dagcel en tellen mee in het maandtotaal).

### 5.2 Afwezigheid

- Soort en deel zijn verplicht; `KlantId` alleen toegestaan bij `Opleiding` en dan een niet-gearchiveerde klant.
- **Periode** (van–tot): VM/NM kan alleen als van = tot. Weekends en feestdagen worden overgeslagen;
  het resultaat toont hoeveel dagen aangemaakt zijn en welke overgeslagen.
- **Losse dag** op een weekend of feestdag → geweigerd met melding.
- Per dag: een hele dag sluit elke andere afwezigheid uit; per daghelft hoogstens één afwezigheid.
  Bij een periode waarin een dag al bezet is → de hele invoer wordt geweigerd met de lijst van conflicterende dagen (niets half opslaan).
- Een afwezigheid toevoegen op een dag met registraties die volgens 5.1 dan niet meer zouden mogen,
  wordt geweigerd met de lijst van die registraties. Zo blijft de regel "geen uren op een afwezigheid" altijd waar.

### 5.3 Feestdag

- Een feestdag toevoegen op een dag met bestaande registraties of afwezigheden mag; die blijven bestaan.
  Bij het opslaan toont het scherm een waarschuwing met wat er die dag al staat.
  Op die dag zijn de te presteren uren 0; gepresteerde uren blijven zichtbaar en tellen mee.

### 5.4 Instellingen

- De daghelftgrens aanpassen valideert bestaande registraties niet opnieuw (geldt enkel voor nieuwe/aangepaste invoer).

## 6. Belgische feestdagen

Klasse `BelgischeFeestdagen.VoorJaar(int jaar)` geeft de 10 wettelijke feestdagen:

| Feestdag | Datum |
|---|---|
| Nieuwjaar | 1 januari |
| Paasmaandag | Pasen + 1 |
| Dag van de Arbeid | 1 mei |
| O.L.H. Hemelvaart | Pasen + 39 |
| Pinkstermaandag | Pasen + 50 |
| Nationale feestdag | 21 juli |
| O.L.V. Hemelvaart | 15 augustus |
| Allerheiligen | 1 november |
| Wapenstilstand | 11 november |
| Kerstmis | 25 december |

Paaszondag via het Meeus/Jones/Butcher-algoritme (gregoriaanse kalender).

**Generatie:** de eerste keer dat een gebruiker een jaar gebruikt (jaaroverzicht, afwezigheden, registratie of feestdagenscherm),
en dat jaar staat voor die gebruiker nog niet in `FeestdagJaar`, worden zijn feestdagen aangemaakt en het jaar opgeslagen,
ook als een collega dat jaar al gebruikt heeft.
Daarna beheert de gebruiker ze zelf: aanpassen, verwijderen, toevoegen (vervangdagen, brugdagen), alleen in zijn eigen lijst.
Een verwijderde feestdag komt dus niet terug. Het feestdagenscherm heeft ook een knop
"Belgische feestdagen opnieuw toevoegen" die ontbrekende wettelijke feestdagen van dat jaar in de eigen lijst terugzet.

## 7. Schermen

Navigatie: een vaste menubalk met **Jaaroverzicht**, **Registraties**, **Afwezigheden**, **Instellingen** (Klanten, Feestdagen, Algemeen),
het e-mailadres van de aangemelde gebruiker met **Afmelden**, en onderaan klein de **Versie** (ook als je niet aangemeld bent).
Elk scherm toont alleen de gegevens van de aangemelde gebruiker; een adres met het id van iemand anders z'n klant toont "Klant niet gevonden".

### 7.1 Jaaroverzicht — `/` en `/jaar/{jaar}`

- `/` opent het huidige jaar.
- Bovenaan: `◀ 2025` · **2026** · `2027 ▶`.
- Daaronder een CSS-grid met 12 kolommen (januari → december, links → rechts); horizontaal scrollen op smalle schermen.
- Elke kolom: maandnaam, dan per dag een cel met dagnummer + weekdagletter, en daarnaast de inhoud:
  - per klant één regel `CODE gepresteerd/te presteren`, bv. `AC 6:30/8:00`, de code in de kleur van de klant;
  - een klant staat er als die dag **te presteren > 0 of gepresteerd > 0**;
  - afwezigheden als gekleurd label: `Ziek` (rood), `Verlof` (groen), `Opl.` (blauw); halve dag met suffix `½V` / `½N`;
    bij een hele dag vervangt het label de klantregels (behalve een klant met gepresteerde uren, bv. de opleidingsklant);
  - feestdag: grijs label `Feestdag` (tooltip: naam);
  - weekends grijze achtergrond; vandaag gemarkeerd.
- Onderaan elke maandkolom: per klant `CODE gepresteerd/te presteren` voor die maand, bv. `AC 152:00/160:00`.
- Klik op een dag → `/registraties/{yyyy-MM-dd}`.
- Data: één dienstaanroep `JaaroverzichtDienst.Bereken(jaar)` die alle registraties, afwezigheden, feestdagen en weekregelingen van het jaar
  van de huidige gebruiker in een paar queries laadt en in het geheugen het `DagOverzicht` per dag en het `MaandTotaal` per maand berekent.

### 7.2 Registraties — `/registraties/{datum?}`

- Bovenaan: datumkiezer, knoppen `◀ vorige dag` / `volgende dag ▶`, en melding van afwezigheid of feestdag op die dag.
- Formulier: **Klant** (niet-gearchiveerd) → **Project** (gefilterd op klant, niet-gearchiveerd) → **Start** → **Stop** (stappen van 5 min) → **Omschrijving**.
  Duur wordt live getoond. Fouten uit 5.1 bij het formulier.
- Lijst van registraties van die dag, gesorteerd op start: tijd, klantcode, project, omschrijving, duur; aanpassen en verwijderen (met bevestiging).
- Onder de lijst: per klant het dagtotaal `gepresteerd/te presteren`.

### 7.3 Afwezigheden — `/afwezigheden/{jaar?}`

- Jaarnavigatie zoals het jaaroverzicht.
- Formulier: **Soort**, **Van**, **Tot**, **Deel** (hele dag / voormiddag / namiddag; VM/NM alleen als van = tot), **Klant** (optioneel, alleen bij Opleiding).
- Lijst van afwezigheden in dat jaar (datum, weekdag, soort, deel, klant), aanpassen en verwijderen.
- Totaal per soort in dagen (halve dag = 0,5), bv. `Verlof 12,5 dagen`.

### 7.4 Instellingen

- **Klanten** — `/instellingen/klanten` en `/instellingen/klanten/{id}`
  - Lijst met naam, code, kleur, huidige weekuren, gearchiveerd; filter "toon gearchiveerde".
  - Detail: naam, code (max. 4), kleur (kleurkiezer), gearchiveerd.
  - Weekregelingen: lijst `geldig vanaf – weekuren – werkdagen` (toon ook het afgeleide dagwaarde, bv. `38 u → 7:36/dag`), toevoegen/aanpassen/verwijderen; werkdagen kies je met een vinkje per weekdag.
  - Projecten: naam, gearchiveerd; toevoegen/hernoemen/archiveren (verwijderen alleen zonder registraties).
- **Feestdagen** — `/instellingen/feestdagen/{jaar?}`: jaarnavigatie, lijst datum + naam, toevoegen/aanpassen/verwijderen,
  knop "Belgische feestdagen opnieuw toevoegen", waarschuwing uit 5.3.
- **Algemeen** — `/instellingen/algemeen`: daghelftgrens (standaard 12:00, stappen van 5 min) en uitleg over de notatie: datum- en tijdkiezers zijn native browservelden en volgen de browsertaal (Nederlands (België) geeft dd/mm/jjjj en 24 uur); weekuren worden als tekst ingevoerd met een komma (een punt geldt ook als decimaalteken).

## 8. Tests (`Timesheet.Tests`)

Eén testniveau: de publieke diensten van `Timesheet.Core`, tegen een echte SQLite in-memory databank (`Data Source=:memory:`).
Er zijn geen aparte unit tests op interne klassen; `TePresterenBerekening` en `BelgischeFeestdagen` worden via de diensten meegetest
(bv. via het jaaroverzicht of de lijst van feestdagen). Elke testklasse heeft een vaste huidige gebruiker (`VasteGebruiker`, naar het voorbeeld van `VasteKlok`).
Daarnaast doorlopen de E2E-tests (`tests/Timesheet.E2E`, Playwright) de belangrijkste schermen in de echte app.
De gevallen hieronder zijn scenario's op dat niveau.

- **BelgischeFeestdagen**: Pasen voor bekende jaren (2024: 31/3, 2025: 20/4, 2026: 5/4, 2027: 28/3); alle 10 feestdagen voor 2026.
- **TePresterenBerekening**
  - 40 u → 8:00 op ma–vr, 0 op za/zo en feestdagen; 38 u → 7:36; 37,75 u → afronding op de minuut.
  - Weekregeling wisselt midden in een week; geen regeling vóór de eerste `GeldigVanaf`.
  - Halve dag: VM + NM = basis bij oneven minuten (bv. basis 457 → 229 + 228).
  - Ziekte/Verlof hele dag → 0 voor alle klanten; VM + NM → 0.
  - Opleiding met klant A: A behoudt te presteren en krijgt evenveel gepresteerd; B → 0. Idem voor halve dag.
  - Maandtotaal telt uren op weekend/feestdag mee.
- **Registratievalidatie**: overlap (ook tussen klanten), aansluitende blokken toegestaan, over middernacht, niet-veelvoud van 5,
  lege omschrijving, gearchiveerd project, hele dag afwezig, VM-afwezigheid met start vóór de grens, NM-afwezigheid met stop na de grens, blok over de grens.
- **Afwezigheidsvalidatie**: periode slaat weekend/feestdag over, losse dag op weekend geweigerd, hele dag + halve dag conflict,
  twee keer VM geweigerd, VM + NM toegestaan, klant bij Ziekte geweigerd, conflict met bestaande registraties.
- **Persistentie**: unieke codes/namen en archiveren (geen nieuwe registratie op gearchiveerd project, verwijderen geweigerd bij verwijzingen).
- **Gebruikers** (twee gebruikers A en B): B ziet en wijzigt niets van A (een id van A geeft dezelfde fout als een onbestaand id),
  mag dezelfde klantcode en -naam gebruiken, wordt niet geblokkeerd door A's registraties of afwezigheden, en A's brugdag of daghelftgrens
  verandert niets voor B; het jaaroverzicht van B bevat niets van A. Toewijzing van bestaande gegevens bij de opstart.
  In de E2E-tests melden A en B aan in aparte browsersessies: B ziet een lege klantenlijst, een leeg jaaroverzicht en niets op de detail-URL van A's klant.

## 9. Uitvoeringsstappen

1. **Skelet** — oplossing en projecten aanmaken (sectie 2), `nl-BE`-cultuur instellen, menubalk en lege pagina's.
2. **Datamodel** — entiteiten, `TimesheetDbContext`, configuraties (unieke indexen, `DateOnly`/`TimeOnly`), eerste migratie `Initieel`, automatisch migreren bij opstart, seed `Instellingen` (12:00).
3. **Rekenregels** — `TePresterenBerekening`, `BelgischeFeestdagen` en tijdformattering `uu:mm`, met de tests uit sectie 8.
4. **Instellingen** — klanten, weekregelingen, projecten, algemeen.
5. **Feestdagen** — generatie per jaar + `FeestdagJaar` + scherm.
6. **Afwezigheden** — dienst met validatie (5.2) + scherm.
7. **Registraties** — dienst met validatie (5.1) + scherm.
8. **Jaaroverzicht** — `JaaroverzichtDienst`, grid-layout, cellen, maandtotalen, navigatie naar registraties.
9. **Afwerking** — kleuren per soort, vandaag-markering, lege toestanden ("nog geen klanten — maak er een aan"), manuele test van een volledig jaar.

Elke stap eindigt met `dotnet build` en `dotnet test` groen.

## 10. Open punten

Geen.
