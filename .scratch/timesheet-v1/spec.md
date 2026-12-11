# Spec: Timesheet v1

Status: ready-for-agent
Category: enhancement

Bron: [plan.md](../../plan.md) · Begrippen: [GLOSSARY.md](../../GLOSSARY.md)

## Problem Statement

Ik werk voor meerdere **Klanten**, elk met een eigen **Weekregeling**. Ik heb geen enkel overzicht dat per dag en per maand toont
hoeveel uren ik voor elke klant gepresteerd heb tegenover hoeveel er te presteren waren. Afwezigheden (ziekte, verlof, opleiding)
en Belgische feestdagen verminderen de te presteren uren, en dat moet ik nu met de hand verrekenen. Mijn **Registraties**
(wanneer, voor welk **Project**, wat gedaan) staan niet op één plek, zodat het moeilijk is om te zien of een maand "rond" is.

## Solution

Een lokale webapplicatie voor één gebruiker (ik), met:

- een **jaaroverzicht**: bovenaan het jaar met knoppen voor het vorige en het volgende jaar, daaronder 12 maandkolommen van links naar rechts.
  Per dag staat er per klant `gepresteerd/te presteren` in `uu:mm`, met labels voor afwezigheden en feestdagen.
  Onderaan elke maand staat per klant het maandtotaal;
- een **registratiescherm** om per dag registraties in te voeren (klant, project, start, stop, omschrijving);
- een **afwezigheidsscherm** om Ziekte, Verlof en Opleiding in te voeren, per hele dag of per **Daghelft**, ook als periode;
- **instellingen** voor klanten (code, kleur, weekregelingen, projecten), feestdagen (Belgische feestdagen automatisch) en de grens tussen voormiddag en namiddag.

De app berekent de **Te presteren uren** automatisch uit de weekregeling, de afwezigheden en de feestdagen, en controleert bij elke invoer dat
registraties en afwezigheden elkaar niet tegenspreken.

## User Stories

### Jaaroverzicht

1. Als gebruiker wil ik bij het openen van de app het jaaroverzicht van het huidige jaar zien, zodat ik meteen zie waar ik sta.
2. Als gebruiker wil ik bovenaan het actieve jaar zien met knoppen voor het vorige en het volgende jaar, zodat ik snel tussen jaren kan wisselen.
3. Als gebruiker wil ik de 12 maanden van het jaar naast elkaar zien, van januari links tot december rechts, zodat ik het hele jaar in één blik heb.
4. Als gebruiker wil ik onder elke maand alle dagen van die maand onder elkaar zien met dagnummer en weekdag, zodat ik elke dag kan terugvinden.
5. Als gebruiker wil ik naast elk dagnummer per klant `gepresteerd/te presteren` zien in `uu:mm` (bv. `AC 6:30/8:00`), zodat ik per dag zie of ik genoeg gepresteerd heb.
6. Als gebruiker wil ik dat een klant alleen in een dagcel verschijnt als er die dag te presteren of gepresteerde uren zijn, zodat de cellen leesbaar blijven.
7. Als gebruiker wil ik uren die ik op een weekend of feestdag presteer toch in de dagcel zien (bv. `AC 3:00/0:00`), zodat het overzicht klopt met het maandtotaal.
8. Als gebruiker wil ik elke klant herkennen aan zijn **Klantcode** in de kleur van de klant, zodat ik meerdere klanten in één cel uit elkaar kan houden.
9. Als gebruiker wil ik een afwezigheid als gekleurd label in de dagcel zien (`Ziek` rood, `Verlof` groen, `Opl.` blauw), zodat ik meteen zie waarom er niets te presteren is.
10. Als gebruiker wil ik bij een halve dag afwezigheid een markering `½V` of `½N` zien naast de klantregels, zodat ik weet welke daghelft ik afwezig was.
11. Als gebruiker wil ik bij een hele dag afwezigheid alleen het label zien in plaats van de klantregels, behalve voor een klant met gepresteerde uren, zodat de cel duidelijk blijft.
12. Als gebruiker wil ik een feestdag als grijs label `Feestdag` zien, met de naam als tooltip, zodat ik weet waarom die dag niets te presteren valt.
13. Als gebruiker wil ik weekends met een grijze achtergrond zien en vandaag gemarkeerd, zodat ik me snel kan oriënteren.
14. Als gebruiker wil ik onderaan elke maand per klant het totaal `gepresteerd/te presteren` zien (bv. `AC 152:00/160:00`), zodat ik weet of de maand rond is.
15. Als gebruiker wil ik dat het maandtotaal ook de uren op weekends en feestdagen meetelt, zodat er geen gepresteerde uren verloren gaan.
16. Als gebruiker wil ik op een dag klikken en naar het registratiescherm van die dag gaan, zodat ik vanuit het overzicht snel uren kan invoeren.
17. Als gebruiker wil ik het overzicht horizontaal kunnen scrollen op een smal scherm, zodat de 12 maanden bruikbaar blijven.

