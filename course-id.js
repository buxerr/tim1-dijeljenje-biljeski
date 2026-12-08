// Ugovor generatora: next() vraća novi, jedinstveni tekstualni id.
// Obje implementacije poštuju isti ugovor pa se mogu međusobno zamijeniti.

export function createUuidIdGenerator(cryptoRef = globalThis.crypto) {
  return {
    next() {
      return cryptoRef.randomUUID();
    },
  };
}

export function createTimestampIdGenerator() {
  return {
    next() {
      return Date.now().toString(36) + Math.random().toString(36).slice(2, 8);
    },
  };
}

export function createDefaultIdGenerator(cryptoRef = globalThis.crypto) {
  return cryptoRef?.randomUUID
    ? createUuidIdGenerator(cryptoRef)
    : createTimestampIdGenerator();
}
