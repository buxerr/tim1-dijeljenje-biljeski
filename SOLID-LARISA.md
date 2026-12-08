# SOLID refaktor – Larisa (modul predmeta, KAN-51)

## Što je promijenjeno

Prije je courses.js u jednoj datoteci čitao i spremao predmete, čitao predavanja, generirao id, provjeravao unos, crtao DOM i vodio tijek rada. Te su odgovornosti sada razdvojene:

| Datoteka | Odgovornost |
|---|---|
| course-validation.js | pravila za naziv predmeta |
| course-id.js | generiranje jedinstvenog id-a |
| course-repository.js | čitanje i spremanje predmeta, čitanje predavanja odabranog predmeta |
| courses-view.js | čitanje forme i prikaz popisa i predavanja |
| courses-controller.js | tijek rada: stvaranje, odabir i osvježavanje |
| courses.js | povezuje konkretne dijelove i pokreće stranicu |

Ponašanje i izgled ostaju isti (KAN-11 i KAN-13): stvaranje predmeta s porukom za prazan naziv, spremanje u biljeske.courses kao { id, name }, popis predmeta i predavanja odabranog predmeta povezana po courseId. courses.css i Leonov modul predavanja nisu mijenjani. Stranica se učitava kao ES modul, pa se pokreće preko lokalnog poslužitelja iz README-a, isto kao Nikin profil.

## Primjeri SOLID načela

- **S – Single Responsibility:** courses-view.js samo crta i čita formu, course-repository.js samo radi s pohranom, a courses-controller.js samo vodi tijek. Promjena izgleda popisa dira samo prikaz, a promjena ključa u localStorageu samo repozitorij.
- **O – Open/Closed:** createCourseValidator prima popis pravila. Novo pravilo, npr. najveća duljina naziva, dodaje se u popis bez mijenjanja validatora ili kontrolera.
- **L – Liskov Substitution:** course-id.js ima dvije implementacije istog ugovora (next() vraća novi jedinstveni tekstualni id): createUuidIdGenerator i createTimestampIdGenerator. Repozitorij radi jednako s bilo kojom od njih, a courses.js bira zamjensku kad preglednik nema crypto.randomUUID. Isto vrijedi za spremnik: repozitorij prima bilo koji objekt s getItem i setItem (localStorage, sessionStorage ili spremnik u memoriji).
- **I – Interface Segregation:** kontroler dobiva male API-je prema onome što koristi. Predmeti imaju list i add, a predavanja samo listByCourse, jer ih stranica predmeta samo čita; spremanje predavanja ostaje u Leonovom modulu (KAN-12). Prikaz izlaže samo metode koje kontroler poziva.
- **D – Dependency Inversion:** kontroler prima prikaz, repozitorij predmeta, čitač predavanja i validator kroz parametre. Ne dohvaća DOM i ne koristi localStorage izravno; konkretne dijelove povezuje courses.js.

## Dobitak

Svaki dio je manji i lakše ga je zasebno razumjeti i mijenjati. Kontroler se može provjeriti s lažnim prikazom i spremnikom u memoriji, bez preglednika. Dogovoreni format podataka s KAN-12 nalazi se na jednom mjestu, u course-repository.js.

## Provjera

- Ručno u pregledniku: prazan naziv, naziv od samih razmaka, stvaranje dva predmeta, osvježavanje stranice, odabir predmeta bez predavanja i predmeta s predavanjem dodanim kroz stranicu Predavanja.
- Ista provjera pokrenuta na master grani i na ovoj grani daje iste rezultate, a snimke zaslona su jednake.
