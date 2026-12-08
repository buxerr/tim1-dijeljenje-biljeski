// Spremnik popisa zapisa u Web Storageu (localStorage, sessionStorage ili objekt s istim metodama).
//
// Ugovor spremnika, na koji se oslanjaju katalog predmeta i repozitorij predavanja:
//   read()       vraća uvijek polje i nikad ne baca iznimku; prazan, neispravan ili nedostupan zapis daje [].
//   write(items) sprema cijelo polje ili baca iznimku ako spremanje nije moguće.
//
// getStorage se poziva tek pri čitanju ili pisanju, jer pristup window.localStorage može baciti
// iznimku kad preglednik blokira pohranu; tada se to ponaša kao i svaka druga greška pohrane.
export function createStorageListStore(getStorage, key) {
  return {
    read() {
      try {
        const stored = JSON.parse(getStorage().getItem(key) || '[]');
        return Array.isArray(stored) ? stored : [];
      } catch {
        return [];
      }
    },

    write(items) {
      getStorage().setItem(key, JSON.stringify(items));
    },
  };
}
