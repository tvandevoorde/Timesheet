# Plan: Timesheet-applicatie

Persoonlijke tijdsregistratie in .NET 11 (Blazor Web App, Interactive Server) met een SQLite-databank.
Begrippen volgen [GLOSSARY.md](./GLOSSARY.md); gebruik in code, UI en gesprekken dezelfde termen.

## 1. Doel en scope

Eén gebruiker houdt per **Klant** bij hoeveel uren gepresteerd zijn tegenover hoeveel er te presteren waren,
en ziet dat in één jaaroverzicht met per dag en per maand `gepresteerd/te presteren`.

**In scope (v1)**

- Jaaroverzicht met 12 maandkolommen, per dag per klant `uu:mm/uu:mm`, afwezigheden en feestdagen, maandtotalen.
- Registratiescherm: uren invoeren per klant, project, start, stop en omschrijving.
- Afwezigheidsscherm: Ziekte, Verlof, Opleiding per hele dag of daghelft, ook als periode.
- Instellingen: klanten (code, kleur, weekregelingen, projecten), feestdagen, algemene instellingen.

**Buiten scope (mogelijke uitbreidingen)**

- Export (Excel/PDF), facturatie, uurtarieven, live timer, meerdere gebruikers met eigen gegevens.

## 2. Technische keuzes

| Onderwerp | Keuze |
|---|---|
| Framework | .NET 11 (SDK 11.0.101 is geïnstalleerd) |
| UI | Blazor Web App, render mode Interactive Server |
| Data | EF Core 11 met `Microsoft.EntityFrameworkCore.Sqlite`, code-first migraties |
| Databankbestand | `Timesheet:DatabankPad`, standaard `%LOCALAPPDATA%\Timesheet\timesheet.db`; map wordt aangemaakt bij opstart |
| Migraties | Automatisch toegepast bij opstart (`Database.Migrate()`) |
| Gebruikers | Eén eigenaar, gedeelde gegevens. Aanmelden met Google; alleen de e-mailadressen in `Authenticatie:ToegelatenEmails` komen binnen. Login-cookie 30 dagen glijdend; sleutels in `Timesheet:SleutelMap` (standaard `keys` naast de databank). `/health` is publiek. |
| Test-login | `Authenticatie:TestLogin` alleen in Development, voor de E2E-tests; in elke andere omgeving start de app niet. |
| Hosting | Self-contained `linux-x64` achter Caddy (HTTPS) op Ubuntu; zie `deploy/README.md`. |
| Taal/cultuur | UI in het Nederlands, cultuur `nl-BE`, datums `dd/MM/yyyy` |
| Tests | xUnit |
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
│   │   └── Data/                # TimesheetDbContext, configuraties, Migrations/
│   └── Timesheet.Web/           # Blazor-app: pagina's, componenten, CSS
└── tests/
    └── Timesheet.Tests/         # xUnit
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
| **Klant** | `Id`, `Naam`, `Code` (max. 4 tekens), `Kleur` (hex, bv. `#1f77b4`), `Gearchiveerd` (bool) | `Code` en `Naam` uniek |
| **Project** | `Id`, `KlantId`, `Naam`, `Gearchiveerd` | `(KlantId, Naam)` uniek |
| **Weekregeling** | `Id`, `KlantId`, `GeldigVanaf` (`DateOnly`), `WeekMinuten` (int), `Werkdagen` (vlaggen ma–zo, standaard ma–vr) | `(KlantId, GeldigVanaf)` uniek; elke dag toegestaan |
| **Registratie** | `Id`, `ProjectId`, `Datum` (`DateOnly`), `Start`, `Stop` (`TimeOnly`), `Omschrijving` | Klant volgt uit het project |
| **Afwezigheid** | `Id`, `Datum`, `Soort` (`Ziekte`/`Verlof`/`Opleiding`), `Deel` (`HeleDag`/`Voormiddag`/`Namiddag`), `KlantId?` | `KlantId` enkel bij `Opleiding`; één rij per dag |
| **Feestdag** | `Id`, `Datum` (uniek), `Naam` | |
| **FeestdagJaar** | `Jaar` (PK) | Onthoudt voor welke jaren de Belgische feestdagen al gegenereerd zijn |
| **Instellingen** | `Id` (altijd 1), `DaghelftGrens` (`TimeOnly`, standaard 12:00) | Eén rij |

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

### 5.1 Registratie

- Klant, project, start, stop en omschrijving zijn verplicht; omschrijving mag niet leeg of alleen spaties zijn.
- Het project hoort bij de gekozen klant.
- Bij een **nieuwe** registratie zijn klant en project niet gearchiveerd (een bestaande registratie op een gearchiveerd project blijft aanpasbaar).
- Start en stop zijn veelvouden van 5 minuten (tijdkiezer met `step="300"`, plus validatie server-side; er wordt nooit stil afgerond).
- `Start < Stop` op dezelfde dag (niet over middernacht).
- Geen overlap met een andere registratie op dezelfde dag, **ongeacht de klant**:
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

**Generatie:** de eerste keer dat een jaar gebruikt wordt (jaaroverzicht, afwezigheden, registratie of feestdagenscherm),
en het jaar staat nog niet in `FeestdagJaar`, worden de feestdagen aangemaakt en het jaar opgeslagen.
Daarna beheert de gebruiker ze zelf: aanpassen, verwijderen, toevoegen (vervangdagen, brugdagen).
Een verwijderde feestdag komt dus niet terug. Het feestdagenscherm heeft ook een knop
"Belgische feestdagen opnieuw toevoegen" die ontbrekende wettelijke feestdagen van dat jaar terugzet.

## 7. Schermen

Navigatie: een vaste menubalk met **Jaaroverzicht**, **Registraties**, **Afwezigheden**, **Instellingen** (Klanten, Feestdagen, Algemeen).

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
  in een paar queries laadt en in het geheugen het `DagOverzicht` per dag en het `MaandTotaal` per maand berekent.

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
(bv. via het jaaroverzicht of de lijst van feestdagen). De UI wordt manueel getest.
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
