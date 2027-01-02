import type { Page } from '@playwright/test';
import { PDV, Erp, Store, cnpj, enter, expect, test } from './base';

// Nenhuma lista de escolha pode parar no primeiro lote: o registro 101 precisa aparecer.
test.describe.configure({ timeout: 90_000 });

/** Grava em grupos, para centenas de cadastros não levarem o tempo de uma fila. */
async function many(count: number, create: (n: string) => Promise<unknown>): Promise<void> {
  const numbers = Array.from({ length: count }, (_, i) => String(i + 1).padStart(3, '0'));
  while (numbers.length) await Promise.all(numbers.splice(0, 8).map(create));
}

test('a entrada do PDV mostra a loja e o operador depois dos 100 primeiros', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  // "zz" vai para o fim da ordem alfabética, depois de tudo o que os outros testes criam.
  await many(101, (n) =>
    erp.send('post', 'user', {
      name: `zz ${store.code} ${n}`,
      login: `z${store.code}${n}`,
      password: 'senha-de-teste',
      companies: [{ companyId: store.companyId, roleId: store.roleId }],
    }),
  );
  await many(101, (n) =>
    erp.send('post', 'company', { name: `zz ${store.code} ${n}`, type: 'Matriz' }),
  );

  await page.goto(`${PDV}/entrar`);
  await expect(
    page.getByLabel('Loja').locator('option', { hasText: `zz ${store.code} 101` }),
  ).toHaveCount(1);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await expect(
    page.getByLabel('Operador').locator('option', { hasText: `zz ${store.code} 101` }),
  ).toHaveCount(1);

  // A entrada do Gerencial usa as mesmas listas.
  await page.goto('/entrar');
  await expect(
    page.getByLabel('Loja').locator('option', { hasText: `zz ${store.code} 101` }),
  ).toHaveCount(1);
});

test('acha pelo nome um fornecedor depois dos 100 primeiros', async ({ page, erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Sabão', { price: 5 });
  await many(101, (n) =>
    erp.send('post', 'supplier', {
      name: `zz ${store.code} ${n}`,
      cnpj: cnpj(),
      phone: '11999998888',
      email: 'contato@exemplo.com',
    }),
  );
  const last = `zz ${store.code} 101`;
  await enter(page, store, '/estoque/entradas/nova');

  const supplier = page.getByRole('combobox', { name: 'Fornecedor' });
  await supplier.fill(`zz ${store.code}`);
  await expect(
    page.getByText('Mostrando 12 de 101. Digite mais para achar os outros.'),
  ).toBeVisible();
  await supplier.fill(last);
  await page.getByRole('option', { name: last }).click();
  await expect(supplier).toHaveValue(last);
  await page.getByRole('combobox', { name: 'Produto da nota' }).fill(item.barcode);
  await page.getByRole('combobox', { name: 'Produto da nota' }).press('Enter');
  await page.getByTestId('preco-0').fill('3');
  await page.getByRole('button', { name: 'Salvar rascunho' }).click();

  await expect(page).toHaveURL(/\/estoque\/entradas\/\d+$/);
  // A nota salva continua mostrando o fornecedor escolhido.
  await expect(page.getByRole('combobox', { name: 'Fornecedor' })).toHaveValue(last);
  await page.goto('/estoque/entradas');
  await page.getByRole('combobox', { name: 'Fornecedor' }).fill(last);
  await page.getByRole('option', { name: last }).click();
  await expect(page.getByRole('row', { name: new RegExp(last) })).toBeVisible();
});

/** Bloqueia na loja 101 produtos, e por último o que o teste observa. */
async function blockMany(erp: Erp, store: Store, type: 'Sale' | 'StockEntry', last: number) {
  const block = (id: number) =>
    erp.send('put', `product/${id}/blocks/${type}`, {
      allCompanies: false,
      companyIds: [store.companyId],
      reason: null,
      userId: store.userId,
    });
  await many(101, async (n) => block((await erp.product(store, `AA ${type} ${n}`)).id));
  await block(last);
}

test('a transferência avisa o bloqueio mesmo com mais de 100 produtos bloqueados', async ({
  page,
  erp,
}) => {
  const from = await erp.store();
  const to = await erp.store();
  const item = await erp.product(from, 'zz Óleo', { price: 5, stock: 5 });
  const transfer = await erp.send('post', 'stocktransfer', {
    fromCompanyId: from.companyId,
    toCompanyId: to.companyId,
    userId: from.userId,
    items: [{ productId: item.id, quantity: 1 }],
  });
  await blockMany(erp, to, 'StockEntry', item.id);

  await enter(page, from, `/estoque/transferencias?transferencia=${transfer.id}`);
  await expect(page.getByRole('dialog').getByRole('alert')).toContainText(item.name);
});

test('o resumo avisa a venda bloqueada mesmo com mais de 100 produtos bloqueados antes', async ({
  page,
  erp,
}) => {
  const other = await erp.store();
  const store = await erp.store();
  const item = await erp.product(store, 'zz Vinho', { price: 5 });
  // Os 101 primeiros da ordem alfabética são de outra loja: o desta fica depois do primeiro lote.
  await blockMany(erp, other, 'Sale', item.id);
  await erp.send('put', `product/${item.id}/blocks/Sale`, {
    allCompanies: false,
    companyIds: [store.companyId],
    reason: null,
    userId: store.userId,
  });

  await enter(page, store, '/gestao');
  await expect(page.getByText(`${item.name} com venda bloqueada`)).toBeVisible();
});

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

const searchHint = async (page: Page, term: string) => {
  await page.getByRole('combobox', { name: 'Produto' }).fill(term);
  await expect(
    page.getByText('Mostrando 12 de 13. Digite mais para achar os outros.'),
  ).toBeVisible();
};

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
