import { defineConfig } from '@playwright/test';

// O Gerencial fica nesta porta e o PDV na seguinte (veja e2e/base.ts).
const port = 5198;

/**
 * Cada serviço entrega as próprias telas, como na loja, cada um no seu endereço, sobre um PostgreSQL
 * temporário.
 */
export default defineConfig({
  // Os testes de um serviço só ficam no projeto dele; os que envolvem mais de um, nesta pasta.
  testDir: '../..',
  testMatch: ['tests/e2e/*.spec.ts', 'web/*/e2e/*.spec.ts'],
  outputDir: 'test-results',
  fullyParallel: true,
  workers: 4,
  forbidOnly: !!process.env['CI'],
  reporter: [['list']],
  timeout: 45_000,
  expect: { timeout: 8_000 },
  use: {
    baseURL: `http://127.0.0.1:${port}`,
    // Usa o Edge já instalado no Windows; em outro sistema, defina E2E_BROWSER.
    channel: process.env['E2E_BROWSER'] ?? 'msedge',
    locale: 'pt-BR',
    timezoneId: 'America/Sao_Paulo',
    viewport: { width: 1280, height: 800 },
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    { name: 'primeiro-acesso', testMatch: '**/primeiro-acesso.spec.ts' },
    {
      name: 'telas',
      testIgnore: ['**/primeiro-acesso.spec.ts', '**/parada.spec.ts', '**/opcoes.spec.ts'],
      dependencies: ['primeiro-acesso'],
    },
    // Mexe na opção que vale para todas as lojas, então roda sozinho.
    { name: 'opcoes', testMatch: '**/opcoes.spec.ts', dependencies: ['telas'] },
    // Para um serviço de cada vez, então roda sozinho, depois de todos.
    { name: 'parada', testMatch: '**/parada.spec.ts', dependencies: ['opcoes'] },
  ],
  webServer: {
    command: `node server.mjs ${port}`,
    url: `http://127.0.0.1:${port}/api/Company`,
    timeout: 180_000,
    reuseExistingServer: false,
    gracefulShutdown: { signal: 'SIGTERM', timeout: 10_000 },
  },
});
