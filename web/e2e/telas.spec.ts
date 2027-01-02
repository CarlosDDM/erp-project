import { PDV, enter, expect, test } from './base';

const paths = [
  '/inicio',
  '/vendas',
  '/vendas/devolucoes',
  '/vendas/caixas',
  '/catalogo/produtos',
  '/catalogo/produtos/novo',
  '/catalogo/categorias',
  '/estoque',
  '/estoque/entradas',
  '/estoque/entradas/nova',
  '/estoque/transferencias',
  '/estoque/fornecedores',
  '/gestao',
  '/gestao/precos',
  '/gestao/markup',
  '/gestao/relatorios',
  '/configuracoes/lojas',
  '/configuracoes/usuarios',
  '/configuracoes/perfis',
  '/configuracoes/opcoes',
  `${PDV}/`,
  `${PDV}/vendas`,
  `${PDV}/fechar`,
];

for (const [name, width, height] of [
  ['celular', 390, 844],
  ['tablet', 820, 1180],
  ['computador', 1366, 768],
] as const) {
  test(`todas as telas abrem direto e cabem na largura: ${name}`, async ({ page, erp }) => {
    const store = await erp.store();
    await erp.openRegister(store);
    await page.setViewportSize({ width, height });
    await enter(page, store, '/entrar');

    for (const path of paths) {
      await page.goto(path);
      await expect(page.getByText('Carregando…')).toHaveCount(0);
      // No PDV do celular só um lado aparece por vez, e o título fica no outro.
      await expect(
        page.locator('h1, app-shelf').filter({ visible: true }).first(),
        path,
      ).toBeVisible();
      // O conteúdo principal pode rolar para baixo, nunca para o lado.
      const extra = await page.evaluate(() =>
        Math.max(
          ...['html', 'main']
            .map((s) => document.querySelector(s))
            .filter((e) => e !== null)
            .map((e) => e.scrollWidth - e.clientWidth),
        ),
      );
      expect(extra, `${path} passa da largura`).toBeLessThanOrEqual(1);
    }
  });
}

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
