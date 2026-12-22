import { defineConfig } from 'vitest/config';

// Jedinični testovi frontenda modula Predavanja i bilješki i njihova pokrivenost.
// Odvojeno od zajedničkog vitest.config.js; Niko će konfiguracije spojiti u CI.
export default defineConfig({
  test: {
    environment: 'jsdom',
    include: ['tests/lectures/unit/**/*.test.js'],
    coverage: {
      provider: 'v8',
      include: [
        'lecture-controller.js',
        'lecture-course-catalog.js',
        'lecture-form-view.js',
        'lecture-list-view.js',
        'lecture-repository.js',
        'lecture-storage.js',
        'lecture-validation.js',
        'lectures.js',
      ],
      reporter: ['text', 'html', 'lcov'],
      reportsDirectory: 'artifacts/frontend-coverage-lectures',
      perFile: true,
      thresholds: {
        statements: 80,
        branches: 80,
        functions: 80,
        lines: 80,
      },
    },
  },
});
