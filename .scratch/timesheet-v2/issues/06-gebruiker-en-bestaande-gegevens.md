# 06: Gebruiker en bestaande gegevens (expand)

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** None (can start immediately)

Spec: [../spec.md](../spec.md) (Domein en datamodel · Huidige gebruiker in de diensten · Toegang · Bestaande gegevens toewijzen)

**What to build:** wie aanmeldt (via Google of de test-login), bestaat daarna als **Gebruiker**. Alle gegevens hebben een eigenaar: bij de opstart gaan gegevens zonder eigenaar naar de gebruiker uit `Timesheet:EigenaarBestaandeGegevens`. Zijn er gegevens zonder eigenaar en ontbreekt die instelling, dan start de app niet. Elke dienst kent de **huidige gebruiker**, maar filtert nog niet. Dat gebeurt in tickets 07 tot 10. Het gedrag voor één gebruiker blijft dus ongewijzigd.

Dit is de expand-stap van een brede wijziging. Alle diensten krijgen in dit ticket de nieuwe parameter, zodat alles in één keer groen blijft.

- [ ] Een nieuwe entiteit `Gebruiker` (`Id`, `Email` genormaliseerd en uniek, `AangemaaktOp`) en een migratie die `GebruikerId` toevoegt aan `Klant`, `Afwezigheid`, `Feestdag`, `FeestdagJaar` en `Instellingen`.
- [ ] Een v1-databank met gegevens gaat zonder verlies over.
- [ ] Een abstractie "huidige gebruiker" in Timesheet.Core. Elke dienst krijgt ze mee. Nieuwe rijen krijgen het `GebruikerId` van de huidige gebruiker.
- [ ] In Timesheet.Web: de implementatie leest het e-mailadres uit de aanmelding. De `Gebruiker` wordt opgezocht of aangemaakt bij de aanmelding (Google en test-login), met normalisatie: trim en kleine letters.
- [ ] De opstart wijst na de migratie in één transactie alle rijen zonder eigenaar toe aan de gebruiker met het adres uit `Timesheet:EigenaarBestaandeGegevens`, en maakt die gebruiker aan als hij nog niet bestaat.
- [ ] Zijn er rijen zonder eigenaar en ontbreekt de instelling, dan stopt de opstart met een Nederlandstalige melding. Een lege databank heeft de instelling niet nodig.
- [ ] Een tweede opstart verandert niets.
- [ ] `deploy/timesheet.env.voorbeeld` en `deploy/README.md` vermelden de nieuwe instelling, met een voorbeeldadres op `@voorbeeld.be`.
- [ ] Testhulp in Timesheet.Tests: een vaste huidige gebruiker, naar het voorbeeld van `VasteKlok`. Alle bestaande dienst-tests gebruiken een standaardgebruiker en blijven ongewijzigd groen.
- [ ] Nieuwe dienst-tests voor de toewijzing:
  - rijen zonder eigenaar plus een adres: alles staat daarna bij die gebruiker;
  - een tweede run doet niets;
  - zonder adres: een fout;
  - een lege databank zonder adres: geen fout.
- [ ] De bestaande E2E-tests blijven groen.

## Comments
