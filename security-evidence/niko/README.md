# Sigurnosno testiranje: studentski profil (Niko)

Opseg: profilna stranica (`index.html` i `profile-*.js`), profilni ASP.NET Core API (`/api/profile`) i zajednička
HTTP zaglavlja u `nginx.conf`. Moduli predmeta i predavanja nisu mijenjani.

Alat: ZAP 2.17.1 (Docker slika `zaproxy/zap-stable`), zadani prag i zadana pravila, bez konfiguracijske datoteke
koja bi isključivala pravila. Skenirana je samo lokalna aplikacija.

## Okruženje i naredbe

Aplikacija je pokrenuta u zasebnom Compose projektu s vlastitim volumenom, pa testni podaci skenera ne ulaze u
uobičajenu bazu:

    APP_PORT=18084 docker compose -p tim1-niko-security up --build -d

Ista tri skena pokrenuta su prije i poslije izmjena:

    # 1. pasivni sken stranica (spider + pasivna pravila), isti kao zajednički početni sken
    docker run --rm -v "$(pwd)":/zap/wrk zaproxy/zap-stable zap-baseline.py \
      -t http://host.docker.internal:18084 -r zap-baseline-<faza>.html -J zap-baseline-<faza>.json

    # 2. API sken prema OpenAPI opisu, isti kao zajednički početni API sken
    docker run --rm -v "$(pwd)":/zap/wrk zaproxy/zap-stable zap-api-scan.py \
      -t http://host.docker.internal:18084/openapi/v1.json -f openapi -r zap-api-<faza>.html -J zap-api-<faza>.json

    # 3. isti API sken uz ispravnu adresu API-ja (-O), da se API stvarno testira i prije popravka
    docker run --rm -v "$(pwd)":/zap/wrk zaproxy/zap-stable zap-api-scan.py \
      -t http://host.docker.internal:18084/openapi/v1.json -f openapi -O http://host.docker.internal:18084 \
      -r zap-api-host-override-<faza>.html -J zap-api-host-override-<faza>.json

## Rezultati

| Sken | Prije (High / Medium / Low / Info) | Poslije (High / Medium / Low / Info) | Screenshot |
|---|---|---|---|
| Baseline (stranice) | 0 / 2 / 7 / 2 | 0 / 0 / 0 / 2 | `before.png` → `after.png` |
| API, zajednička naredba | 0 / 0 / 4 / 3 | 0 / 0 / **1** / 3 | `before-api.png` → `after-api.png` |
| API uz `-O` | 0 / 0 / 4 / 3 | 0 / 0 / **1** / 3 | `before-api-host-override.png` → `after-api-host-override.png` |

Moj početni baseline jednak je zajedničkom (0 / 2 / 7 / 2).

**Konačni rezultat nije potpuno čist.** Oba API skena i dalje prijavljuju jedan Low nalaz, "Unexpected Content-Type
was returned" (12 instanci). Predajem ga s obrazloženjem kao lažno pozitivan (vidi niže); nije potisnut ni skriven.

## Važno: početni API sken nije testirao API

ASP.NET Core u OpenAPI opisu (`servers`) navodi adresu iz zaglavlja `Host`. Nginx je prosljeđivao `$host`, koji
ne sadrži port, pa je opis navodio `http://host.docker.internal/` umjesto `http://host.docker.internal:18084/`. ZAP
je zato sve `/api/...` zahtjeve poslao na port 80, gdje ne radi ništa: odgovarao je proxy Docker Desktopa s 403.
Vidi se u `zap-api-before.json` (druga stranica `http://host.docker.internal`, svi `/api/*` zahtjevi vraćaju 403).
Zbog toga je početni API sken (3. naredba) ponovljen uz ispravnu adresu (`-O`) prije bilo kakve izmjene.

## Provjera zaglavlja Host

