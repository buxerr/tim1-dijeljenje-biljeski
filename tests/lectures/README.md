# Testovi modula Predavanja i bilješke (Lectures)

Testovi pokrivaju postojeće ponašanje modula Predavanja i bilješke. Produkcijski kod nije mijenjan.

**Važno:** frontend stranica `lectures.html` zasad sprema predavanja samo u `localStorage` i ne poziva backend. Frontend stranica nema ni obrazac za bilješke: bilješke postoje samo u backend API-ju. Zato se frontend i backend testiraju zasebno. Frontend integracijski test nije end-to-end UI/API test.

## Pokretanje

Iz korijena repozitorija:

```powershell
npm ci

# Frontend: jedinični testovi s pokrivenošću (prag 80 %)
npx vitest run --coverage --config vitest.lectures.config.js

# Frontend: integracijski test stranice Predavanja (stvarni moduli, DOM i localStorage)
npx vitest run --config vitest.lectures.integration.config.js

# Backend: svi testovi uz pokrivenost namespacea Notes.Api.Lectures (prag 80 %)
dotnet test --project backend/Notes.Api.Tests/Notes.Api.Tests.csproj --coverlet --coverlet-output-format cobertura --coverlet-threshold 80 --coverlet-threshold-type line,branch,method --coverlet-include "[Notes.Api]Notes.Api.Lectures.*" --results-directory artifacts/backend-test-results/lectures

# Backend: postoci za klase, metode, linije i grananja
$report = Get-ChildItem artifacts/backend-test-results/lectures -Recurse -Filter 'coverage.cobertura*.xml' | Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName
node scripts/check-cobertura.mjs $report
```

Na .NET SDK-u 10.0.1xx s Microsoft Testing Platformom (`global.json`) putanja projekta zadaje se s `--project`. Bez te zastavice `dotnet test` javlja `Specifying a project for 'dotnet test' should be via '--project'`.

Frontend konfiguracije su zasebne (`vitest.lectures.config.js` i `vitest.lectures.integration.config.js`), pa se ne sukobljavaju sa zajedničkim `vitest.config.js`. `package.json` nije mijenjan, pa se testovi pokreću preko `npx vitest`. HTML izvještaj frontenda nastaje u `artifacts/frontend-coverage-lectures`.

## Backend (`backend/Notes.Api.Tests`, xUnit v3)

| Datoteka | Vrsta | Što provjerava |
|---|---|---|
| `LectureUnitTests.cs` | jedinični, Moq | `LectureInputValidator` (nedostajući naziv, naslov ili sadržaj, granice 120/120/20 000 znakova, mjerenje naziva i naslova nakon uklanjanja razmaka, sadržaj bez uklanjanja razmaka), `TextLectureNoteFactory` s mockiranim `TimeProvider`, `LectureFacade` sa strogim mockovima `ICourseRepository`, `ILectureRepository`, `ILectureNoteRepository`, `LectureNoteFactory` i `INoteUploadedObserver` (popis i stvaranje predavanja, nepostojeći predmet prije validacije, popis i učitavanje bilješki, redoslijed tvornica → spremanje → objava, bez spremanja i objave pri grešci), `NoteUploadedPublisher` (redoslijed promatrača, bez promatrača, greška promatrača zapisana kao upozorenje, otkazivanje se ne guta), `LoggingNoteUploadedObserver`, `LectureController` (200, 201 s `CreatedAtAction`, 400, 404), `LectureResponse.From`, `NoteResponse.From`, iznimke i registracija u `AddLecturesAndNotes` |
| `LecturePatternTests.cs` | jedinični | tvornica bilješki i Observer s ručnim testnim dvojnicima (postojeći testovi) |
| `LectureRepositoryTests.cs` | stvarna SQLite baza u memoriji | `EfLectureRepository` i `EfLectureNoteRepository` (spremanje i `Id`, filtriranje po predmetu ili predavanju, redoslijed po `Id`, `null` za nepostojeće, čitanje bez praćenja promjena, strani ključevi odbijaju nepostojeći predmet ili predavanje, kaskadno brisanje), `LectureConfiguration` i `LectureNoteConfiguration` (tablice, ključevi, obavezni stupci, najveće duljine, strani ključevi) |
| `LecturesApiTests.cs` | integracijski, `WebApplicationFactory` | stvarne HTTP rute `GET/POST /api/courses/{courseId}/lectures`, `GET /api/lectures/{id}`, `GET/POST /api/lectures/{lectureId}/notes` sa zasebnom privremenom SQLite datotekom za svaki test (`CoursesApiFactory`): statusni kodovi, poruke, `Location` zaglavlje, veza predavanja s predmetom i bilješke s predavanjem, zapisi u bazi, nevaljani unosi koji ništa ne spremaju, granične duljine, nepostojeći predmet ili predavanje, nebrojčani `id`, neispravan JSON, događaj za spremljenu bilješku, promatrač koji baca grešku ne kvari odgovor 201, registracija modula u aplikaciji |