### Te presteren uren

18. Als gebruiker wil ik per klant een aantal weekuren instellen (bv. 38 of 37,5), zodat de app weet hoeveel ik per week voor die klant moet presteren.
19. Als gebruiker wil ik dat de weekuren gelijk over maandag tot vrijdag verdeeld worden (38 u → 7:36 per dag), zodat ik geen verdeling per dag hoef in te stellen.
20. Als gebruiker wil ik dat zaterdag, zondag en feestdagen 0 te presteren uren hebben, zodat ik niet op vrije dagen verwacht word.
21. Als gebruiker wil ik dat een feestdag de week verkort in plaats van uren naar andere dagen te verschuiven, zodat het overeenkomt met hoe feestdagen werken.
22. Als gebruiker wil ik een nieuwe weekregeling vanaf eender welke datum kunnen instellen (bv. vanaf 1 maart 32 u), zodat een gewijzigde regeling het verleden niet verandert.
23. Als gebruiker wil ik bij een weekregeling de afgeleide dagwaarde zien (bv. `38 u → 7:36/dag`), zodat ik kan controleren wat de app per dag verwacht.
24. Als gebruiker wil ik stoppen bij een klant door een weekregeling van 0 u vanaf een datum toe te voegen, zodat er vanaf dan niets meer te presteren is.

### Afwezigheden

25. Als gebruiker wil ik een afwezigheid invoeren van het soort Ziekte, Verlof of Opleiding, zodat de te presteren uren automatisch aangepast worden.
26. Als gebruiker wil ik dat elke afwezigheid voor alle klanten tegelijk geldt, zodat ik ze maar één keer hoef in te voeren.
27. Als gebruiker wil ik een afwezigheid voor een hele dag, de voormiddag of de namiddag kunnen invoeren, zodat halve dagen correct verrekend worden.
28. Als gebruiker wil ik dat een halve dag afwezigheid de te presteren uren van die dag halveert, zodat ik de andere helft nog moet presteren.
29. Als gebruiker wil ik dat een voormiddag en een namiddag afwezigheid op dezelfde dag samen 0 te presteren geven, zodat combinaties (VM opleiding, NM verlof) kloppen.
30. Als gebruiker wil ik per daghelft hoogstens één afwezigheid kunnen invoeren, en dat een hele dag elke andere afwezigheid op die dag uitsluit, zodat er geen dubbele afwezigheden zijn.
31. Als gebruiker wil ik bij een Opleiding optioneel een klant kunnen aanduiden, zodat de te presteren uren van die (halve) dag voor die klant als gepresteerd meetellen.
32. Als gebruiker wil ik dat bij een opleiding met klant A de andere klanten voor die (halve) dag niets te presteren hebben, zodat zij geen tekort krijgen.
33. Als gebruiker wil ik een afwezigheid voor een periode (van–tot) invoeren, zodat ik bv. drie weken verlof in één keer kan opgeven.
34. Als gebruiker wil ik dat weekends en feestdagen in een periode overgeslagen worden en dat ik zie hoeveel dagen aangemaakt en overgeslagen zijn, zodat ik weet wat er opgeslagen is.
35. Als gebruiker wil ik dat een afwezigheid op één losse weekenddag of feestdag geweigerd wordt, zodat ik geen zinloze afwezigheden invoer.
36. Als gebruiker wil ik dat een periode met een conflict op één dag volledig geweigerd wordt, met de lijst van conflicterende dagen, zodat er niets half opgeslagen wordt.
37. Als gebruiker wil ik dat een afwezigheid geweigerd wordt als er die dag registraties zijn die ermee botsen, met de lijst van die registraties, zodat er nooit uren op een afwezigheid staan.
38. Als gebruiker wil ik elke afwezigheid per dag apart kunnen aanpassen of verwijderen, ook als ik ze als periode invoerde, zodat ik één dag kan corrigeren.
39. Als gebruiker wil ik op het afwezigheidsscherm alle afwezigheden van een jaar zien met jaarnavigatie, zodat ik een overzicht heb.
40. Als gebruiker wil ik per soort het totaal in dagen zien (halve dag = 0,5, bv. `Verlof 12,5 dagen`), zodat ik weet hoeveel verlof ik opgenomen heb.

