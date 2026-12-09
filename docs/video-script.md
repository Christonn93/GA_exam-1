# Videomanus – Kursplassen

**Varighet:** ca. 11 minutter (kravet er 8–12 minutter).  
**Språk:** Norsk, med tekniske begreper på engelsk.  
**Form:** Skjermdeling og tydelig lyd. Webcam er valgfritt.

Manuset er skrevet for å kunne leses nesten ordrett. Juster navn, tidsbruk og personlige KI-eksempler før opptak.

---

## Før opptak

1. Start API-et:

   ```bash
   dotnet run --project src/Kursplassen.Api
   ```

2. Åpne:
   - `http://localhost:5029/scalar` (API-dokumentasjon og manuelle kall)
   - `requests.http` (eksempelkallene i leveransen)
   - `README.md`
   - testfilene og `dotnet test` i et terminalvindu

3. Logg inn og kopier tokens:
   - Deltaker: `nora@example.com` / `Password1!`
   - Instruktør og eier: `ida@example.com` / `Password1!`
   - Annen instruktør: `omar@example.com` / `Password1!`

   Du kan også registrere en ny deltaker, for eksempel `demo.participant@example.com` / `Password1!`.

4. Hvis du vil ha et rent seed-datasett: stopp API-et, slett `src/Kursplassen.Api/app.db`, kjør migreringen på nytt og start API-et.

5. Skjul terminalfaner og editorfaner som inneholder hemmeligheter. Ikke vis JWT-signeringsnøkkelen i `appsettings.Development.json`.

6. Fyll ut `KI-refleksjon.md` og kontroller at den stemmer med det du sier i videoen.

---

## Tidsplan

| Tid | Tema | Skjerm |
|---|---|---|
| 0:00–0:40 | Intro og agenda | `README.md`, solution explorer |
| 0:40–2:00 | Arkitektur og datamodell | `Program.cs`, entities, configurations |
| 2:00–3:10 | Auth, JWT og eierskap | `AuthService`, `JwtTokenService`, endpoints, services |
| 3:10–5:50 | API i bruk | Scalar/`requests.http` og terminal |
| 5:50–6:50 | Validering, feil, logging, rate limiting | validators, middleware |
| 6:50–7:50 | Database og concurrency | `RegistrationRepository`, migrering |
| 7:50–9:00 | Tester | testfiler og `dotnet test` |
| 9:00–10:00 | Utfordring, forbedringer, begrensninger | `README.md` |
| 10:00–11:00 | KI-refleksjon | `KI-refleksjon.md` |
| 11:00–11:30 | Oppsummering | `README.md` |

---

## 0:00–0:40 – Intro

**Skjerm:** `README.md` øverst, deretter solution explorer.

**Si:**

> Hei, jeg heter [navn] og dette er videopresentasjonen for Kursplassen. Jeg har laget et REST API i ASP.NET Core for kurs og påmeldinger. API-et bruker JWT, BCrypt, EF Core og en tjenestebasert lagdeling.
>
> I videoen viser jeg først arkitektur og datamodell, så bruker jeg API-et live. Deretter forklarer jeg sikkerhet, validering, feilhåndtering, logging, tester, én utfordring og mulige forbedringer, og til slutt hvordan jeg har brukt KI.

---

## 0:40–2:00 – Arkitektur og datamodell

**Skjerm:**
- Solution explorer: `src/Kursplassen.Api`, `src/Kursplassen.Core`, `src/Kursplassen.Infrastructure`, `tests`
- `src/Kursplassen.Api/Program.cs`
- `src/Kursplassen.Core/Entities/User.cs`
- `src/Kursplassen.Core/Entities/Course.cs`
- `src/Kursplassen.Core/Entities/Registration.cs`
- `src/Kursplassen.Infrastructure/Configurations/RegistrationConfiguration.cs`

**Si:**

