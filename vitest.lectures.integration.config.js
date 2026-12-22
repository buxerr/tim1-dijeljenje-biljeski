import { defineConfig } from 'vitest/config';

// Integracijski test stranice Predavanja: stvarni moduli, DOM iz lectures.html i
// localStorage jsdom okruženja. Ne koristi backend.
export default defineConfig({
  test: {
    environment: 'jsdom',
    include: ['tests/lectures/integration.test.js'],
  },
});
