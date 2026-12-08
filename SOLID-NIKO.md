# SOLID refaktor – Niko (studentski profil)

## Što je promijenjeno

Prije je app.js čitao i spremao podatke, provjeravao unos, upravljao DOM-om i određivao tijek rada. Te su odgovornosti sada razdvojene u profile-validation.js, profile-repository.js, profile-view.js i profile-controller.js. app.js služi kao mjesto koje povezuje te dijelove.

Ponašanje profila ostaje isto: student može izraditi, pregledati i urediti profil; profil se i dalje sprema u localStorage tog preglednika.

## Primjeri SOLID principa

- **S – Single Responsibility:** profile-view.js upravlja prikazom, profile-validation.js provjerava unos, a profile-repository.js čita i sprema profil. Svaki dio ima jednu glavnu odgovornost.
- **O – Open/Closed:** createProfileValidator prima popis pravila. Novo pravilo, primjerice ograničenje duljine imena, može se dodati u popis bez promjene načina rada validatora.
- **L – Liskov Substitution:** profil s dodatnim neobaveznim poljem (npr. bojom avatara) može se koristiti svugdje gdje se očekuje osnovni profil. Repozitorij ga sprema i vraća bez gubitka dodatnih polja, a prikaz koristi samo obavezna polja imena, e-maila i studija; zato dodatno polje ne mijenja očekivano ponašanje osnovnog profila.
- **I – Interface Segregation:** kontroler koristi samo male profile API-je: prikaz za unos i poruke, validator s validate, te repozitorij s load i save. Ne ovisi o općem objektu za sve stranice aplikacije.
- **D – Dependency Inversion:** kontroler prima prikaz, validator i repozitorij kroz parametre. Ne dohvaća sam DOM niti izravno koristi localStorage; app.js povezuje konkretne dijelove.

## Dobitak

Promjene jedne odgovornosti manje utječu na ostale. Pravila unosa, prikaz profila i pohranu lakše je zasebno razumjeti i mijenjati. Budući da app.js povezuje komponente, konkretne implementacije spremnika ili prikaza mogu se zamijeniti bez prepisivanja tijeka profila.