> Løsningen er delt i tre prosjekter. `Api` inneholder endpoints, middleware og autentisering. `Core` inneholder entiteter, DTO-er, tjenester, interfaces og validering. `Infrastructure` inneholder EF Core, konfigurasjon, repositories, migreringer og seed-data. Testprosjektene ligger under `tests`.
>
> Datamodellen følger ER-diagrammet. `User` har id, e-post, passordhash, visningsnavn, rolle og opprettet-tid. `Course` har eier, tittel, beskrivelse, start, slutt, sted, kapasitet, status og tidsstempler. `Registration` knytter én bruker til ett kurs, med påmeldingstid, avbestillingstid og feltet `ActiveParticipantUserId`.
>
> Relasjonene er: en instruktør eier mange kurs, ett kurs har mange påmeldinger, og en bruker kan ha mange påmeldinger. `RegistrationConfiguration` legger en unik indeks på `(CourseId, ActiveParticipantUserId)`. Når en påmelding avbestilles, settes `ActiveParticipantUserId` til null, og da kan deltakeren melde seg på igjen senere. Dette er en databasegaranti i tillegg til sjekkene i tjenestelaget.
>
> Jeg bruker code-first med EF Core-migreringer. Oppgaven nevner MySQL; jeg bruker SQLite etter avklaring med faglærer, og det er dokumentert i README. Modellen og repository-koden er provider-agnostisk, så bytte til MySQL er i hovedsak provider-pakke, connection string og nye migreringer.

---

## 2:00–3:10 – Autentisering, JWT og eierskap

**Skjerm:**
- `src/Kursplassen.Core/Services/AuthService.cs`
- `src/Kursplassen.Api/Authentication/JwtTokenService.cs`
- `src/Kursplassen.Api/Authentication/CurrentUserService.cs`
- `src/Kursplassen.Api/Endpoints/AuthEndpoints.cs`
- `src/Kursplassen.Api/Endpoints/CoursesEndpoints.cs`
- `src/Kursplassen.Core/Services/CourseService.cs` (`UpdateAsync`)
- `src/Kursplassen.Core/Services/RegistrationService.cs` (`CancelAsync`)

**Si:**

> Ved registrering oppretter `AuthService` alltid en `Participant`. Klienten kan ikke velge rolle. Passordet hashes med BCrypt før det lagres; klartekstpassordet når aldri databasen. Ved innlogging sammenlignes passordet med hashen, og vi returnerer et access-token og et refresh-token.
>
> `JwtTokenService` legger bruker-id, visningsnavn og rolle i claims, pluss en `tokenType` som skiller access og refresh. API-et bruker JWT bearer-autentisering. `CurrentUserService` henter bruker-id fra claims, ikke fra request-body. Det er viktig for kravet om at identitet og rolle skal komme fra autentisert kontekst.
>
> På endepunktene bruker jeg rollekrav: `Instructor` for å opprette og endre kurs, `Participant` for påmelding og egne påmeldinger. Men `CourseOwner` og `RegistrationOwner` er ikke egne JWT-roller. De er eierskapskontroller i tjenestelaget. `CourseService.UpdateAsync` sjekker at `course.OwnerUserId` er lik innlogget bruker, og `RegistrationService.CancelAsync` sjekker at påmeldingen tilhører deltakeren. Feil eier får 403.

---

## 3:10–5:50 – API i bruk

**Skjerm:** Scalar på `http://localhost:5029/scalar` eller `requests.http`. Vis også terminalen der API-et kjører, slik at logglinjene er synlige.

**Si og gjør:**

1. **Health check**

   > Jeg starter med health check.

   Kjør `GET /health`.

   > Den returnerer 200 når API-et og databasen er tilgjengelige.

