import { defineConfig } from '@playwright/test';

// Os mesmos serviços dos testes de tela de tests/e2e, em outras portas: o Gerencial nesta e o PDV na seguinte.
const port = 5288;

export default defineConfig({
  testDir: 'test',
  testMatch: '*.spec.mjs',
  // Os testes param o serviço do PDV e abrem janelas: um de cada vez.
  workers: 1,
  reporter: [['list']],
  timeout: 90_000,
  expect: { timeout: 15_000 },
  webServer: {
    command: `node ../tests/e2e/server.mjs ${port}`,
    url: `http://127.0.0.1:${port}/api/Company`,
    timeout: 180_000,
    reuseExistingServer: false,
    gracefulShutdown: { signal: 'SIGTERM', timeout: 10_000 },
  },
});
