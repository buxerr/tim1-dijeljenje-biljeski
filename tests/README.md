# Testovi

## Brzo pokretanje

```powershell
npm ci
npm run test:unit
npm run test:courses:unit
npm run test:lectures:unit
npm run test:integration
npm run test:courses:integration
npm run test:lectures:integration
dotnet tool restore
dotnet test backend/Notes.Api.Tests/Notes.Api.Tests.csproj --coverlet --coverlet-output-format cobertura --coverlet-threshold 80 --coverlet-threshold-type line,branch,method --coverlet-include "[Notes.Api]Notes.Api.Profiles.*,[Notes.Api]Notes.Api.Courses.*,[Notes.Api]Notes.Api.Lectures.*" --results-directory artifacts/backend-test-results
```

Unit testovi koriste Vitest i jsdom. `npm test` pokreće unit i frontend integration testove za Profile, Predmete te Predavanja i bilješke.

`test:integration` podigne aplikaciju u zasebnom Docker Compose projektu i privremenoj SQLite bazi. UI moduli šalju stvarne HTTP zahtjeve prema API-ju; test ne zamjenjuje kontroler, repozitorij ni bazu mockovima. Skripta na kraju uklanja samo privremeni Compose projekt i njegov volumen.

Skripta sama bira slobodan lokalni port. Po želji se može zadati port s `PROFILE_TEST_PORT=18084`.

.NET testovi koriste xUnit v3 i Moq za izolirane testove. `ProfileApiTests` prolazi kroz `WebApplicationFactory` do stvarnog EF Core repozitorija i vlastite SQLite datoteke.

Pokrivenost modula Profil, Predmeti te Predavanja i bilješke provjerava prag od 80% linija, grananja i metoda. `check-cobertura.mjs` provjerava i udio pokrivenih klasa. Završni izvještaji su HTML za frontend i backend u mapi `artifacts/`.

Za proširenje pokrivenosti na novi modul dodaj testove i odgovarajuću Vitest konfiguraciju te novi namespace u `--coverlet-include`. Prag ostaje 80% za sve uključene module zajedno.