2. **Registrering og innlogging**

   > Så registrerer jeg en ny deltaker.

   Kjør `POST /api/auth/register` med for eksempel:

   ```json
   {
     "email": "demo.participant@example.com",
     "password": "Password1!",
     "displayName": "Demo Participant"
   }
   ```

   > Svaret er 201, og rollen er `Participant`. Deretter logger jeg inn og får et access-token.

   Kjør `POST /api/auth/login` med samme e-post og passord. Kopier `token`.

   > Jeg gjør det samme for instruktøren Ida.

   Logg inn med `ida@example.com` / `Password1!` og kopier tokenet.

   > Nå har jeg to tokens: ett for deltakeren og ett for instruktøren.

3. **Offentlig kursliste**

   > `GET /api/courses` er offentlig og viser bare publiserte kurs som ikke har startet.

   Kjør `GET /api/courses`.

   > Her ser vi blant annet Grunnleggende Python, Introduksjon til SQL og Sikkerhet i webapplikasjoner. Docker-kurset er i fortiden, REST API-kurset er Draft, og Git-kurset er Cancelled, så de vises ikke.

4. **Opprett og publiser kurs**

   > Ida oppretter et nytt kurs.

   Kjør `POST /api/courses` med Ida-token:

   ```json
   {
     "title": "Demo: ASP.NET Core",
     "description": "Kurs opprettet i videoen.",
     "startsAtUtc": "2026-12-20T09:00:00Z",
     "endsAtUtc": "2026-12-20T15:00:00Z",
     "location": "Nettbasert",
     "capacity": 10
   }
   ```

   > Svaret er 201. Nye kurs starter som Draft, så jeg publiserer det med en PATCH.

   Kjør `PATCH /api/courses/{courseId}` med Ida-token:

   ```json
   { "status": 1 }
   ```

   > Nå er status Published.

5. **Kursdetaljer**

   > `GET /api/courses/{courseId}` viser kapasitet, antall aktive påmeldinger og ledige plasser.

   Kjør `GET /api/courses/{courseId}`.

   > Her er det 0 påmeldte og 10 ledige.

6. **Påmelding**

   > Deltakeren melder seg på.

   Kjør `POST /api/courses/{courseId}/registrations` med deltaker-token.

   > 201 Created. Detaljene viser nå 1 påmeldt og 9 ledige.

   Kjør `GET /api/courses/{courseId}` igjen.

7. **Duplikat påmelding**

   > Prøver jeg samme påmelding igjen, får jeg 409 Conflict, fordi deltakeren allerede har en aktiv påmelding.

   Kjør samme `POST` en gang til.

8. **Fullt kurs**

   > Prøver jeg å melde meg på Introduksjon til SQL, som er full, får jeg også 409, men med en annen melding.

   Kjør `POST /api/courses/{sqlCourseId}/registrations` med deltaker-token.

9. **Egne påmeldinger**

   > `GET /api/registrations/mine` viser deltakerens egne påmeldinger med kursinformasjon.

   Kjør `GET /api/registrations/mine` med deltaker-token.

10. **Avbestilling**

    > Jeg avbestiller min påmelding.

    Kjør `DELETE /api/registrations/{registrationId}` med deltaker-token.

    > 204 No Content. Detaljene viser at plassen er frigjort, og deltakeren kan melde seg på igjen.

    Kjør `GET /api/courses/{courseId}`.

11. **Autorisasjonsfeil**

    > Uten token på et beskyttet endepunkt får jeg 401.

    Kjør `GET /api/registrations/mine` uten `Authorization`-header.

12. **Eierskapsfeil**

    > Og en eierskapsfeil: Omar prøver å endre Idas kurs, og får 403.

    Kjør `PATCH /api/courses/{courseId}` med Omar-token:

    ```json
    { "title": "Hijacked" }
    ```

13. **Valideringsfeil**

    > Til slutt en valideringsfeil: registrering med ugyldig e-post og tomt visningsnavn gir 400 med feltfeil.

    Kjør `POST /api/auth/register`:

    ```json
    {
      "email": "not-an-email",
      "password": "Password1!",
      "displayName": ""
    }
    ```

