# 10: Feestdagen en daghelftgrens per gebruiker

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 06

Spec: [../spec.md](../spec.md) (User stories 16–19)

**What to build:** elke gebruiker heeft een eigen lijst **Feestdagen**. De Belgische feestdagen van een jaar worden voor jou aangemaakt de eerste keer dat jij dat jaar gebruikt, ook als een collega dat jaar al gebruikt heeft. Een brugdag die je toevoegt of een feestdag die je verwijdert, geldt alleen voor jou, en "Belgische feestdagen opnieuw toevoegen" vult alleen jouw lijst aan. Elke gebruiker heeft een eigen **Daghelftgrens**, standaard 12:00.

- [ ] De feestdagendienst filtert, genereert en markeert jaren (`FeestdagJaar`) per huidige gebruiker.
- [ ] Uniciteit `(GebruikerId, Datum)` voor feestdagen en `(GebruikerId, Jaar)` voor `FeestdagJaar`, met een migratie.
- [ ] De instellingendienst leest en schrijft de rij van de huidige gebruiker. Die rij wordt met standaard 12:00 aangemaakt bij het eerste gebruik. De vaste rij met `Id = 1` verdwijnt.
- [ ] Alle plaatsen die de daghelftgrens of de feestdagen gebruiken (registratie- en afwezigheidsvalidatie, de waarschuwing bij een feestdag) gebruiken die van de huidige gebruiker.
- [ ] Dienst-tests met A en B:
  - beide krijgen de 10 Belgische feestdagen van 2026;
  - een feestdag die A verwijdert, blijft bij B;
  - "opnieuw toevoegen" bij A raakt B niet;
  - A's daghelftgrens 13:00 verandert B's 12:00 niet.
- [ ] De bestaande tests blijven groen.

## Comments