U integracijskim testovima API slojevi i baza nisu mockirani. Testovi samo zamjenjuju `TimeProvider` fiksnim vremenom i dodaju promatrača koji bilježi događaje, kako bi se mogli provjeriti vrijeme i objava.

## Frontend (`tests/lectures`, Vitest i jsdom)

| Datoteka | Vrsta | Što provjerava |
|---|---|---|
| `unit/lecture-validation.test.js` | jedinični, `vi.fn()` pravila | pravilo naziva, pravilo postojećeg predmeta, zadani redoslijed pravila, zaustavljanje na prvoj grešci, prazan popis pravila |
| `unit/lecture-storage.test.js` | jedinični, `vi.fn()` Web Storage | čitanje polja, prazan, oštećen ili ne-polje zapis daje `[]`, nedostupna pohrana, lijeni dohvat pohrane, pisanje JSON-a, greška pisanja dolazi do pozivatelja |
| `unit/lecture-course-catalog.test.js` | jedinični, `vi.fn()` spremnik | filtriranje neispravnih predmeta, prazan spremnik, katalog samo čita |
| `unit/lecture-repository.test.js` | jedinični, `vi.fn()` spremnik i generator | filtriranje neispravnih zapisa, spremanje u obliku `{ id, name, courseId }`, zadržavanje postojećih, greška spremnika, `crypto.randomUUID` i zamjenski id |
| `unit/lecture-controller.test.js` | jedinični, `vi.fn()` za katalog, repozitorij, validator, obrazac i popis | početni prikaz s nazivima predmeta, predmet koji ne postoji, bez predmeta, spremanje, validacijska greška, greška pohrane, predmeti nestali prije slanja |
| `unit/lecture-form-view.test.js` | jedinični, stvarni DOM iz `lectures.html` | prikaz i skrivanje obrasca, opcije predmeta kao tekst, zadržavanje ili poništavanje odabira, slanje s uklanjanjem razmaka i `preventDefault`, poruke i stil uspjeha, reset |
| `unit/lecture-list-view.test.js` | jedinični, stvarni DOM iz `lectures.html` | prazan popis, stavke s nazivom predmeta, poruka za nepostojeći predmet, zamjena stavki, nazivi kao tekst |
| `unit/lectures.test.js` | jedinični, `vi.mock` svih modula | ulazna točka povezuje ključeve `biljeske.courses` i `biljeske.lectures`, `localStorage`, prikaze, validator i kontroler te pokreće kontroler |
| `integration.test.js` | integracijski | učitava stvarni `lectures.js` na DOM-u iz `lectures.html` sa stvarnim `localStorage` jsdom okruženja, bez mockova: stranica bez predmeta, pregled predmeta, nevaljan naziv i predmet, spremanje dvaju predavanja povezanih s predmetima, zapis u `localStorage`, ponovno učitavanje stranice, predavanje čiji predmet više ne postoji, oštećen zapis te predmet stvoren na stranici Predmeti kojem se doda predavanje koje stranica Predmeti zatim prikazuje |

## Primjeri za obranu

**Jedinični test: `Facade_UploadNote_CreatesWithFactory_SavesAndThenPublishesEvent`** (`LectureUnitTests.cs`)

Facade dobiva stroge Moq mockove repozitorija, tvornice bilješki i promatrača. Svaki mock u povratnom pozivu (`Callback`) upisuje svoj korak u popis. Test provjerava da je Facade vratio bilješku koju je spremio repozitorij (s `Id = 7`), da su koraci išli redom tvornica → spremanje → objava i da je promatrač dobio točno `NoteUploadedEvent(7, 3, vrijeme)`. Time se dokazuju dva obrasca: Factory Method (Facade ne stvara bilješku sam) i Observer (događaj se objavljuje tek nakon spremanja, s `Id`-om iz baze).

**Integracijski test: `CreateLectureAndUploadNote_SaveLinkedRowsInDatabase`** (`LecturesApiTests.cs`)

Test kroz stvarne HTTP zahtjeve stvori predmet, predavanje `"  Uvod u UML "` i bilješku. Zahtjevi prolaze kroz pravi kontroler, Facade, validator, tvornicu i EF repozitorije do privremene SQLite datoteke tog testa. Nakon toga test izravno iz baze čita retke i provjerava da predavanje ima `CourseId` stvorenog predmeta i uređeni naziv `Uvod u UML`, a bilješka `LectureId` tog predavanja, uređeni naslov, neizmijenjen sadržaj i fiksno vrijeme učitavanja.