API adresu u OpenAPI opisu i zaglavlju `Location` gradi iz zaglavlja `Host`, koje šalje klijent. I izvorni `$host`
dolazio je od klijenta (samo bez porta), pa je lažni `Host` mogao utjecati na te adrese. Zato `nginx.conf` sada
prihvaća samo poznate adrese aplikacije:

    map $http_host $trusted_http_host {
        default "";
        "~*^(localhost|127\.0\.0\.1|host\.docker\.internal)(:[0-9]{1,5})?$" $http_host;
    }
    if ($trusted_http_host = "") { return 421; }

- Dopušteni su `localhost` i `127.0.0.1`, na kojima je aplikacija objavljena (`127.0.0.1:${APP_PORT}` u
  `compose.yaml`), te `host.docker.internal`, kojim Docker kontejneri (npr. ZAP) dolaze do računala.
- Port smije biti samo broj, jer ga određuje `APP_PORT`, koji nginx u kontejneru ne zna.
- Svaki drugi `Host` (ili zahtjev bez njega) dobiva `421 Misdirected Request` prije svih lokacija, pa ne dolazi do
  API-ja. Backendu se prosljeđuje samo provjerena vrijednost (`$trusted_http_host`).
- Usput je zatvoren i DNS rebinding: tuđa domena koja se razriješi na `127.0.0.1` ne može čitati `/api/profile`.

Ručna provjera (`curl -H "Host: …"`): `localhost:18084`, `LOCALHOST:18084`, `127.0.0.1:18084`,
`host.docker.internal:18084` i `localhost` → 200. `evil.example`, `evil.example:18084`,
`localhost.evil.example:18084`, `169.254.169.254` i HTTP/1.0 bez Host → 421. `localhost:18084@evil.example` i
`localhost:abc` → 400. `POST /api/courses` s lažnim Host → 421, a s dopuštenim
`Location: http://127.0.0.1:18084/api/courses/1`.

ZAP to potvrđuje: pravilo Cloud Metadata Potentially Exposed (90034) šalje probe s lažnim Host zaglavljem, a u
završnim API skenovima svih 7 takvih proba dobiva 421.

Preostalo: port u dopuštenom Hostu i dalje bira klijent, ali adresa uvijek ostaje na istom računalu. Fiksna javna
adresa (npr. iz `APP_PORT` preko nginx predloška) tražila bi izmjene `Dockerfile` i `compose.yaml`, koji su izvan
opsega ovog zadatka.

## Popravljeni nalazi

| Nalaz (ZAP ID) | Rizik | Gdje je popravljen | Popravak | Provjera ponovnim skenom |
|---|---|---|---|---|
| Content Security Policy (CSP) Header Not Set (10038) | Medium | `nginx.conf` | `Content-Security-Policy` (vrijednost niže) | baseline: nema nalaza; CSP prisutan na svim odgovorima |
| Missing Anti-clickjacking Header (10020) | Medium | `nginx.conf` | `X-Frame-Options: DENY` i CSP `frame-ancestors 'none'` | baseline: nema nalaza |
| X-Content-Type-Options Header Missing (10021) | Low | `nginx.conf` | `X-Content-Type-Options: nosniff` | baseline i API: nema nalaza |
| Server Leaks Version Information via "Server" (10036) | Low | `nginx.conf` | `server_tokens off` → `Server: nginx` bez verzije | baseline i API: nema nalaza |
| In Page Banner Information Leak (10009) | Low | `nginx.conf` | `server_tokens off` → 404 stranica bez `nginx/1.31.11` | baseline: nema nalaza |
| Permissions Policy Header Not Set (10063) | Low | `nginx.conf` | `Permissions-Policy: camera=(), microphone=(), geolocation=(), payment=(), usb=()` | baseline: nema nalaza |
| Cross-Origin-Embedder-Policy Missing or Invalid (90004) | Low | `nginx.conf` | `Cross-Origin-Embedder-Policy: require-corp` | baseline: nema nalaza |
| Cross-Origin-Opener-Policy Missing or Invalid (90004) | Low | `nginx.conf` | `Cross-Origin-Opener-Policy: same-origin` | baseline: nema nalaza |
| Cross-Origin-Resource-Policy Missing or Invalid (90004) | Low | `nginx.conf` | `Cross-Origin-Resource-Policy: same-origin` | baseline i API: nema nalaza |
| OpenAPI opis i `Location` navode krivi port | konfiguracija | `nginx.conf` | provjereni Host s portom (`$trusted_http_host`) | API sken bez `-O` sada uvozi 13 URL-ova na `:18084` i testira `/api/*` |
| API vjeruje proizvoljnom `Host` zaglavlju (recenzija PR-a) | konfiguracija | `nginx.conf` | popis dopuštenih hostova, ostalo → 421 | probe s lažnim Host (90034) dobivaju 421; ručni `curl` testovi gore |
| Odgovori profila mogu se spremiti u predmemoriju (10049, Info) | Info | `ProfileController.cs` | `[ResponseCache(NoStore = true)]` → `Cache-Control: no-store` | API: `GET` i `PUT /api/profile` su "Non-Storable Content"; testovi u `ProfileApiTests.cs` |

