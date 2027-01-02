import { Erp, Store, cnpj, enter, expect, test } from '../../../tests/e2e/base';
import { many } from '../../../tests/e2e/helpers/listas';

// Nenhuma lista de escolha pode parar no primeiro lote: o registro 101 precisa aparecer.
test.describe.configure({ timeout: 90_000 });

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
