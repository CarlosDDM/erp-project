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