---

## 5:50–6:50 – Validering, feilhåndtering, logging og rate limiting

**Skjerm:**
- `src/Kursplassen.Core/Validation/RegisterRequestValidator.cs`
- `src/Kursplassen.Core/Validation/CreateCourseRequestValidator.cs`
- `src/Kursplassen.Api/Validation/ValidationFilter.cs`
- `src/Kursplassen.Api/Middleware/ExceptionHandlingMiddleware.cs`
- `src/Kursplassen.Api/Middleware/RequestLoggingMiddleware.cs`
- `src/Kursplassen.Api/Middleware/RateLimitingMiddleware.cs`

**Si:**

> Validering ligger i `Core/Validation` med FluentValidation. E-post må være gyldig, passordet må være minst åtte tegn, tittel og sted kan ikke være tomme, slutttid må være etter starttid, og kapasitet må være minst én. `ValidationFilter` kjører validatorer før handleren og kaster en `ValidationException` med feltfeil.
>
> `ExceptionHandlingMiddleware` mapper domenefeil til riktige statuskoder: 400 for validering, 401 for uautentisert, 403 for forbudt, 404 for ikke funnet og 409 for konflikt. Responsen er RFC 7807 `ProblemDetails`. På 500 skjuler vi interne detaljer og stack traces for klienten, men logger dem på serveren.
>
> `RequestLoggingMiddleware` logger metode, path, status, varighet, request-id og bruker. Den logger ikke body, passord eller tokens. Her ser vi loggen i terminalen.
>
> Rate limiting er en global fixed-window limiter: 100 forespørsler per minutt per bruker, eller per IP for anonyme. Ved overskridelse får klienten 429, `Retry-After` og en `ProblemDetails`-respons. Jeg valgte en global limiter fordi den beskytter hele API-et med lite konfigurasjon; en egen strengere limiter for innlogging og registrering er en mulig forbedring. Jeg har verifisert at den faktisk slår inn: 105 kall mot login ga 429 etter grensen.

---

## 6:50–7:50 – Database og concurrency-utfordring

**Skjerm:**
- `src/Kursplassen.Infrastructure/Repositories/RegistrationRepository.cs` (`TryAddActiveAsync`)
- `src/Kursplassen.Infrastructure/Configurations/RegistrationConfiguration.cs`
- `src/Kursplassen.Infrastructure/Migrations/20261203133110_AddUniqueActiveRegistrationIndex.cs`

**Si:**

> Den største utfordringen var samtidige påmeldinger. En naiv sjekk som teller aktive påmeldinger og deretter setter inn, kan overselge siste plass: to forespørsler leser begge at det er ledig, og begge setter inn.
>
> Jeg løste det på to nivåer. For det første en unik indeks på `(CourseId, ActiveParticipantUserId)`, som hindrer to aktive påmeldinger for samme deltaker. For det andre `TryAddActiveAsync`, som kjører telling og innsetting i én serialiserbar transaksjon. Da kan ikke to forespørsler begge ta siste plass. Repositoryet prøver på nytt ved midlertidig SQLite-låsing, og en unique-violation oversettes til `Duplicate`.
>
> Jeg har en integrasjonstest som starter to samtidige påmeldinger mot et kurs med én plass, og den krever nøyaktig én 201 og én 409. Det er denne testen jeg viser om litt.

---

## 7:50–9:00 – Tester

**Skjerm:**
- `tests/Kursplassen.UnitTests/Services/AuthServiceTests.cs`
- `tests/Kursplassen.IntegrationTests/Endpoints/RegistrationEndpointTests.cs`
- `tests/Kursplassen.IntegrationTests/Endpoints/CourseEndpointTests.cs`
- terminal

**Si:**

