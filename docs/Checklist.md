# Kursplassen — sjekkliste fra oppstart til innlevering

Sjekklisten organiserer eksamenskravene i arbeidsrekkefølge, fra planlegging til ferdig ZIP-fil. Punkter merket «forslag» er arbeidsstøtte, ikke tilleggskrav i oppgaven. Innleveringsfrist: 11. desember 2026.

## 1. Avklar krav og planlegg løsningen

- [x] Les hele oppgaveteksten, inkludert ER-diagrammet og vurderingskriteriene.
- [x] Lag en oversikt over obligatoriske endepunkter.
- [x] Velg controllere eller Minimal API.
- [x] Velg database-first eller code-first med Entity Framework Core.
- [x] Planlegg tydelig lagdeling med API-lag, tjenestelag og datatilgang.
- [x] Planlegg separate request- og response-DTO-er.
- [x] Avklar hvordan instruktørkontoer skal gjøres tilgjengelige i testdata; offentlig registrering skal bare opprette `Participant`.
- [x] Noter uklarheter som må avklares eller dokumenteres:
    - [x] Hvordan offentlig lesing av kursdetaljer skal forstås opp mot kravet om at instruktører bare kan lese egne kurs. (Offentlig detaljvisning returnerer alle statuser; dokumentert som kjent begrensning i README.)
    - [x] Hvordan upubliserte kurs skal være tilgjengelige for eieren. (`GET /api/courses/mine`.)
    - [x] Hvordan sletting av kurs med bare avbestilte påmeldinger skal håndteres. (Avvises ved aktive påmeldinger; avbestilte rader kaskades ved sletting.)
- [ ] Opprett et løpende notat om KI-bruk, egne vurderinger og endringer.
- [x] Forslag: Opprett Git-repository og del arbeidet inn i små milepæler.

## 2. Opprett løsning og grunnstruktur

- [x] Opprett ASP.NET Core Web API-prosjekt.
- [x] Opprett testprosjekt med xUnit.
- [x] Legg prosjektene til i samme .NET-løsning.
- [x] Opprett struktur for:
    - [x] Endepunkter eller controllere.
    - [x] Request- og response-DTO-er.
    - [x] Tjenester og forretningslogikk.
    - [x] Entiteter og databasekonfigurasjon.
    - [x] Autentisering og autorisasjon.
    - [x] Validering og global feilhåndtering.
- [x] Konfigurer dependency injection.
- [x] Sett opp konfigurasjon for database og JWT (SQLite valgt og dokumentert i README).
- [ ] Forslag: Hold faktiske hemmeligheter utenfor filer som skal leveres. (Dev-nøkkel ligger i `appsettings.Development.json`; bør overstyres med user-secrets før deling/produksjon.)
- [x] Kontroller at løsningen bygger og API-et starter.

## 3. Implementer datamodell og database

### Brukere — `users`

- [x] Opprett feltene fra ER-diagrammet:
    - [x] `id`
    - [x] `email`
    - [x] `password_hash`
    - [x] `display_name`
    - [x] `role`
    - [x] `created_at_utc`
- [x] Støtt konto-rollene `Participant` og `Instructor`.

### Kurs — `courses`

- [x] Opprett feltene fra ER-diagrammet:
    - [x] `id`
    - [x] `owner_user_id`
    - [x] `title`
    - [x] `description`
    - [x] `starts_at_utc`
    - [x] `ends_at_utc`
    - [x] `location`
    - [x] `capacity`
    - [x] `status`
    - [x] `created_at_utc`
    - [x] `updated_at_utc`
- [x] Støtt kursstatusene `Draft`, `Published` og `Cancelled`.

### Påmeldinger — `registrations`

- [x] Opprett feltene fra ER-diagrammet:
    - [x] `id`
    - [x] `course_id`
    - [x] `participant_user_id`
    - [x] `registered_at_utc`
    - [x] `cancelled_at_utc`
    - [x] `active_participant_user_id`

### Relasjoner og integritet

- [x] Knytt hvert kurs til én eier.
- [x] Knytt hver påmelding til ett kurs.
- [x] Knytt hver påmelding til én deltaker.
- [x] Konfigurer datatyper, feltlengder og nullable-felter i samsvar med diagrammet.
- [x] Implementer en løsning som hindrer flere aktive påmeldinger for samme deltaker på samme kurs. (Unik indeks på `(CourseId, ActiveParticipantUserId)`.)
- [x] Planlegg hvordan samtidige påmeldinger skal håndteres uten oversalg. (Serialiserbar transaksjon i `RegistrationRepository.TryAddActiveAsync`.)
- [x] Planlegg hvordan avbestilling, kursoppdatering og sletting skal bevare dataintegriteten. (Kapasitet under aktive påmeldinger er dokumentert som kjent begrensning.)
- [x] Bruk asynkrone databaseoperasjoner.
- [x] Opprett migreringer eller nødvendige databaseoppsettsfiler.
- [x] Kontroller at databasen kan opprettes fra dokumenterte instruksjoner.

