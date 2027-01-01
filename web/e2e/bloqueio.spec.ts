import type { Page } from '@playwright/test';
import { Erp, Item, Store, enter, expect, test } from './base';

// Os nomes começam com "AA" para aparecerem na primeira página da prateleira, ordenada por nome.
const notice = (page: Page, text: string) =>
  expect(page.getByRole('alert').filter({ hasText: text })).toBeVisible();
const total = (page: Page) => page.getByTestId('total');
const onShelf = (page: Page, item: Item) =>
  page.locator('app-shelf').getByRole('button', { name: new RegExp(item.name) });
const scan = async (page: Page, text: string) => {
  const field = page.getByRole('combobox', { name: 'Produto', exact: true });
  await field.fill(text);
  await field.press('Enter');
};

const block = (
  erp: Erp,
  store: Store,
  item: Item,
  type: 'Sale' | 'StockEntry',
  companyIds?: number[],
  reason?: string,
) =>
  erp.send('put', `product/${item.id}/blocks/${type}`, {
    allCompanies: !companyIds,
    companyIds: companyIds ?? [],
    reason: reason ?? null,
    userId: store.userId,
  });

async function openBlocks(page: Page, item: Item) {
  await page.goto('/gerencial/catalogo/produtos');
  const search = page.getByRole('searchbox', { name: 'Buscar produto' });
  await search.fill(item.name);
  await search.press('Enter');
  await page.getByRole('button', { name: `Mais ações de ${item.name}` }).press('Enter');
  await page.getByRole('menuitem', { name: 'Bloquear' }).press('Enter');
  return page.getByRole('dialog', { name: `Bloqueios: ${item.name}` });
}

test('bloquear a venda no catálogo, ver o motivo no PDV, liberar e vender', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const leite = await erp.product(store, 'AA Leite', { price: 5, stock: 10 });
  await erp.openRegister(store);
  await enter(page, store, '/gerencial/catalogo/produtos');

  // Tudo pelo teclado.
  let dialog = await openBlocks(page, leite);
  await dialog
    .getByRole('group', { name: 'Venda', exact: true })
    .getByRole('radio', { name: 'Bloqueado em todas as lojas' })
    .press('Space');
  await dialog
    .getByRole('textbox', { name: 'Motivo do bloqueio: Venda' })
    .fill('recolhimento do lote');
  await dialog.getByRole('button', { name: 'Salvar bloqueios' }).press('Enter');
  await expect(dialog).toBeHidden();
  await expect(
    page.getByRole('row').filter({ hasText: leite.name }).getByText('Venda bloqueada'),
  ).toBeVisible();

  await page
    .getByRole('combobox', { name: 'Bloqueio' })
    .selectOption({ label: 'Com entrada bloqueada' });
  await expect(page.getByText('Nenhum produto com esse filtro.')).toBeVisible();
  await page
    .getByRole('combobox', { name: 'Bloqueio' })
    .selectOption({ label: 'Com venda bloqueada' });
  await expect(page.getByRole('row').filter({ hasText: leite.name })).toBeVisible();

  const message = `A venda de '${leite.name}' está bloqueada nesta loja. Motivo: recolhimento do lote.`;
  await page.goto('/pdv');
  await expect(onShelf(page, leite)).toContainText('Venda bloqueada');
  await expect(onShelf(page, leite)).toHaveAttribute('aria-disabled', 'true');
  await onShelf(page, leite).press('Enter');
  await notice(page, message);
  await scan(page, leite.barcode);
  await notice(page, message);
  await expect(total(page)).toHaveText('R$ 0,00');

  dialog = await openBlocks(page, leite);
  await dialog
    .getByRole('group', { name: 'Venda', exact: true })
    .getByRole('radio', { name: 'Liberado' })
    .check();
  await dialog.getByRole('button', { name: 'Salvar bloqueios' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('Venda bloqueada', { exact: true })).toHaveCount(0);

  await page.goto('/pdv');
  await onShelf(page, leite).click();
  await expect(total(page)).toHaveText('R$ 5,00');
});

test('bloqueio com a venda aberta é recusado ao finalizar; sem o item a venda segue', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const leite = await erp.product(store, 'AA Iogurte', { price: 5, stock: 10 });
  const pao = await erp.product(store, 'AA Pao', { price: 8, stock: 10 });
  await erp.openRegister(store);
  await enter(page, store, '/pdv');

  await scan(page, leite.barcode);
  await scan(page, pao.barcode);
  await expect(total(page)).toHaveText('R$ 13,00');
  await block(erp, store, leite, 'Sale', undefined, 'recolhimento');

  await page.getByTestId('receber-Pix').click();
  const dialog = page.getByRole('dialog', { name: 'Receber em Pix' });
  await dialog.getByTestId('concluir').click();
  await notice(page, `A venda de '${leite.name}' está bloqueada nesta loja. Motivo: recolhimento.`);
  expect(await erp.stock(store, leite)).toBe(10);

  await dialog.getByRole('button', { name: 'Fechar janela' }).click();
  await expect(onShelf(page, leite)).toContainText('Venda bloqueada');
  await page
    .locator('app-ticket')
    .getByRole('button', { name: new RegExp(`^${leite.name}`) })
    .click();
  await page.getByRole('button', { name: `Remover ${leite.name}` }).click();
  await expect(total(page)).toHaveText('R$ 8,00');

  await page.getByTestId('receber-Pix').click();
  await dialog.getByTestId('concluir').click();
  await expect(page.getByRole('dialog', { name: 'Venda concluída' })).toBeVisible();
  expect(await erp.stock(store, pao)).toBe(9);
});