Sva zaglavlja postavljena su u nginxu s `always`, pa vrijede i za 4xx/5xx odgovore, za statične datoteke i za API.
API ih sam ne postavlja, pa se ne dupliciraju.

### Odabrane vrijednosti i zašto ne kvare aplikaciju

    default-src 'self'; style-src 'self' https://fonts.googleapis.com; font-src https://fonts.gstatic.com;
    img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'

- Stranice nemaju inline skripte ni stilove, pa `'unsafe-inline'` nije potreban.
- `styles.css` uvozi Google Fonts, pa su dopušteni samo `fonts.googleapis.com` (CSS) i `fonts.gstatic.com` (fontovi).
- `lectures.css` crta strelicu padajućeg izbornika kao `data:` SVG, pa `img-src` dopušta `data:`.
- `COEP: require-corp` je siguran jer su svi resursi s iste adrese, a Google Fonts šalje
  `Cross-Origin-Resource-Policy: cross-origin` i `Access-Control-Allow-Origin: *`.
- `Cache-Control: no-store` bez `no-cache` i `Pragma` preporučena je vrijednost za osobne podatke. ASP.NET s
  `Location = None` šalje `no-store,no-cache` bez razmaka. To je ispravan HTTP, ali ga ZAP-ovo pravilo 10049 ne
  prepoznaje.

## Lažno pozitivni i informativni nalazi

**Unexpected Content-Type was returned (100001, Low, API sken), lažno pozitivan.** Svih 12 instanci, i prije i
poslije popravka, pripada adresama izvan API-ja koje poslužuje statični dio nginxa:
- `/`, to jest `index.html`;
- `/api` bez kose crte;
- `/openapi`, nginxov 301 na `/openapi/`;
- nasumična 404 proba;
- probe pravila Cloud Metadata (`/latest/meta-data/`, `/computeMetadata/v1/`, `/metadata/instance`,
  `/opc/v1/instance/`…).

Na tim adresama `text/html` je ispravan odgovor web-stranice. `zap-api-scan.py` cilj svodi na korijen poslužitelja
("Normalised target … to http://host.docker.internal:18084/"), a skripta `AlertOnUnexpectedContentTypes.js`
pretpostavlja da je sve na poslužitelju API. Odgovori samog API-ja (`/api/*`, `/health`, `/openapi/v1.json`) su
JSON, `application/problem+json` ili prazni 404 bez tijela, i nijedan nije prijavljen. Probe za cloud metapodatke
dolaze s lažnim Host zaglavljem, pa ih nginx odbija s 421 (HTML stranica greške); aplikacija ne izlaže
metapodatke. Nalaz nije uklonjen ni potisnut:
- vraćanje JSON-a ili teksta za sve nepoznate adrese pokvarilo bi 404 stranicu web-aplikacije i služilo bi samo
  tome da upozorenje nestane;