## 4. Lag felles API-kontrakter og feilhåndtering

- [x] Definer request-DTO-er for registrering, innlogging og kursoppretting/-oppdatering.
- [x] Definer response-DTO-er for autentisering, kurs og påmeldinger.
- [x] Sørg for at databaseentiteter ikke brukes som API-kontrakter.
- [x] Definer konsistente feilresponser.
- [x] Implementer global feilhåndtering.
- [x] Sørg for at feilresponser ikke inneholder stack trace eller intern informasjon.
- [x] Implementer validering av innkommende data.
- [x] Kontroller at ugyldige felt gir forståelige feilmeldinger.

## 5. Implementer registrering og innlogging

### Registrering

- [x] Implementer `POST /api/auth/register`.
- [x] Tillat registrering uten autentisering.
- [x] Sett rollen til `Participant` på serversiden.
- [x] Sørg for at klienten ikke kan velge `Instructor` gjennom registreringsforespørselen.
- [x] Valider registreringsdata.
- [x] Hash passord med egnet passordhashing.
- [x] Kontroller at passord aldri lagres i klartekst.
- [x] Returner en response-DTO uten passord eller passordhash.

### Innlogging og JWT

- [x] Implementer `POST /api/auth/login`.
- [x] Valider innloggingsinformasjon.
- [x] Returner JWT ved gyldig innlogging.
- [x] Konfigurer JWT-autentisering for beskyttede endepunkter.
- [x] Hent brukeridentitet og rolle fra autentisert kontekst.
- [x] Ikke stol på bruker-ID eller rolle fra request-body.
- [x] Kontroller at manglende eller ugyldig autentisering avvises.

## 6. Implementer kurskatalogen

### Offentlig lesing

- [x] Implementer `GET /api/courses`.
- [x] Vis bare publiserte kurs som ikke har startet.
- [x] Implementer `GET /api/courses/{courseId}`.
- [x] Returner kursdetaljer med:
    - [x] Kapasitet.
    - [x] Antall aktive påmeldinger.
    - [x] Antall ledige plasser.
- [x] Sørg for at kursdetaljer ikke eksponerer sensitive brukeropplysninger.
- [x] Håndter kurs som ikke finnes med en forståelig feilrespons.
- [x] Implementer og dokumenter den avklarte tilgangen til upubliserte kurs. (Offentlig detaljvisning returnerer alle statuser; dokumentert som kjent begrensning i README.)

### Validering av kursdata

- [x] Tittel kan ikke være tom.
- [x] Sted kan ikke være tomt.
- [x] Sluttid må være etter starttid.
- [x] Kapasitet må være minst én.
- [x] Kurs inneholder beskrivelse, starttid, sluttid, sted og kapasitet.
- [x] Feltlengder samsvarer med datamodellen.

## 7. Implementer instruktørfunksjoner og eierskap

- [x] Implementer `POST /api/courses`.
- [x] Begrens oppretting til `Instructor`.
- [x] Sett innlogget instruktør som eier på serversiden.
- [x] Implementer `PUT /api/courses/{courseId}`.
- [x] Tillat bare eieren å oppdatere kurset.
- [x] Implementer `DELETE /api/courses/{courseId}`.
- [x] Tillat bare eieren å slette kurset.
- [x] Avvis sletting av kurs med aktive påmeldinger.
- [x] Håndter sletting av kurs med bare avbestilte påmeldinger i tråd med valgt løsning. (Avbestilte rader kaskades når kurset slettes.)
- [x] Sørg for at `CourseOwner` er en eierskapskontroll, ikke en egen konto- eller JWT-rolle.
- [x] Kontroller at én instruktør ikke kan endre eller slette en annen instruktørs kurs.

## 8. Implementer påmelding og avbestilling

### Påmelding

- [x] Implementer `POST /api/courses/{courseId}/registrations`.
- [x] Begrens endepunktet til `Participant`.
- [x] Hent deltakerens identitet fra autentisert kontekst.
- [x] Tillat bare påmelding når:
    - [x] Kurset finnes.
    - [x] Kurset er publisert.
    - [x] Kurset ikke har startet.
    - [x] Det finnes ledig kapasitet.
    - [x] Deltakeren ikke allerede har en aktiv påmelding.
