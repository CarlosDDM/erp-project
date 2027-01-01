import type { APIRequestContext } from '@playwright/test';
import { enter, expect, test, toast } from './base';

// Estes testes param um serviço de verdade, então rodam um de cada vez.
// O serviço religado compila as consultas de novo na primeira chamada.
test.describe.configure({ mode: 'serial', timeout: 90_000 });

const service = (request: APIRequestContext, name: 'pdv' | 'gerencial', action: string) =>
  request.post(`/__teste/${name}/${action}`);

test.afterEach(async ({ request }) => {
  await service(request, 'pdv', 'iniciar');
  await service(request, 'gerencial', 'iniciar');
});

test('com o Gerencial parado o PDV abre, entra e conclui uma venda', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Autonomo', { price: 7, stock: 5 });
  await service(request, 'gerencial', 'parar');
  expect((await request.get('/gerencial/inicio')).status()).toBe(503);

  await page.goto('/pdv/');
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await page.getByRole('button', { name: 'Entrar' }).click();
  await page.getByTestId('abertura').fill('5000');
  await page.getByRole('button', { name: /^Abrir caixa/ }).click();
  const field = page.getByRole('combobox', { name: 'Produto', exact: true });
  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.locator('app-ticket').getByTestId('total')).toHaveText('R$ 7,00');
  await page.getByTestId('receber-Pix').click();
  await page.getByTestId('concluir').click();
  await expect(page.getByRole('dialog', { name: 'Venda concluída' })).toBeVisible();
  await page.getByTestId('nova-venda').click();
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();

  await page.getByRole('link', { name: 'Sair do PDV' }).click();
  const warning = page.getByRole('dialog', { name: 'O Gerencial está fora do ar' });
  await expect(warning).toContainText('O PDV continua vendendo normalmente.');
  await expect(page).toHaveURL(/\/pdv\/$/);

  await service(request, 'gerencial', 'iniciar');
  expect(await erp.stock(store, item)).toBe(4);
  await warning.getByRole('button', { name: 'Tentar de novo' }).click();
  await expect(page).toHaveURL(/\/gerencial\/inicio$/);
  await expect(page.getByRole('heading', { name: 'Módulos' })).toBeVisible();
});

test('com o PDV parado o Gerencial funciona e avisa ao tentar abri-lo', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Retaguarda', { price: 3 });
  await service(request, 'pdv', 'parar');
  expect((await request.get('/pdv/')).status()).toBe(503);

  await enter(page, store, '/gerencial/inicio');
  await page.getByRole('link', { name: 'PDV', exact: true }).click();
  const warning = page.getByRole('dialog', { name: 'O PDV está fora do ar' });
  await expect(warning).toContainText('O Gerencial continua funcionando.');
  await warning.getByRole('button', { name: 'Voltar' }).click();
  await expect(page).toHaveURL(/\/gerencial\/inicio$/);

  await page.getByRole('link', { name: 'Estoque', exact: true }).click();
  await page.getByRole('button', { name: 'Ajustar estoque' }).click();
  await page.getByRole('combobox', { name: 'Produto do ajuste' }).fill(item.name);
  await page.getByRole('option', { name: item.name }).click();
  await page.getByTestId('ajuste-quantidade').fill('6');
  await page.getByLabel('Motivo').fill('Contagem inicial');
  await page.getByRole('button', { name: 'Salvar ajuste' }).click();
  await toast(page, /[Ee]stoque/);
  expect(await erp.stock(store, item)).toBe(6);

  await service(request, 'pdv', 'iniciar');
  await page.goto('/gerencial/inicio');
  await page.getByRole('link', { name: 'PDV', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Abrir o caixa' })).toBeVisible();
});
