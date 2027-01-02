import type { Page } from '@playwright/test';
import { PDV, enter, expect, test } from '../../../tests/e2e/base';
import { many } from '../../../tests/e2e/helpers/listas';

// Nenhuma lista de escolha pode parar no primeiro lote: o registro 101 precisa aparecer.
test.describe.configure({ timeout: 90_000 });

const searchHint = async (page: Page, term: string) => {
  await page.getByRole('combobox', { name: 'Produto' }).fill(term);
  await expect(
    page.getByText('Mostrando 12 de 13. Digite mais para achar os outros.'),
  ).toBeVisible();
};

test('o PDV conta todas as vendas em espera, mesmo passando de 50', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Fósforo', { price: 1, stock: 500 });
  await many(101, () =>
    erp.send('post', 'order', {
      companyId: store.companyId,
      userId: store.userId,
      items: [{ productId: item.id, quantity: 1 }],
    }),
  );
  await enter(page, store, `${PDV}/`);
  await expect(page.getByRole('button', { name: 'Vendas em espera (101)' })).toBeVisible();
});

test('a busca de produto diz quando há mais resultados do que os mostrados', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  await many(13, (n) => erp.product(store, `Biscoito ${store.code} ${n}`, { price: 1 }));
  await enter(page, store, `${PDV}/`);
  await searchHint(page, `Biscoito ${store.code}`);
});

test('a prateleira diz quando não mostra todos os produtos', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  await erp.product(store, 'Cebola', { price: 1 });
  // Finge um catálogo grande: cadastrar centenas só para o total não muda o que a tela faz.
  await page.route(/\/api\/Product\?/, async (route) => {
    const response = await route.fetch();
    await route.fulfill({ response, json: { ...(await response.json()), totalCount: 250 } });
  });
  await enter(page, store, `${PDV}/`);
  const more = page.getByRole('button', { name: 'Mostrar mais produtos' });
  await more.click();
  await more.click();
  await expect(page.getByText('Mostrando os primeiros 100 de 250. Use a busca')).toBeVisible();
});
