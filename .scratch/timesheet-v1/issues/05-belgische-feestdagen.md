# 05: Belgische feestdagen

**Status:** ready-for-agent
**Category:** enhancement
**Blocked by:** 03 (Weekregelingen en jaaroverzicht), 04 (Registraties invoeren en tonen)

Spec: [../spec.md](../spec.md) · Begrippen: [../../../GLOSSARY.md](../../../GLOSSARY.md)

**What to build:** de 10 Belgische wettelijke **Feestdagen** van een jaar worden automatisch aangemaakt de eerste keer dat ik dat jaar gebruik.
Op het feestdagenscherm beheer ik ze per jaar (aanpassen, verwijderen, toevoegen, bv. een vervangdag) en kan ik ontbrekende wettelijke feestdagen opnieuw toevoegen.
Op een feestdag zijn er geen **Te presteren uren**; het jaaroverzicht toont een grijs label `Feestdag` met de naam als tooltip.

- [ ] Migratie voegt feestdagen (datum uniek, naam) en een tabel met gegenereerde jaren toe
- [ ] Generator: Nieuwjaar 1/1, Paasmaandag (Pasen + 1), Dag van de Arbeid 1/5, O.L.H. Hemelvaart (Pasen + 39), Pinkstermaandag (Pasen + 50), Nationale feestdag 21/7, O.L.V. Hemelvaart 15/8, Allerheiligen 1/11, Wapenstilstand 11/11, Kerstmis 25/12; Paaszondag via Meeus/Jones/Butcher
- [ ] Feestdagdienst: feestdagen van een jaar opvragen genereert ze als het jaar nog niet gegenereerd is en onthoudt dat; toevoegen, aanpassen, verwijderen; "opnieuw toevoegen" voegt alleen ontbrekende wettelijke feestdagen van dat jaar toe
- [ ] Generatie gebeurt in elke dienst die een jaar gebruikt (jaaroverzicht, registraties, feestdagen; afwezigheden volgen in 06)
- [ ] Een verwijderde feestdag komt niet vanzelf terug
- [ ] Toevoegen op een dag met registraties mag, maar het resultaat bevat een waarschuwing met wat er die dag staat
- [ ] Rekenmodule: feestdag → basis 0; gepresteerde uren op een feestdag blijven tellen
- [ ] Jaaroverzicht: grijs label `Feestdag` met naam als tooltip
- [ ] Registratiescherm toont een melding als de dag een feestdag is
- [ ] Feestdagenscherm onder Instellingen: route met optioneel jaar, jaarnavigatie, lijst datum + naam, acties, knop "Belgische feestdagen opnieuw toevoegen", waarschuwing zichtbaar
- [ ] Scenariotests: Pasen-afgeleide data voor 2024 (Paasmaandag 1/4), 2025 (21/4), 2026 (6/4), 2027 (29/3) in de feestdagenlijst; alle 10 feestdagen van 2026; verwijderde feestdag komt niet terug bij opnieuw opvragen; "opnieuw toevoegen" zet hem terug zonder duplicaten; 40 u → 0 te presteren op 21/7/2026 (dinsdag) en weektotaal 32 u; feestdag toevoegen op een dag met registraties geeft waarschuwing en het jaaroverzicht toont 0 te presteren met behoud van de gepresteerde uren
- [ ] `dotnet build` en `dotnet test` slagen
