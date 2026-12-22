import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    environment: 'jsdom',
    include: ['tests/profile/unit/**/*.test.js'],
    coverage: {
      provider: 'v8',
      include: ['app.js', 'profile-controller.js', 'profile-repository.js', 'profile-validation.js', 'profile-view.js'],
      reporter: ['text', 'html', 'lcov'],
      reportsDirectory: 'artifacts/frontend-coverage',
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