- [x] Returner forståelige feil med egnet status ved avvisning.
- [x] Sikre at samtidige forespørsler ikke overselger kurset.
- [x] Sikre at samtidige forespørsler fra samme deltaker ikke oppretter to aktive påmeldinger.

### Egne påmeldinger

- [x] Implementer `GET /api/registrations/mine`.
- [x] Begrens endepunktet til `Participant`.
- [x] Returner bare innlogget deltakers egne påmeldinger.
- [x] Inkluder relevant kursinformasjon.

### Avbestilling

- [x] Implementer `DELETE /api/registrations/{registrationId}`.
- [x] Tillat bare deltakeren som eier påmeldingen å avbestille.
- [x] Sørg for at avbestilling frigjør plassen.
- [x] Sørg for at deltakeren kan melde seg på igjen etter avbestilling.
- [x] Sørg for at `RegistrationOwner` er en eierskapskontroll, ikke en egen konto- eller JWT-rolle.

## 9. Implementer logging, health check og rate limiting

- [x] Implementer strukturert logging.
- [x] Kontroller at logger ikke inneholder:
    - [x] Passord.
    - [x] Passordhash.
    - [x] JWT-er.
    - [x] Andre hemmeligheter.
- [x] Implementer offentlig `GET /health`.
- [x] Implementer rate limiting på registrering eller innlogging. (Global fixed-window limiter dekker alle endepunkter, inkludert auth.)
- [x] Skriv en kort begrunnelse for valget av rate limiting. (Se README, «Rate limiting».)
- [x] Kontroller at rate limiting faktisk aktiveres ved gjentatte forespørsler. (Verifisert med 105 kall mot `/api/auth/login`: 6 fikk `429`.)
- [x] Kontroller at globale feil håndteres og logges uten å lekke interne detaljer til klienten.

## 10. Legg inn testdata og prøv hele flyten

- [x] Gjør instruktørkontoer tilgjengelige for demonstrasjon.
- [x] Gjør deltakerkontoer tilgjengelige for demonstrasjon.
- [x] Legg inn kurs som dekker:
    - [x] Publisert, fremtidig kurs med ledige plasser.
    - [x] Fullbooket kurs.
    - [x] Utkast.
    - [x] Avlyst kurs.
    - [x] Startet eller tidligere kurs.
- [x] Legg inn aktive og avbestilte påmeldinger.
- [x] Dokumenter hvordan testdata opprettes.
- [x] Kontroller datoene slik at demonstrasjonen viser riktige tilfeller.
- [ ] Kjør manuelt gjennom:
    - [ ] Registrering og innlogging.
    - [ ] Visning av kursliste og kursdetaljer.
    - [ ] Oppretting og oppdatering av eget kurs.
    - [ ] Avvisning av endring av en annens kurs.
    - [ ] Påmelding.
    - [ ] Avvisning av dobbel aktiv påmelding.
    - [ ] Avvisning av påmelding til fullt, startet eller upublisert kurs.
    - [ ] Visning av egne påmeldinger.
    - [ ] Avbestilling og ny påmelding.
    - [ ] Avvisning av avbestilling av en annens påmelding.
    - [ ] Avvisning av sletting av kurs med aktive påmeldinger.
    - [ ] Sletting av kurs uten aktive påmeldinger.
    - [ ] Samtidige påmeldingsforsøk til siste ledige plass.

## 11. Skriv og kjør automatiserte tester

Testene kan utvikles underveis; dette er kontrollpunktet for å sikre at testleveransen er komplett.

### Obligatoriske tester

- [x] Skriv minst to relevante enhetstester med xUnit for forretningslogikk eller validering.
- [x] Bruk mocking eller stubbing der det er relevant.
- [x] Skriv minst én integrasjonstest av API-et.
- [x] Sørg for at integrasjonstesten dekker API-grensen.
- [x] Sørg for at integrasjonstesten ikke bruker produksjonsdatabase.
- [x] Kjør alle tester og kontroller at de består.

### Forslag til ekstra testdekning

- [x] Ugyldig sluttid avvises.
- [ ] Kapasitet under én avvises.
- [x] Påmelding til fullt kurs avvises.
- [x] Påmelding til utkast avvises.
- [x] Påmelding til startet kurs avvises.
- [x] Dobbel aktiv påmelding avvises.
- [x] Avbestilling frigjør kapasitet.
- [x] Eierskapskontroll avviser feil bruker.
- [x] Samtidige påmeldinger fører ikke til oversalg.

## 12. Fullfør API-dokumentasjon og eksempelkall

