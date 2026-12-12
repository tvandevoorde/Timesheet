# 05: Belgische feestdagen

**Status:** closed
Closed: 2026-12-12
**Category:** enhancement
**Blocked by:** 03 (Weekregelingen en jaaroverzicht), 04 (Registraties invoeren en tonen)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** de 10 Belgische wettelijke **Feestdagen** van een jaar worden automatisch aangemaakt de eerste keer dat ik dat jaar gebruik.
Op het feestdagenscherm beheer ik ze per jaar (aanpassen, verwijderen, toevoegen, bv. een vervangdag) en kan ik ontbrekende wettelijke feestdagen opnieuw toevoegen.
Op een feestdag zijn er geen **Te presteren uren**; het jaaroverzicht toont een grijs label `Feestdag` met de naam als tooltip.

- [x] Migratie voegt feestdagen (datum uniek, naam) en een tabel met gegenereerde jaren toe
- [x] Generator: Nieuwjaar 1/1, Paasmaandag (Pasen + 1), Dag van de Arbeid 1/5, O.L.H. Hemelvaart (Pasen + 39), Pinkstermaandag (Pasen + 50), Nationale feestdag 21/7, O.L.V. Hemelvaart 15/8, Allerheiligen 1/11, Wapenstilstand 11/11, Kerstmis 25/12; Paaszondag via Meeus/Jones/Butcher
- [x] Feestdagdienst: feestdagen van een jaar opvragen genereert ze als het jaar nog niet gegenereerd is en onthoudt dat; toevoegen, aanpassen, verwijderen; "opnieuw toevoegen" voegt alleen ontbrekende wettelijke feestdagen van dat jaar toe
- [x] Generatie gebeurt in elke dienst die een jaar gebruikt (jaaroverzicht, registraties, feestdagen; afwezigheden volgen in 06)
- [x] Een verwijderde feestdag komt niet vanzelf terug
- [x] Toevoegen op een dag met registraties mag, maar het resultaat bevat een waarschuwing met wat er die dag staat
- [x] Rekenmodule: feestdag → basis 0; gepresteerde uren op een feestdag blijven tellen
- [x] Jaaroverzicht: grijs label `Feestdag` met naam als tooltip
- [x] Registratiescherm toont een melding als de dag een feestdag is
- [x] Feestdagenscherm onder Instellingen: route met optioneel jaar, jaarnavigatie, lijst datum + naam, acties, knop "Belgische feestdagen opnieuw toevoegen", waarschuwing zichtbaar
- [x] Scenariotests: Pasen-afgeleide data voor 2024 (Paasmaandag 1/4), 2025 (21/4), 2026 (6/4), 2027 (29/3) in de feestdagenlijst; alle 10 feestdagen van 2026; verwijderde feestdag komt niet terug bij opnieuw opvragen; "opnieuw toevoegen" zet hem terug zonder duplicaten; 40 u → 0 te presteren op 21/7/2026 (dinsdag) en weektotaal 32 u; feestdag toevoegen op een dag met registraties geeft waarschuwing en het jaaroverzicht toont 0 te presteren met behoud van de gepresteerde uren
- [x] `dotnet build` en `dotnet test` slagen

## Comments

**2026-12-12 (implementatie):** op branch `integratie/05-feestdagen`.
- Commits:
  - `18583f3`: Core.
  - `639deb0`: UI.
  - Merge `5bf41a3`.
  - Review-fixes `a1fafbf`, merge `fff3015`.
- Feestdagen lezen gaat via één methode die eerst de geraakte jaren genereert, elk in een eigen context. Jaaroverzicht, registraties en feestdagen gebruiken die.
- Een wettelijke feestdag geldt als "ontbrekend" als er op die datum geen feestdag staat. Een verplaatste feestdag wordt bij "opnieuw toevoegen" dus opnieuw op de wettelijke datum gezet.
- De waarschuwing bij bestaande registraties komt bij toevoegen, maar ook bij aanpassen naar zo'n dag. Afwezigheden komen in de waarschuwing pas met ticket 06.
- Extra, niet gevraagd:
  - De hele dagcel is grijs.
  - Het feestdagenscherm heeft een kolom "Dag" en een bevestiging bij verwijderen.
- Geldige jaren lopen van 1 t.e.m. 9999 (`Kalenderjaar.IsGeldig`).
- Tests: 90 unittests en 12 E2E-tests groen. De E2E-suite is herhaald en bleef groen.