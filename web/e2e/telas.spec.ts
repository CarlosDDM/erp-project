import { enter, expect, test } from './base';

const paths = [
  '/gerencial/inicio',
  '/gerencial/vendas',
  '/gerencial/vendas/devolucoes',
  '/gerencial/vendas/caixas',
  '/gerencial/catalogo/produtos',
  '/gerencial/catalogo/produtos/novo',
  '/gerencial/catalogo/categorias',

  '/gerencial/estoque',
  '/gerencial/estoque/compras',
  '/gerencial/estoque/compras/nova',
  '/gerencial/estoque/transferencias',
  '/gerencial/estoque/fornecedores',
  '/gerencial/gestao',
  '/gerencial/gestao/precos',
  '/gerencial/gestao/markup',
  '/gerencial/gestao/relatorios',
  '/gerencial/cadastros/lojas',
  '/gerencial/cadastros/usuarios',
  '/gerencial/cadastros/perfis',
  '/pdv',
  '/pdv/vendas',
  '/pdv/fechar',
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
    await enter(page, store, '/gerencial/entrar');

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
  await enter(page, await erp.store(), '/gerencial/estoque');
  await page.getByRole('button', { name: 'Menu' }).click();
  await page.getByRole('link', { name: 'Compras' }).click();
  await expect(page.getByRole('heading', { name: 'Compras' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Compras' })).toBeHidden();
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
  await enter(page, store, '/gerencial/catalogo/categorias');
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
  await page.goto('/gerencial/gestao');
  await expect(page).toHaveURL(/\/entrar$/);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await page.getByRole('button', { name: 'Entrar' }).click();
  await expect(page).toHaveURL(/\/inicio$/);
  const tiles = page.getByRole('navigation', { name: 'Módulos' });
  await expect(tiles.getByRole('link')).toHaveCount(7);

  for (const [name, heading] of [
    ['Vendas', 'Vendas'],
    ['Catálogo', 'Produtos'],
    ['Estoque', 'Estoque'],
    ['Gestão', 'Resumo'],
    ['Cadastros', 'Lojas'],
    ['Integrações', 'Pedidos recebidos'],
  ]) {
    await tiles.getByRole('link', { name, exact: true }).click();
    await expect(page.getByRole('heading', { name: heading, level: 1 })).toBeVisible();
    // Dentro do módulo, o menu não leva a outro módulo.
    await expect(page.locator('aside').getByRole('link', { name: /PDV/ })).toHaveCount(0);
    await page.getByRole('link', { name: 'Todos os módulos' }).click();
  }
  await page.goto('/gerencial/financeiro/segredo');
  await expect(page).toHaveURL(/\/inicio$/);
});

test('cada módulo é baixado só quando é aberto', async ({ page, erp }) => {
  const files = new Set<string>();
  page.on('response', async (r) => {
    if (r.url().endsWith('.js')) files.add(r.url());
  });
  await enter(page, await erp.store(), '/gerencial/inicio');
  await expect(page.getByRole('heading', { name: 'Módulos' })).toBeVisible();
  await page.waitForLoadState('networkidle');
  const before = files.size;
  await page.getByRole('link', { name: 'Cadastros' }).click();
  await expect(page.getByRole('heading', { name: 'Lojas' })).toBeVisible();
  expect(files.size).toBeGreaterThan(before);
});
