# SOLID refaktor – Leon (predavanja, KAN-52)

## Što je promijenjeno

Prije je lectures.js u jednoj datoteci čitao predmete i predavanja iz localStoragea, stvarao ID-jeve, provjeravao unos, punio padajući izbornik, crtao popis i upravljao spremanjem. Sada su te odgovornosti razdvojene:

| Datoteka | Odgovornost |
| --- | --- |
| lecture-storage.js | čitanje i pisanje JSON popisa u Web Storage |
| lecture-course-catalog.js | popis postojećih predmeta (samo čitanje) |
| lecture-repository.js | popis i dodavanje predavanja |
| lecture-validation.js | pravila provjere novog predavanja |
| lecture-form-view.js | obrazac: unos, izbor predmeta, poruke |
| lecture-list-view.js | popis spremljenih predavanja |
| lecture-controller.js | tijek rada stranice |
| lectures.js | povezuje konkretne implementacije i pokreće kontroler |

U lectures.css uklonjena su svojstva padajućeg izbornika koja su se ponavljala iz styles.css; ostala je samo dopuna (vlastita strelica i razmak za nju).

Ponašanje je isto: predavanje se stvara s nazivom i odabranim predmetom, veza courseId ostaje u zapisu, popis prikazuje predmet uz predavanje, a stranica predmeta i dalje prikazuje pripadajuća predavanja. Ključevi i oblik podataka (biljeske.courses, biljeske.lectures) nisu promijenjeni.

## Primjeri SOLID načela

- **S – Single Responsibility:** svaka datoteka iz tablice ima jedan razlog za promjenu. Primjerice, promjena izgleda stavke popisa dira samo lecture-list-view.js, a prelazak na drugi način pohrane samo lecture-storage.js; validacija i tijek rada ostaju netaknuti.
- **O – Open/Closed:** createLectureValidator prima popis pravila oblika (draft, context) => poruka | null. Novo pravilo, npr. najveća duljina naziva, dodaje se u popis u lectures.js, bez izmjene validatora ili kontrolera. Isto vrijedi za stil: lectures.css proširuje osnovni izgled polja iz styles.css umjesto da ga prepisuje.
- **L – Liskov Substitution:** katalog predmeta i repozitorij predavanja ovise o ugovoru spremnika: read() uvijek vraća polje i ne baca iznimku, a write(items) sprema ili baca iznimku. Svaka implementacija koja poštuje taj ugovor može zamijeniti postojeću: createStorageListStore radi jednako s localStorageom, sessionStorageom ili objektom u memoriji s getItem/setItem. Implementacija koja bi iz read() vratila null ili prešutno progutala grešku pri pisanju prekršila bi ugovor, jer bi kontroler tada javio uspjeh za predavanje koje nije spremljeno.
- **I – Interface Segregation:** kontroler od svake ovisnosti koristi samo ono što mu treba: od kataloga list(), od repozitorija list() i add(), od validatora firstError(), od popisa show(). Katalog predmeta namjerno nema metode za dodavanje ili brisanje jer modul predavanja predmete samo čita.
- **D – Dependency Inversion:** createLectureController prima courses, lectures, validator, form i list kao parametre. Ne poziva document.querySelector ni localStorage; konkretne implementacije odabire i povezuje lectures.js.

## Dobitak

Svaki dio modula predavanja može se razumjeti i mijenjati zasebno. Pravila unosa proširuju se bez diranja tijeka rada, a pohrana i prikaz mogu se zamijeniti bez prepisivanja kontrolera. Kad se aplikacija jednom bude spajala na poslužitelj, mijenjat će se spremnik, a ne logika stvaranja predavanja.

## Provjera nakon refaktora

Tijek rada prođen je u Chromeu na masteru i na ovoj grani, uz usporedbu stanja stranice nakon svakog koraka: stranica bez predmeta, stvaranje predmeta na stranici predmeta, prazan naziv, naziv bez predmeta, uspješno spremanje dvaju predavanja, predavanje čiji predmet ne postoji, neispravni zapisi i pokvaren JSON u pohrani, zadržavanje odabranog predmeta nakon greške, neuspjelo spremanje, blokirana pohrana i pregled predavanja odabranog predmeta na stranici predmeta. Rezultati su jednaki, bez grešaka u konzoli, a stranica predavanja izgleda jednako (isti izračunati stilovi i snimka zaslona).

Stranica se pokreće preko poslužitelja (python -m http.server ili Docker), kao i dosad, jer se lectures.js sada učitava kao ES modul.