test('entrada bloqueada avisa e recusa compra, transferência e ajuste de entrada, mas aceita a saída', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const other = await erp.store();
  const arroz = await erp.product(store, 'AA Arroz', { price: 20, stock: 10 });
  const supplier = await erp.send('post', 'supplier', {
    name: `Fornecedor ${store.code}`,
    cnpj: cnpj(),
    phone: '11999998888',
    email: 'contato@exemplo.com',
  });
  await block(erp, store, arroz, 'StockEntry', [store.companyId], 'embalagem avariada');
  const message = `A entrada de '${arroz.name}' no estoque está bloqueada nesta loja. Motivo: embalagem avariada.`;
  await enter(page, store, '/gerencial/estoque/compras/nova');

  const pick = async (label: string) => {
    const field = page.getByRole('combobox', { name: label });
    await field.fill(arroz.name);
    await expect(page.getByRole('option', { name: arroz.name })).toContainText('Entrada bloqueada');
    await field.press('Enter');
  };

  await pick('Produto da compra');
  await notice(page, message);
  await expect(page.getByRole('button', { name: /^Registrar compra/ })).toBeDisabled();

  const refused = await request.post('/gerencial/api/purchase', {
    data: {
      companyId: store.companyId,
      supplierId: supplier.id,
      userId: store.userId,
      items: [{ productId: arroz.id, quantity: 1, unitPrice: 10 }],
    },
  });
  expect(refused.status()).toBe(409);
  expect(((await refused.json()) as { message: string }).message).toBe(message);

  await page.goto('/gerencial/estoque');
  await page.getByRole('button', { name: /Ajustar/ }).click();
  const dialog = page.getByRole('dialog');
  await pick('Produto do ajuste');
  await dialog.getByRole('textbox', { name: 'Motivo' }).fill('Perda');
  await dialog.getByTestId('ajuste-quantidade').fill('2');
  await notice(page, message);
  await expect(dialog.getByRole('button', { name: 'Salvar ajuste' })).toBeDisabled();
  await dialog.getByRole('radio', { name: 'Saída' }).check();
  await dialog.getByRole('button', { name: 'Salvar ajuste' }).click();
  await expect(dialog).toBeHidden();
  expect(await erp.stock(store, arroz)).toBe(8);

  // Transferir para a loja bloqueada é recusado.
  await page.goto('/gerencial/estoque/transferencias');
  await page.getByRole('button', { name: /Nova transferência/ }).click();
  await dialog.getByRole('combobox').first().selectOption({ label: other.companyName });
  await dialog.getByRole('combobox').nth(1).selectOption({ label: store.companyName });
  await dialog.getByRole('combobox', { name: 'Produto da transferência' }).fill(arroz.name);
  await page.getByRole('option', { name: arroz.name }).click();
  await notice(page, 'está bloqueada na loja de destino. Motivo: embalagem avariada.');
  await expect(dialog.getByRole('button', { name: 'Criar transferência' })).toBeDisabled();

  // Na outra loja a entrada continua liberada.
  await erp.send('post', 'stock/adjustments', {
    companyId: other.companyId,
    productId: arroz.id,
    userId: other.userId,
    quantity: 3,
    reason: 'Contagem',
  });
  expect(await erp.stock(other, arroz)).toBe(3);
});

test('bloqueio em uma loja não afeta a outra', async ({ page, erp }) => {
  const store = await erp.store();
  const other = await erp.store();
  const cafe = await erp.product(store, 'AA Cafe', { price: 12, stock: 10 });
  await erp.send('post', 'stock/adjustments', {
    companyId: other.companyId,
    productId: cafe.id,
    userId: other.userId,
    quantity: 5,
    reason: 'Contagem',
  });
  await erp.openRegister(other);
  await enter(page, other, '/gerencial/catalogo/produtos');

  const dialog = await openBlocks(page, cafe);
  const sale = dialog.getByRole('group', { name: 'Venda', exact: true });
  await sale.getByRole('radio', { name: 'Bloqueado em algumas lojas' }).check();
  await expect(dialog.getByRole('button', { name: 'Salvar bloqueios' })).toBeDisabled();
  await sale.getByRole('checkbox', { name: store.companyName }).check();
  await dialog.getByRole('button', { name: 'Salvar bloqueios' }).click();
  await expect(dialog).toBeHidden();
  await expect(
    page.getByRole('row').filter({ hasText: cafe.name }).getByText('Venda bloqueada em 1 loja'),
  ).toBeVisible();

  await page.goto('/pdv');
  await expect(onShelf(page, cafe)).not.toContainText('Venda bloqueada');
  await onShelf(page, cafe).click();
  await expect(total(page)).toHaveText('R$ 12,00');
});

/** CNPJ válido e diferente a cada execução. */
function cnpj(): string {
  const digits = String(Math.floor(Math.random() * 1e8)).padStart(8, '0') + '0001';
  const check = (base: string) => {
    let weight = base.length - 7;
    const sum = [...base].reduce((total, d) => {
      total += Number(d) * weight;
      weight = weight === 2 ? 9 : weight - 1;
      return total;
    }, 0);
    return sum % 11 < 2 ? 0 : 11 - (sum % 11);
  };
  const first = digits + check(digits);
  return first + check(first);
}
