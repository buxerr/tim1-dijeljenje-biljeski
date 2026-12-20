# Testovi

## Brzo pokretanje

```powershell
npm ci
npm run test:unit
npm run test:integration
dotnet tool restore
dotnet test backend/Notes.Api.Tests/Notes.Api.Tests.csproj --coverlet --coverlet-output-format cobertura --coverlet-threshold 80 --coverlet-threshold-type line,branch,method --coverlet-include "[Notes.Api]Notes.Api.Profiles.*"
```

`test:unit` koristi Vitest i jsdom. Ovisnosti između profila zamjenjuju se funkcijama `vi.fn()`.

`test:integration` podigne aplikaciju u zasebnom Docker Compose projektu i privremenoj SQLite bazi. UI moduli šalju stvarne HTTP zahtjeve prema API-ju; test ne zamjenjuje kontroler, repozitorij ni bazu mockovima. Skripta na kraju uklanja samo privremeni Compose projekt i njegov volumen.

Skripta sama bira slobodan lokalni port. Po želji se može zadati port s `PROFILE_TEST_PORT=18084`.

.NET testovi koriste xUnit v3 i Moq za izolirane testove. `ProfileApiTests` prolazi kroz `WebApplicationFactory` do stvarnog EF Core repozitorija i vlastite SQLite datoteke.

Pokrivenost tvojeg modula provjerava 80% linija, grananja i metoda, a `check-cobertura.mjs` provjerava i udio pokrivenih klasa. Završni izvještaji su HTML za frontend i backend.

Za proširenje na cijeli projekt dodaj testove u odgovarajuće module, proširi `coverage.include` u `vitest.config.js` te `--coverlet-include` u workflowu na `Courses` i `Lectures` namespaceove. Prag ostaje 80% za sve module zajedno.