### Registraties

41. Als gebruiker wil ik een registratie invoeren met klant, project, startuur, stopuur en omschrijving, zodat ik bijhoud wat ik wanneer voor wie deed.
42. Als gebruiker wil ik dat ik bij het kiezen van een project alleen de projecten van de gekozen klant zie, zodat ik niet per vergissing op een verkeerde klant boek.
43. Als gebruiker wil ik dat project en omschrijving verplicht zijn, zodat elke registratie volledig is.
44. Als gebruiker wil ik start- en stoptijd alleen in stappen van 5 minuten kunnen invoeren, zodat er nooit stil afgerond wordt.
45. Als gebruiker wil ik dat een registratie niet over middernacht kan lopen, zodat elke registratie binnen één dag valt.
46. Als gebruiker wil ik dat registraties elkaar niet kunnen overlappen, ook niet tussen klanten, zodat ik nooit twee keer dezelfde tijd boek.
47. Als gebruiker wil ik aansluitende registraties kunnen invoeren (10:00–12:00 en 12:00–13:00), zodat ik mijn dag zonder gaten kan registreren.
48. Als gebruiker wil ik dat een registratie geweigerd wordt op een dag met een hele dag afwezigheid (of VM + NM), zodat afwezigheid en uren elkaar niet tegenspreken.
49. Als gebruiker wil ik bij een voormiddag afwezigheid alleen registraties kunnen invoeren die na de daghelftgrens starten, en bij een namiddag afwezigheid alleen registraties die vóór de grens eindigen, zodat de registraties in de juiste daghelft vallen.
50. Als gebruiker wil ik op weekends en feestdagen wel registraties kunnen invoeren, zodat uitzonderlijk werk ook geregistreerd wordt.
51. Als gebruiker wil ik op het registratiescherm een datumkiezer en knoppen voor de vorige en volgende dag, zodat ik snel tussen dagen wissel.
52. Als gebruiker wil ik op het registratiescherm zien of er die dag een afwezigheid of feestdag is, zodat ik weet welke beperkingen gelden.
53. Als gebruiker wil ik de duur live zien terwijl ik start en stop invul, zodat ik mijn invoer kan nakijken.
54. Als gebruiker wil ik de registraties van de dag gesorteerd op starttijd zien, met tijd, klantcode, project, omschrijving en duur, zodat ik mijn dag kan nakijken.
55. Als gebruiker wil ik een registratie kunnen aanpassen en (na bevestiging) verwijderen, zodat ik fouten kan herstellen.
56. Als gebruiker wil ik onder de lijst per klant het dagtotaal `gepresteerd/te presteren` zien, zodat ik weet of de dag rond is.
57. Als gebruiker wil ik duidelijke Nederlandstalige foutmeldingen bij het formulier, zodat ik weet waarom een registratie geweigerd wordt.

