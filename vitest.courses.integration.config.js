import { defineConfig } from 'vitest/config';

// Integracijski test stranice Predmeti: stvarni moduli, DOM iz courses.html i
// localStorage jsdom okruženja. Ne koristi backend.
export default defineConfig({
  test: {
    environment: 'jsdom',
    include: ['tests/courses/integration.test.js'],
  },
});