> Jeg har fire enhetstester for `AuthService` med Moq. De tester blant annet at registrering alltid gir `Participant`, at passordet hashes og ikke lagres i klartekst, at duplikat e-post gir konflikt, og at feil passord gir 401.
>
> Integrasjonstestene bruker `WebApplicationFactory` og en midlertidig SQLite-database, ikke produksjonsdatabasen. De går gjennom HTTP-grensen. Her er concurrency-testen: to deltakere mot siste plass. Her er testen for avbestilling som frigjør plass og lar deltakeren melde seg på igjen. Og her er testen som viser at en annen deltaker ikke kan avbestille noen andres påmelding. I `CourseEndpointTests` har jeg også en test for at en instruktør ikke kan endre en annens kurs.

Kjør:

```bash
dotnet test Kursplassen.sln
```

> Alle testene består: fire enhetstester og seksten integrasjonstester.

---

## 9:00–10:00 – Utfordring, forbedringer og begrensninger

**Skjerm:** `README.md`, avsnittet **Known limitations and possible improvements**.

**Si:**

> Utfordringen var altså concurrency og dataintegritet. Mulige forbedringer er å bytte til MySQL, som oppgaven nevner, og å lage en egen strengere rate-limit-policy for innlogging og registrering. Jeg kan også legge til paginering og filtrering på kurslisten.
>
> Jeg har dokumentert noen begrensninger. `GET /api/courses/{courseId}` returnerer kurset selv om det er Draft eller Cancelled, så lenge man kjenner id-en. En strengere policy ville gi 404 for ikke-publiserte kurs med mindre man er eier. Kapasitet kan også settes lavere enn antall aktive påmeldinger; da klamper vi ledige plasser til null, men kurset er teknisk overbooket til noen avbestiller. Og rate limiting er global, ikke auth-spesifikk.

---

## 10:00–11:00 – KI-refleksjon

**Skjerm:** `KI-refleksjon.md`. Du kan også vise et kort utdrag fra `docs/ai/` dersom det støtter refleksjonen.

**Si:**

> Jeg har brukt KI som støtte gjennom hele arbeidet. KI hjalp med prosjektoppsett, mappestruktur, forslag til kode, feilsøking, tester og dokumentasjon. Jeg har selv lest, kjørt og endret det som ble foreslått.
>
> Et konkret eksempel: KI foreslo en egen `IUnitOfWork`-abstraksjon for transaksjoner. Jeg vurderte den og fjernet den, fordi den ble unødvendig kompleks for ett bruksområde. I stedet flyttet jeg transaksjonen inn i `RegistrationRepository.TryAddActiveAsync`, som er enklere å forklare og passer bedre med resten av arkitekturen.
>
> KI hjalp også med å identifisere concurrency-problemet og skrive tester for det. Men jeg måtte verifisere forslagene: blant annet har jeg rettet dokumentasjon, sjekket pakkeversjoner og kjørt testene flere ganger. En begrensning er at KI kan overengineere og lage generiske dokumentasjonsfiler; derfor har jeg ryddet og tilpasset innholdet. Refleksjonen ligger også i `KI-refleksjon.md`.

---

## 11:00–11:30 – Oppsummering

**Skjerm:** `README.md` eller leveranselisten.

**Si:**

> Oppsummert: API-et har alle de påkrevde endepunktene, JWT og BCrypt, eierskapskontroll, DTO-er, validering, global feilhåndtering, strukturert logging, health check, rate limiting, datamodell med relasjoner og tester. README, `requests.http`, migreringer og seed-data ligger i leveransen. Takk for meg.

---

## Kort sjekkliste før innlevering

- [ ] Videoen er 8–12 minutter.
- [ ] Skjermdeling og lyd er tydelig.
- [ ] Alle påkrevde temaer er nevnt.
- [ ] Minst én enhetstest og én integrasjonstest er vist.
- [ ] Én utfordring og minst én mulig forbedring er forklart.
- [ ] KI-refleksjonen i videoen stemmer med `KI-refleksjon.md`.
- [ ] Videolenken er lagt i `video-link.txt`.