### Klanten en projecten

58. Als gebruiker wil ik klanten aanmaken met naam, een unieke **Klantcode** van maximaal 4 tekens en een kleur, zodat ik ze in het overzicht herken.
59. Als gebruiker wil ik per klant een lijst van projecten beheren (toevoegen, hernoemen), zodat ik registraties aan een project kan koppelen.
60. Als gebruiker wil ik een klant of project kunnen archiveren, zodat ik er geen nieuwe registraties meer op kan maken maar de bestaande behouden blijven.
61. Als gebruiker wil ik dat een klant of project met registraties niet verwijderd kan worden, zodat de geschiedenis intact blijft.
62. Als gebruiker wil ik een klant of project zonder verwijzingen wel kunnen verwijderen, zodat ik een vergissing kan wissen.
63. Als gebruiker wil ik een bestaande registratie op een gearchiveerd project nog kunnen aanpassen, zodat ik oude fouten kan herstellen.
64. Als gebruiker wil ik in de klantenlijst gearchiveerde klanten kunnen tonen of verbergen, zodat de lijst overzichtelijk blijft.
65. Als gebruiker wil ik in de klantenlijst de huidige weekuren per klant zien, zodat ik snel mijn regelingen kan controleren.

### Feestdagen

66. Als gebruiker wil ik dat de 10 Belgische wettelijke feestdagen van een jaar automatisch aangemaakt worden wanneer ik dat jaar voor het eerst gebruik, zodat ik ze niet zelf hoef in te voeren.
67. Als gebruiker wil ik dat de feestdagen die van Pasen afhangen (Paasmaandag, Hemelvaart, Pinkstermaandag) correct berekend worden, zodat ze elk jaar op de juiste datum vallen.
68. Als gebruiker wil ik feestdagen kunnen aanpassen, verwijderen en toevoegen (bv. vervangdag of brugdag), zodat de lijst klopt met mijn situatie.
69. Als gebruiker wil ik dat een verwijderde feestdag niet vanzelf terugkomt, zodat mijn aanpassingen blijven gelden.
70. Als gebruiker wil ik een knop om ontbrekende Belgische feestdagen van een jaar opnieuw toe te voegen, zodat ik een vergissing kan herstellen.
71. Als gebruiker wil ik een waarschuwing zien als ik een feestdag toevoeg op een dag met registraties of afwezigheden, zodat ik weet dat die blijven bestaan.

### Algemeen

72. Als gebruiker wil ik de grens tussen voormiddag en namiddag kunnen instellen (standaard 12:00, stappen van 5 minuten), zodat de controle op daghelften aansluit bij mijn werkdag.
73. Als gebruiker wil ik dat een gewijzigde grens bestaande registraties niet opnieuw controleert, zodat oude gegevens niet plots ongeldig worden.
74. Als gebruiker wil ik de app volledig in het Nederlands met datums als `dd/MM/yyyy`, zodat ze aansluit bij mijn taal en gewoonten.
75. Als gebruiker wil ik dat mijn gegevens in een lokaal databankbestand bewaard worden en dat de app zonder login werkt, zodat ik de app privé en eenvoudig kan gebruiken.
76. Als gebruiker wil ik een duidelijke boodschap zien als er nog geen klanten zijn, zodat ik weet dat ik eerst een klant moet aanmaken.

## Implementation Decisions

### Platform

- .NET 11, Blazor Web App met render mode Interactive Server, één gebruiker, geen authenticatie.
- EF Core 11 met de SQLite-provider, code-first migraties, automatisch toegepast bij opstart.
  Het databankbestand staat in de lokale app-datamap van de gebruiker, in een map `Timesheet`.
