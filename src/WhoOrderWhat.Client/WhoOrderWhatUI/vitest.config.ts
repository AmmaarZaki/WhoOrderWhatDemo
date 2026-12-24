import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    // The first test in a file that lazy-loads routes or Material pays the cold module-transform cost,
    // which can pass vitest's 5s default on a busy machine (e.g. while Rider is indexing).
    testTimeout: 20000,
  },
});