- [x] Dokumenter API-et med Swagger/OpenAPI eller tilsvarende.
- [x] Kontroller at alle obligatoriske endepunkter er dokumentert.
- [x] Kontroller at request- og response-kontrakter stemmer med implementasjonen.
- [x] Legg ved eksempelkall i `.http`-fil, Postman, curl eller tilsvarende for:
    - [x] Registrering.
    - [x] Innlogging.
    - [x] Kursflyt.
    - [x] Påmelding.
    - [x] En autorisasjonsfeil.
    - [x] En valideringsfeil.
- [ ] Kjør eksempelkallene og kontroller at de fungerer.

## 13. Fullfør README og KI-refleksjon

### README

- [x] Beskriv prosjektet og funksjonaliteten.
- [x] Oppgi forutsetninger for å kjøre løsningen.
- [x] Beskriv nødvendig konfigurasjon.
- [x] Dokumenter databaseoppsett eller migreringer.
- [x] Oppgi om løsningen bruker database-first eller code-first.
- [x] Dokumenter hvordan API-et startes.
- [x] Dokumenter hvordan testene kjøres.
- [x] Beskriv hvordan testdata og instruktørkontoer gjøres tilgjengelige.
- [x] Forklar kort valget av rate limiting.
- [x] Dokumenter relevante avklaringer, valg og begrensninger.
- [x] Inkluder KI-refleksjon eller henvis til egen fil.

### KI-refleksjon

- [ ] Beskriv hvordan KI ble brukt.
- [ ] Beskriv hva KI bidro med.
- [ ] Forklar hvordan KI påvirket den endelige løsningen.
- [ ] Beskriv hva du selv vurderte, endret eller videreutviklet.
- [ ] Beskriv feil, begrensninger eller utfordringer ved KI-bruken.
- [ ] Kontroller at refleksjonen samsvarer med faktisk bruk.

## 14. Planlegg og spill inn video

- [x] Lag en disposisjon for en video på 8–12 minutter. (`docs/video-script.md`.)
- [ ] Klargjør skjermdeling og kontroller lyd.
- [x] Velg norsk eller engelsk. (Norsk.)
- [ ] Demonstrer API-et i bruk.
- [ ] Forklar:
    - [ ] Autentisering og JWT.
    - [ ] Roller og eierskapskontroll.
    - [ ] Datamodell og relasjoner.
    - [ ] Sentrale endepunkter.
    - [ ] Arkitektur og tjenestelag.
    - [ ] Request- og response-DTO-er.
    - [ ] Validering.
    - [ ] Global feilhåndtering.
    - [ ] Logging.
- [ ] Vis og forklar minst én enhetstest.
- [ ] Vis og forklar minst én integrasjonstest.
- [ ] Beskriv én utfordring og en mulig forbedring.
- [ ] Ta med en kort refleksjon over KI-bruk.
- [ ] Kontroller at videoen viser egen forståelse av løsningen.
- [ ] Se gjennom opptaket og kontroller lengde, lyd og lesbarhet.
- [ ] Kontroller at eventuell videolenke er tilgjengelig for sensor.

## 15. Gjennomfør sluttkontroll fra en ren kopi

- [ ] Forslag: Pakk ut eller kopier løsningen til en ny mappe.
- [ ] Følg README uten å bruke udokumenterte lokale innstillinger.
- [ ] Kontroller at avhengigheter kan gjenopprettes.
- [ ] Kontroller at løsningen bygger.
- [ ] Opprett databasen fra dokumenterte instruksjoner.
- [ ] Legg inn testdata fra dokumenterte instruksjoner.
- [ ] Start API-et.
- [ ] Kjør alle automatiserte tester.
- [ ] Kjør API-eksemplene.
- [ ] Kontroller `/health`.
- [ ] Kontroller autentisering, roller og eierskap.
- [ ] Kontroller at feilresponser og logger ikke lekker hemmeligheter.
- [ ] Kontroller at du kan forklare hele løsningen og sentrale faglige valg.

## 16. Pakk og lever

- [ ] Lag én ZIP-fil med beskrivende filnavn.
- [ ] Inkluder:
    - [ ] Komplett .NET-løsning.
    - [ ] All nødvendig kildekode.
    - [ ] Testprosjekt.
    - [ ] `README.md`.
    - [ ] Migreringer eller databaseoppsett.
    - [ ] Nødvendige data eller databaseutvidelser.
    - [ ] API-eksempler.
    - [ ] KI-dokumentasjon eller KI-erklæring.
    - [ ] Videofil eller tilgjengelig videolenke.
- [ ] Forslag: Fjern unødvendige byggefiler og lokale hemmeligheter før pakking.
- [ ] Åpne ZIP-filen og kontroller innholdet.
- [ ] Kontroller videofilen eller videolenken én siste gang.
- [ ] Lever innen 11. desember 2026.
- [ ] Kontroller at innleveringen er registrert.