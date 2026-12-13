# Timesheet

Tijdsregistratie voor meerdere **Gebruikers**, elk met een eigen timesheet: per klant bijhouden hoeveel uren gepresteerd zijn tegenover hoeveel er te presteren waren, met afwezigheden en feestdagen.

## Taal

### Gebruikers en publicatie

**Gebruiker**:
De persoon die aanmeldt en een eigen, afgescheiden timesheet heeft (eigen **Klanten**, **Registraties**, **Afwezigheden**, **Feestdagen** en **Daghelftgrens**); herkend aan het e-mailadres, zonder onderscheid tussen hoofd- en kleine letters. Wordt aangemaakt bij de eerste aanmelding.
_Vermijd_: Account, user, eigenaar (behalve voor de beheerder van de installatie)

**Versie**:
De aanduiding `v<run-nummer> (<korte sha>)` van een publicatie, bv. `v42 (a1b2c3d)`; lokaal `dev`. Staat onderaan de menubalk en in `/health`, en elke geslaagde publicatie krijgt de git-tag `v<run-nummer>`.
_Vermijd_: Release, build, semantische versie

### Klanten en werk

**Klant**:
Organisatie waarvoor uren gepresteerd worden; heeft een **Klantcode** en een eigen lijst **Projecten**.
_Vermijd_: Opdrachtgever, account

**Klantcode**:
Korte, configureerbare afkorting (max. 4 tekens) waarmee een **Klant** in het jaaroverzicht getoond wordt.

**Project**:
Onderdeel van precies één **Klant** waarop een **Registratie** geboekt wordt.

**Gearchiveerd**:
Toestand van een **Klant** of **Project** die niet meer gekozen kan worden voor nieuwe **Registraties**, maar met behoud van bestaande.
_Vermijd_: Verwijderd, inactief

**Actief**:
Toestand van een **Klant** of **Project** die niet **Gearchiveerd** is; een gearchiveerd item weer actief maken heet **terugzetten**.

**Registratie**:
Eén aaneengesloten blok gepresteerde tijd op één dag voor één **Project**, met start, stop en omschrijving.
_Vermijd_: Boeking, entry, prestatie

### Uren

**Weekregeling**:
Het aantal **Te presteren uren** per week voor een **Klant**, geldig vanaf een bepaalde datum, verdeeld over de **Werkdagen** van die regeling.
_Vermijd_: Contract, weekdoel

**Werkdagen**:
De weekdagen waarop bij een **Klant** gewerkt wordt volgens een **Weekregeling**; alleen op die dagen zijn er **Te presteren uren**.
_Vermijd_: Werkweek, dienstrooster

**Te presteren uren**:
De uren die op een dag of in een periode voor een **Klant** verwacht worden, afgeleid uit de **Weekregeling** en verminderd door **Afwezigheden** en **Feestdagen**.
_Vermijd_: Doel, norm, verwachte uren

**Gepresteerde uren**:
De som van de duur van de **Registraties** voor een **Klant** op een dag of in een periode.
_Vermijd_: Gewerkte uren, gepresteerd

### Niet-werken

**Afwezigheid**:
Een hele dag of een **Daghelft** waarop niet gepresteerd wordt, van het soort **Ziekte**, **Verlof** of **Opleiding**; geldt altijd voor alle **Klanten** tegelijk.

**Daghelft**:
De voormiddag of de namiddag van een dag.

**Daghelftgrens**:
Het instelbare tijdstip (standaard 12:00) waarop de voormiddag eindigt en de namiddag begint; **Registraties** op een dag met een halve **Afwezigheid** moeten in de andere **Daghelft** vallen.

**Ziekte**:
Soort **Afwezigheid** wegens ziekte.

**Verlof**:
Soort **Afwezigheid** wegens vakantie of vrije dag.

**Opleiding**:
Soort **Afwezigheid** wegens het volgen van een opleiding; kan optioneel één **Klant** aanduiden, voor wie de **Te presteren uren** van die (halve) dag dan als **Gepresteerde uren** meetellen.

**Feestdag**:
Een dag uit de configureerbare lijst van (Belgische) feestdagen waarop er geen **Te presteren uren** zijn.