- Cultuur `nl-BE`; alle teksten in het Nederlands.
- Drie projecten: een Core-bibliotheek (domein, rekenregels, validatie, DbContext), de Blazor-webapp en een xUnit-testproject.
  De webapp bevat geen rekenregels of validatie; de pagina's roepen alleen de diensten van Core aan.

### Tijd

- Alle duur- en urenwaarden worden intern als hele minuten bijgehouden. Ze worden getoond als `uu:mm`; uren mogen boven 24 gaan (`152:30`).
- Weekuren worden ingevoerd als decimaal getal en opgeslagen als minuten.

### Datamodel

- **Klant**: naam (uniek), code (uniek, max. 4 tekens), kleur (hex), gearchiveerd.
- **Project**: hoort bij één klant; naam uniek binnen de klant; gearchiveerd.
- **Weekregeling**: klant, geldig-vanaf-datum (elke dag mag; uniek per klant), weekminuten.
- **Registratie**: project (de klant volgt uit het project), datum, start, stop, omschrijving.
- **Afwezigheid**: datum, soort (Ziekte/Verlof/Opleiding), deel (HeleDag/Voormiddag/Namiddag), optionele klant (alleen bij Opleiding). Eén rij per dag; een periode wordt bij het opslaan opgesplitst in dagen.
- **Feestdag**: datum (uniek), naam.
- **FeestdagJaar**: registreert per jaar dat de Belgische feestdagen gegenereerd zijn, zodat verwijderde feestdagen niet terugkomen.
- **Instellingen**: één rij met de daghelftgrens (standaard 12:00).
- Klanten en projecten met verwijzingen worden nooit verwijderd, alleen gearchiveerd. Archiveren heeft geen invloed op weekregelingen of het verleden.

### Rekenregels (één pure rekenmodule zonder databanktoegang)

- **Basis** voor klant K op dag D: de weekregeling van K met de grootste geldig-vanaf ≤ D (geen → 0). Op zaterdag, zondag en feestdagen is de basis 0, anders `round(weekminuten / 5)` met afronding weg van nul.
- **Daghelften**: voormiddag = `round(basis / 2)`, namiddag = `basis − voormiddag`, zodat VM + NM altijd exact de basis is. Hele dag = basis.
- **Afwezigheid** met minuten m (volgens deel):
  - Ziekte, Verlof, of Opleiding zonder klant: te presteren − m voor alle klanten.
  - Opleiding met klant K: voor K blijft te presteren gelijk en komt er m bij gepresteerd; voor de andere klanten te presteren − m.
- **Gepresteerd** (K, D) = som van (stop − start) van de registraties op projecten van K op D, plus de opleidingsminuten.
- **Maandtotaal** per klant = som van gepresteerd en som van te presteren over alle dagen van de maand. Een klant wordt getoond als één van beide > 0.
- **Zichtbaarheid in de dagcel**: een klant verschijnt als te presteren > 0 of gepresteerd > 0.

### Belgische feestdagen

- Nieuwjaar (1/1), Paasmaandag (Pasen + 1), Dag van de Arbeid (1/5), O.L.H. Hemelvaart (Pasen + 39), Pinkstermaandag (Pasen + 50),
  Nationale feestdag (21/7), O.L.V. Hemelvaart (15/8), Allerheiligen (1/11), Wapenstilstand (11/11), Kerstmis (25/12).
- Paaszondag volgens het Meeus/Jones/Butcher-algoritme.
- De feestdagen worden gegenereerd de eerste keer dat een jaar gebruikt wordt (in eender welk scherm), als dat jaar nog niet in FeestdagJaar staat.
  "Opnieuw toevoegen" voegt alleen de ontbrekende wettelijke feestdagen van dat jaar toe.

### Diensten (publieke interface van Core: dit is het testniveau)

Elke dienst die schrijft geeft een resultaat terug dat slaagt, of een lijst van Nederlandstalige foutmeldingen bevat (bij waarschuwingen: geslaagd, met waarschuwingen).

