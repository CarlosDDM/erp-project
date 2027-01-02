import { enter, expect, test } from '../../../tests/e2e/base';

test('o menu do celular abre e leva à tela escolhida', async ({ page, erp }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await enter(page, await erp.store(), '/estoque');
  await page.getByRole('button', { name: 'Menu' }).click();
  await page.getByRole('link', { name: 'Entradas' }).click();
  await expect(page.getByRole('heading', { name: 'Entradas' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Entradas' })).toBeHidden();
});

test('gravar enquanto a lista ainda carrega não deixa a tela desatualizada', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  let first = true;
  // Segura a primeira lista: ela responde depois da gravação, com os dados antigos.
  await page.route('**/api/Category', async (route) => {
    if (route.request().method() !== 'GET' || !first) return route.fallback();
    first = false;
    const old = await route.fetch();
    await new Promise((resolve) => setTimeout(resolve, 2500));
    await route.fulfill({ response: old }).catch(() => {});
  });
  await enter(page, store, '/catalogo/categorias');
  await page.getByRole('button', { name: 'Novo departamento' }).click();
  await page.getByLabel('Nome').fill(`Padaria ${store.code}`);
  await page.getByRole('button', { name: 'Salvar' }).click();
  const saved = page.getByRole('button', { name: `Padaria ${store.code}`, exact: true });
  await expect(saved).toBeVisible();
  await page.waitForTimeout(2600);
  await expect(saved).toBeVisible();
});

test('a tela de módulos leva a cada um, e endereço inventado volta para ela', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await page.goto('/gestao');
  await expect(page).toHaveURL(/\/entrar$/);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await page.getByRole('button', { name: 'Entrar' }).click();
  await expect(page).toHaveURL(/\/inicio$/);
  const tiles = page.getByRole('navigation', { name: 'Módulos' });
  await expect(tiles.getByRole('link')).toHaveCount(5);

  for (const [name, heading] of [
    ['Vendas', 'Vendas'],
    ['Catálogo', 'Produtos'],
    ['Estoque', 'Estoque'],
    ['Gestão', 'Resumo'],
    ['Integrações', 'Pedidos recebidos'],
  ]) {
    await tiles.getByRole('link', { name, exact: true }).click();
    await expect(page.getByRole('heading', { name: heading, level: 1 })).toBeVisible();
    // Dentro do módulo, o menu não leva a outro módulo.
    await expect(page.locator('aside').getByRole('link', { name: /PDV/ })).toHaveCount(0);
    await page.getByRole('link', { name: 'Todos os módulos' }).click();
  }
  // Configurações fica no topo, fora dos blocos do dia a dia.
  await expect(tiles.getByRole('link', { name: 'Configurações' })).toHaveCount(0);
  await page.getByRole('link', { name: 'Configurações' }).click();
  await expect(page.getByRole('heading', { name: 'Lojas', level: 1 })).toBeVisible();
  // O endereço antigo leva ao novo, com o resto do caminho.
  await page.goto('/cadastros/perfis');
  await expect(page).toHaveURL(/\/configuracoes\/perfis$/);
  await page.goto('/financeiro/segredo');
  await expect(page).toHaveURL(/\/inicio$/);
});

test('cada módulo é baixado só quando é aberto', async ({ page, erp }) => {
  const files = new Set<string>();
  page.on('response', async (r) => {
    if (r.url().endsWith('.js')) files.add(r.url());
  });
  await enter(page, await erp.store(), '/inicio');
  await expect(page.getByRole('heading', { name: 'Módulos' })).toBeVisible();
  await page.waitForLoadState('networkidle');
  const before = files.size;
  await page.getByRole('link', { name: 'Configurações' }).click();
  await expect(page.getByRole('heading', { name: 'Lojas' })).toBeVisible();
  expect(files.size).toBeGreaterThan(before);
});
