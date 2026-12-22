# Testovi modula Predmeti (Courses)

Testovi pokrivaju postojeće ponašanje modula Predmeti. Produkcijski kod nije mijenjan.

## Pokretanje

Iz korijena repozitorija:

```powershell
npm ci

# Frontend: jedinični testovi s pokrivenošću (prag 80 %)
npm run test:courses:unit

# Frontend: integracijski test stranice Predmeti
npm run test:courses:integration

# Backend: svi testovi uz pokrivenost namespacea Notes.Api.Courses (prag 80 %)
dotnet test backend/Notes.Api.Tests/Notes.Api.Tests.csproj --coverlet --coverlet-output-format cobertura --coverlet-threshold 80 --coverlet-threshold-type line,branch,method --coverlet-include "[Notes.Api]Notes.Api.Courses.*" --results-directory artifacts/backend-test-results/courses

# Backend: postoci za klase, metode, linije i grananja
$report = Get-ChildItem artifacts/backend-test-results/courses -Recurse -Filter 'coverage.cobertura*.xml' | Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName
node scripts/check-cobertura.mjs $report
```

Frontend konfiguracije su zasebne (`vitest.courses.config.js`, `vitest.courses.integration.config.js`), pa ne mijenjaju zajednički `vitest.config.js`. Pokretanje je dostupno kroz npm skripte iz `package.json`. HTML izvještaj frontenda nastaje u `artifacts/frontend-coverage-courses`.

## Backend (`backend/Notes.Api.Tests`, xUnit v3)

| Datoteka | Vrsta | Što provjerava |
|---|---|---|
| `CourseUnitTests.cs` | jedinični, Moq | `CourseInputValidator` (nedostajući podaci, granice 120/20 znakova, mjerenje nakon uklanjanja razmaka, pojam pretrage), `StandardCourseFactory` (uklanjanje razmaka, velika slova, `Id` ostaje bazi), obje strategije pretrage, `CourseFacade` s mockiranim repozitorijem, tvornicom i strategijama (pozivi prema repozitoriju, zadana strategija, odabir strategije, prazni rezultati, greške bez poziva repozitorija), `CourseController` (200, 201 s `GetById`, 400, 404), `CourseResponse.From` i registracija u `AddCourses` |
| `CourseRepositoryTests.cs` | stvarna SQLite baza u memoriji | `EfCourseRepository` (spremanje i `Id`, prazan popis, redoslijed po nazivu pa `Id`, dohvat i `null`, čitanje bez praćenja promjena) i `CourseConfiguration` (tablica `Courses`, ključ, obavezni stupci, najveće duljine) |
| `CoursesApiTests.cs` | integracijski, `WebApplicationFactory` | stvarne HTTP rute `GET /api/courses`, `GET /api/courses/{id}`, `POST /api/courses` i `GET /api/courses/search` sa zasebnom privremenom SQLite datotekom za svaki test; provjerava statusne kodove, poruke, `Location` zaglavlje, normalizirane vrijednosti spremljene u bazu, nevaljane unose koji ništa ne spremaju, nepostojeći i nebrojčani `id`, pretragu po nazivu (i s hrvatskim slovima) i oznaci, prazne rezultate i registraciju modula u aplikaciji |

U integracijskim testovima ništa nije mockirano: kontroler, Facade, repozitorij i baza su stvarni. `CoursesApiFactory` dijele i drugi moduli, pa nije mijenjan.

## Frontend (`tests/courses`, Vitest i jsdom)

| Datoteka | Vrsta | Što provjerava |
|---|---|---|
| `unit/course-id.test.js` | jedinični | UUID generator, generator iz vremena, odabir zamjenskog generatora kad nema `randomUUID` |
| `unit/course-validation.test.js` | jedinični | zadano pravilo, više vlastitih pravila, poredak poruka |
| `unit/course-repository.test.js` | jedinični, `vi.fn()` spremnik | prazan i oštećen zapis, spremanje u obliku `{ id, name }`, zadržavanje postojećih predmeta, greška spremnika, filtriranje predavanja po `courseId` |
| `unit/courses-controller.test.js` | jedinični, `vi.fn()` za prikaz, repozitorij, čitač predavanja i validator | početni prikaz, odabir predmeta, nepostojeći odabir, prva poruka validacije, spremanje i osvježavanje, zadržan odabir, greška pri spremanju |
| `unit/courses-view.test.js` | jedinični, stvarni DOM iz `courses.html` | slanje forme i uklanjanje razmaka, poruke, reset forme, prazan popis, gumbi i `aria-pressed`, klik, zamjena popisa, prikaz naziva kao teksta, panel predavanja |
| `integration.test.js` | integracijski | učitava stvarni `courses.js` na DOM-u iz `courses.html` sa stvarnim `localStorage` jsdom okruženja: nevaljan unos, stvaranje dvaju predmeta, zapis u `localStorage`, ponovno učitavanje stranice, predavanja odabranog predmeta i predmet bez predavanja |

Stranica Predmeti zasad sprema podatke samo u `localStorage`. Frontend integracijski test zato provjerava suradnju frontend modula, DOM-a i `localStorage`, a ne povezivanje s backendom.

## Primjeri za obranu

**Jedinični test: `Facade_Create_InvalidRequestDoesNotReachFactoryOrRepository`** (`CourseUnitTests.cs`)

Facade dobiva mockiranu tvornicu i mockirani repozitorij u strogom načinu rada (`MockBehavior.Strict`), pa bi svaki neočekivani poziv srušio test. Zahtjev bez naziva mora baciti `CourseValidationException`, a `VerifyNoOtherCalls` potvrđuje da Facade nije pozvao ni tvornicu ni repozitorij. Time se dokazuje redoslijed u Facadeu: prvo provjera, tek onda stvaranje i spremanje.

**Integracijski test: `Create_ValidCourse_Returns201WithLocationAndSavesNormalizedValues`** (`CoursesApiTests.cs`)

Test šalje stvarni HTTP zahtjev `POST /api/courses` s `"  Programsko inženjerstvo "` i `" pi-101 "`. Zahtjev prolazi kroz pravi kontroler, Facade, tvornicu i EF repozitorij do privremene SQLite datoteke. Test provjerava odgovor 201, `Location` zaglavlje prema `/api/courses/{id}` i zatim izravno iz baze čita spremljeni zapis s uređenim vrijednostima `Programsko inženjerstvo` i `PI-101`.