- **Klantdienst**: klanten aanmaken, aanpassen, archiveren, verwijderen; weekregelingen toevoegen, aanpassen, verwijderen; projecten toevoegen, hernoemen, archiveren, verwijderen; lijsten met en zonder gearchiveerde items.
- **Feestdagdienst**: feestdagen per jaar opvragen (genereert ze bij het eerste gebruik van een jaar), toevoegen (met een waarschuwing bij bestaande registraties of afwezigheden), aanpassen, verwijderen, Belgische feestdagen opnieuw toevoegen.
- **Afwezigheidsdienst**: een periode of een losse dag toevoegen (resultaat: aangemaakte en overgeslagen dagen), aanpassen, verwijderen, afwezigheden per jaar opvragen, totalen per soort in dagen.
- **Registratiedienst**: toevoegen, aanpassen, verwijderen, de registraties van een dag opvragen, het dagtotaal per klant.
- **Jaaroverzichtsdienst**: berekent voor een jaar per dag een dagoverzicht (per klant gepresteerd en te presteren, afwezigheden met deel en soort, feestdag met naam, weekend-vlag) en per maand de totalen per klant. Laadt de gegevens van het jaar in een paar queries en rekent in het geheugen.
- **Instellingendienst**: de daghelftgrens opvragen en aanpassen.

### Validatie

- **Registratie**:
  - klant, project, start, stop en een niet-lege omschrijving zijn verplicht, en het project hoort bij de klant;
  - een nieuwe registratie mag niet op een gearchiveerde klant of een gearchiveerd project staan;
  - start en stop zijn veelvouden van 5 minuten, en start < stop op dezelfde dag;
  - geen overlap met een andere registratie van die dag over alle klanten heen (`a.start < b.stop && b.start < a.stop`);
  - een hele dag afwezigheid of VM + NM weigert de registratie;
  - bij een VM-afwezigheid geldt start ≥ grens, bij een NM-afwezigheid stop ≤ grens.
- **Afwezigheid**:
  - een klant mag alleen bij Opleiding, en die klant is niet gearchiveerd;
  - VM/NM kan alleen als van = tot;
  - in een periode worden weekends en feestdagen overgeslagen, en een losse dag op een weekend of feestdag wordt geweigerd;
  - een hele dag sluit elke andere afwezigheid op die dag uit, en per daghelft is er hoogstens één afwezigheid;
  - de afwezigheid wordt geweigerd als bestaande registraties op die dag dan ongeldig zouden worden. De foutmelding bevat die registraties;
  - een periode is alles-of-niets: bij één conflict wordt de hele periode geweigerd.
- **Feestdag**: toevoegen op een dag met registraties of afwezigheden mag, met een waarschuwing.
- **Instellingen**: een gewijzigde daghelftgrens controleert bestaande registraties niet opnieuw.

### Schermen en routes

- Jaaroverzicht: de startpagina (huidig jaar) en een route per jaar. Een CSS-grid met 12 kolommen. Een klik op een dag opent het registratiescherm van die datum.
- Registraties: route met een optionele datum (ISO-formaat).
- Afwezigheden: route met een optioneel jaar.
- Instellingen: Klanten (lijst en detail met weekregelingen en projecten), Feestdagen (per jaar), Algemeen.
- Een vaste menubalk met Jaaroverzicht, Registraties, Afwezigheden en Instellingen.
- Vaste kleuren per soort: Ziekte rood, Verlof groen, Opleiding blauw, Feestdag grijs.

## Testing Decisions

- **Eén testniveau**: de publieke diensten van Core, tegen een echte SQLite in-memory databank met de echte migraties of het echte schema.
  Er zijn geen unit tests op interne klassen. De rekenmodule en de feestdagengenerator worden via de diensten meegetest.