- pravilo je ostalo uključeno sa zadanim pragom.

Ako kolegij traži sken bez ijednog Low nalaza, treba pitati nastavnika može li se ovo prihvatiti kao lažno pozitivno.

**Information Disclosure – Sensitive Information in URL (10024, Info, baseline), rezultat skenera.** ZAP-ov spider
ne izvršava JavaScript. Pronašao je `<form id="profile-form">` bez atributa `method`, pa je formu poslao kao
`GET ?email=zaproxy@example.com&fullName=ZAP&studyProgram=ZAP`. U stvarnom tijeku `profile-controller.js` poziva
`event.preventDefault()`, a `profile-repository.js` šalje `PUT /api/profile` s JSON tijelom. Provjereno u pregledniku
nakon popravka: nakon spremanja URL ostaje `http://localhost:18084/`, u mreži je `PUT /api/profile → 200`, a podaci
nisu u URL-u. Preostali rizik postoji samo ako se JavaScript uopće ne učita: tada bi preglednik formu poslao kao
`GET`. Moguće dodatno ojačanje (nije napravljeno, nije traženo) je `method="post"` na formi.

**Storable and Cacheable Content (10049, Info, baseline).** Odnosi se na javne statične datoteke (CSS, JS,
`robots.txt` i `sitemap.xml` kao 404). Predmemoriranje javnih statičnih datoteka je poželjno i ne sadrži osobne
podatke. Profilni API, koji vraća ime i e-mail, sada šalje `Cache-Control: no-store`.

**Ostali informativni nalazi API skena (izvan opsega profila):**
- "A Client Error response code was returned" su očekivani 4xx odgovori na probe (404, 400 i 421 za lažni Host).
- U ranijem skenu nad starijim testnim podacima pojavio se i "Information Disclosure – Suspicious Comments". To je
  ZAP-ov vlastiti XSLT napadni niz koji je aktivni sken spremio kao naziv predmeta ili bilješke, a API ga vraća kao
  običan JSON tekst. U završnim skenovima (novi testni volumen) ga nema.
- "Storable and Cacheable" za `/api/courses*`, `/api/lectures*`, `/health` i `/openapi/v1.json` je informativan.
  Za module predmeta i predavanja odlučuju njihovi autori.

## Provjera da aplikacija i dalje radi

- `dotnet test backend/Notes.Api.Tests`: 57/57 prolazi, od toga 3 nova testa profila. Bez popravka nova 3 testa padaju.
- `nginx -t`: konfiguracija je ispravna.
- U pregledniku, nakon popravka:
  - profil se učitava, uređuje i sprema;
  - na stranici Predmeti predmet se sprema;
  - na stranici Predavanja predavanje se sprema i povezuje s predmetom;
  - fontovi se učitavaju i `data:` strelica se prikazuje;
  - konzola je bez grešaka, a CSP ne prijavljuje nijedno kršenje (`securitypolicyviolation`);
  - `crossOriginIsolated` je `true`.
- `POST /api/courses` sada vraća `Location: http://127.0.0.1:18084/api/courses/{id}` s ispravnim portom.
- Profil koji je ZAP-ov aktivni sken spremio s XSLT napadnim nizom kao imenom prikazuje se kao običan tekst
  (`textContent`), pa se ne izvršava.

## Datoteke

- `before.png`, `after.png`: popis nalaza baseline skena prije i poslije popravka.
- `before-api.png`, `after-api.png`: API sken zajedničkom naredbom.
- `before-api-host-override.png`, `after-api-host-override.png`: API sken uz `-O`.
- `zap-*-before.html|json`, `zap-*-after.html|json`: ZAP izvještaji.
