import { enter, expect, test } from './base';

const paths = [
  '/backoffice',
  '/backoffice/vendas',
  '/backoffice/devolucoes',
  '/backoffice/caixas',
  '/backoffice/relatorios',
  '/backoffice/produtos',
  '/backoffice/produtos/novo',
  '/backoffice/categorias',
  '/backoffice/precos',
  '/backoffice/estoque',
  '/backoffice/compras',
  '/backoffice/compras/nova',
  '/backoffice/transferencias',
  '/backoffice/fornecedores',
  '/backoffice/empresas',
  '/backoffice/usuarios',
  '/backoffice/perfis',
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
  await enter(page, await erp.store(), '/backoffice');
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
  await enter(page, store, '/backoffice/categorias');
  await page.getByRole('button', { name: 'Novo departamento' }).click();
  await page.getByLabel('Nome').fill(`Padaria ${store.code}`);
  await page.getByRole('button', { name: 'Salvar' }).click();
  await expect(
    page.getByRole('cell', { name: `Padaria ${store.code}`, exact: true }),
  ).toBeVisible();
  await page.waitForTimeout(2600);
  await expect(
    page.getByRole('cell', { name: `Padaria ${store.code}`, exact: true }),
  ).toBeVisible();
});
