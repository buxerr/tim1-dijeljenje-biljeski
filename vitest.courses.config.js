import { defineConfig } from 'vitest/config';

// Jedinični testovi frontenda modula Predmeti i njihova pokrivenost.
// Odvojeno od zajedničkog vitest.config.js; Niko će konfiguracije spojiti u CI.
export default defineConfig({
  test: {
    environment: 'jsdom',
    include: ['tests/courses/unit/**/*.test.js'],
    coverage: {
      provider: 'v8',
      include: [
        'courses.js',
        'course-id.js',
        'course-repository.js',
        'course-validation.js',
        'courses-controller.js',
        'courses-view.js',
      ],
      reporter: ['text', 'html', 'lcov'],
      reportsDirectory: 'artifacts/frontend-coverage-courses',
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