- Een goede test beschrijft een scenario zoals de gebruiker het beleeft: gegevens via de diensten invoeren en het resultaat controleren via de diensten
  (jaaroverzicht, dagtotaal, foutmeldingen). De test controleert gedrag, geen interne structuur of queries.
  Voorbeeld: "klant met 38 u, verlof VM op dinsdag, registratie 13:00–17:00 → dagoverzicht dinsdag toont 4:00/3:48".
- Te dekken scenario's:
  - **Feestdagen**: de Paasdatum voor 2024 (31/3), 2025 (20/4), 2026 (5/4) en 2027 (28/3), te zien in de feestdagenlijst; alle 10 feestdagen van 2026; een verwijderde feestdag komt niet terug; "opnieuw toevoegen".
  - **Te presteren uren**:
    - 40 u → 8:00 op ma–vr, 0 in het weekend en op een feestdag;
    - 38 u → 7:36; 37,75 u → afronding op de minuut;
    - een weekregeling die midden in een week wisselt; geen regeling vóór de eerste datum;
    - VM + NM = basis bij een oneven aantal minuten.
  - **Afwezigheden**:
    - een hele dag geeft 0 voor alle klanten, VM + NM ook;
    - opleiding met klant A: A behoudt zijn te presteren uren en krijgt evenveel gepresteerd, B → 0. Hetzelfde voor een halve dag;
    - een periode slaat weekend en feestdag over; een losse weekenddag wordt geweigerd;
    - een hele dag + een halve dag geeft een conflict; twee keer VM wordt geweigerd; VM + NM mag;
    - een klant bij Ziekte wordt geweigerd;
    - een conflict met bestaande registraties wordt geweigerd; een periode is alles-of-niets.
  - **Registraties**:
    - overlap wordt geweigerd, ook tussen klanten; aansluitende blokken mogen;
    - over middernacht, een tijd die geen veelvoud van 5 minuten is en een lege omschrijving worden geweigerd;
    - een nieuwe registratie op een gearchiveerd project wordt geweigerd, een bestaande op een gearchiveerd project aanpassen mag;
    - op een hele dag afwezigheid wordt de registratie geweigerd;
    - controle op de daghelft bij VM en NM, en een blok over de grens heen.
  - **Jaaroverzicht**:
    - zichtbaarheid van klanten in een dagcel (uren op zaterdag zijn zichtbaar);
    - het maandtotaal telt weekend- en feestdaguren mee;
    - een feestdag op een dag met bestaande registraties toont 0 te presteren maar behoudt de gepresteerde uren.
  - **Klanten**: unieke code en naam; verwijderen met verwijzingen wordt geweigerd, zonder verwijzingen mag het.
- Elke test krijgt een eigen, verse in-memory databank.
- **Prior art**: geen. De repo bevat nog geen code; deze tests zetten de standaard.
- De Blazor-UI wordt manueel getest (een volledig jaar doorlopen).

## Out of Scope

- Export (Excel/PDF), facturatie en uurtarieven.
- Een live timer (start/stop terwijl je werkt).
- Meerdere gebruikers, login of synchronisatie.
- Een eigen verdeling van de weekuren per weekdag (altijd gelijk over ma–vr).
- Automatische vervangdagen voor feestdagen in het weekend (die voegt de gebruiker zelf toe).
- Afwezigheid voor één klant (een afwezigheid geldt altijd voor alle klanten).
- Geautomatiseerde UI-tests.

## Further Notes

- De woordenlijst in `GLOSSARY.md` is de bron voor alle termen in code, UI en tests (bv. **Registratie**, niet "boeking"; **Te presteren uren**, niet "doel").
- `plan.md` bevat dezelfde beslissingen met een voorgestelde volgorde van uitvoering (skelet → datamodel → rekenregels → instellingen → feestdagen → afwezigheden → registraties → jaaroverzicht → afwerking).
- De .NET 11 SDK (11.0.101) staat op de ontwikkelmachine.
- De repo is nog geen git-repo; een `git init` met een eerste commit is nodig voor `code-review`.
