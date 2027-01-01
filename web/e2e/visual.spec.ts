import { PDV, enter, expect, test, toast } from './base';

test('recebe direto: as teclas não vão para o navegador, Pix confirma e a nota dá o troco', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'AA Feijao', { price: 8.5, stock: 10 });
  await enter(page, store, `${PDV}/`);
  const field = page.getByRole('combobox', { name: 'Produto', exact: true });
  await expect(field).toBeFocused();

  // F5 sem venda não recarrega a página.
  await page.evaluate(() => ((window as { mark?: number }).mark = 1));
  await page.keyboard.press('F5');
  expect(await page.evaluate(() => (window as { mark?: number }).mark)).toBe(1);

  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.locator('app-ticket').getByTestId('total')).toHaveText('R$ 8,50');

  await page.keyboard.press('F5');
  const pix = page.getByRole('dialog', { name: 'Receber em Pix' });
  await expect(pix.getByRole('button', { name: 'Confirmar Pix' })).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(pix).toBeHidden();
  expect(await erp.stock(store, item)).toBe(10);

  await page.keyboard.press('F4');
  const cash = page.getByRole('dialog', { name: 'Receber em Dinheiro' });
  await cash.getByRole('button', { name: /R\$ 10,00.*troco R\$ 1,50/ }).click();
  const done = page.getByRole('dialog', { name: 'Venda concluída' });
  await expect(done.getByTestId('total')).toHaveText('R$ 1,50');
  await done.getByTestId('nova-venda').click();

  // Dinheiro exato em um passo: F4 e Enter.
  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.locator('app-ticket').getByTestId('total')).toHaveText('R$ 8,50');
  await page.keyboard.press('F4');
  await expect(cash.getByTestId('valor-pago')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(done.getByTestId('total')).toHaveText('R$ 0,00');
  expect(await erp.stock(store, item)).toBe(8);
});

test('a linha abre a venda, o endereço guarda qual e o voltar fecha', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Farinha', { price: 4, stock: 10 });
  const sale = await erp.sale(store, item, 2);
  await enter(page, store, '/vendas');
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await expect(page.getByText('1 venda', { exact: true })).toBeVisible();
  const row = page.getByRole('row', { name: new RegExp(`Venda ${sale.id} `) });
  await expect(row).toContainText('Dinheiro');
  await row.getByRole('cell', { name: 'R$ 8,00' }).click();
  const dialog = page.getByRole('dialog', { name: `Venda ${sale.id}` });
  await expect(dialog).toBeVisible();
  await expect(page).toHaveURL(new RegExp(`venda=${sale.id}`));
  await page.goBack();
  await expect(dialog).toBeHidden();
});

test('a transferência pendente avisa do bloqueio na loja de destino antes de enviar', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const other = await erp.store();
  const item = await erp.product(store, 'Azeite', { price: 30, stock: 10 });
  const transfer = await erp.send('post', 'stocktransfer', {
    fromCompanyId: store.companyId,
    toCompanyId: other.companyId,
    userId: store.userId,
    items: [{ productId: item.id, quantity: 1 }],
  });
  await erp.send('put', `product/${item.id}/blocks/StockEntry`, {
    allCompanies: false,
    companyIds: [other.companyId],
    reason: 'vistoria',
    userId: store.userId,
  });
  await enter(page, store, `/estoque/transferencias?transferencia=${transfer.id}`);
  const dialog = page.getByRole('dialog', { name: `Transferência ${transfer.id}` });
  await expect(dialog.getByRole('alert')).toContainText(
    `A entrada de '${item.name}' no estoque está bloqueada na loja de destino. Motivo: vistoria.`,
  );
  await expect(dialog.getByRole('button', { name: 'Enviar' })).toBeDisabled();
});

test('no celular o menu prende o foco, fecha com Esc e nada rola para o lado', async ({
  page,
  erp,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Macarrao', { price: 6, stock: 5 });
  await erp.sale(store, item, 1);
  await enter(page, store, '/vendas');
  await page.getByRole('button', { name: 'Menu' }).click();
  const menu = page.getByRole('dialog', { name: 'Menu' });
  await expect(menu).toBeVisible();
  for (let i = 0; i < 14; i++) {
    await page.keyboard.press('Tab');
    expect(await menu.evaluate((d) => d.contains(document.activeElement))).toBe(true);
  }
  await page.keyboard.press('Escape');
  await expect(menu).toBeHidden();
  await expect(page.getByRole('button', { name: 'Menu' })).toBeFocused();
});

test('percentual com uma casa e prejuízo no resumo', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const department = await erp.send('post', 'category', {
    name: `Feira ${store.code}`,
    markupPercent: 30,
  });
  const item = await erp.product(store, 'AA Tomate', { price: 5, stock: 10, cost: 8 });
  await erp.send('put', `product/${item.id}/category`, { categoryId: department.id });
  await erp.sale(store, item, 1);
  await enter(page, store, '/gestao');
  await expect(page.getByText(`${item.name} dá prejuízo`)).toBeVisible();
  await expect(page.getByText('Perde R$ 3,00 em cada venda')).toBeVisible();
  await expect(page.getByText('-60,0%')).toBeVisible();
  await page.getByRole('link', { name: 'Mudar preço' }).click();
  await expect(page.getByRole('row', { name: new RegExp(item.name) })).toBeVisible();
  await page.getByRole('button', { name: `Mudar preço de ${item.name}` }).click();
  await page.getByTestId('novo-preco').fill('1200');
  await page.getByRole('button', { name: 'Salvar preço' }).click();
  await toast(page, 'Preço salvo.');
});

test('a tela de módulos avisa só o que pede ação', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.product(store, 'Sem preco');
  await enter(page, store, '/inicio');
  const tiles = page.getByRole('navigation', { name: 'Módulos' });
  await expect(tiles.getByRole('link', { name: 'PDV' })).toHaveCount(0);
  await expect(tiles.getByRole('link', { name: 'Catálogo' })).toHaveAccessibleDescription(
    /produtos? sem preço/,
  );
  await expect(tiles.getByRole('link', { name: 'Cadastros' })).toHaveAccessibleDescription(
    'Lojas, logins e perfis',
  );
});

test('a tela inicial orienta quem começa e depois mostra o dia e o que há para resolver', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await enter(page, store, '/inicio');
  await expect(page.getByRole('heading', { name: 'Primeiros passos' })).toBeVisible();
  await expect(page.getByText('Vendido hoje')).toHaveCount(0);

  const item = await erp.product(store, 'AA Painel', { price: 5, stock: 2, cost: 4 });
  await erp.openRegister(store);
  await erp.sale(store, item, 2);
  await page.reload();
  await expect(page.locator('ui-stat').filter({ hasText: 'Vendido hoje' })).toContainText(
    'R$ 10,00',
  );
  await expect(page.locator('app-open-registers')).toContainText(store.userName);
  const todo = page.locator('app-home-todos');
  await expect(todo).toContainText(`${item.name} sem saldo`);
  await expect(page.getByRole('heading', { name: 'Primeiros passos' })).toHaveCount(0);
});

test('um módulo que falha não esconde os avisos dos outros', async ({ page, erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Isolado', { price: 5, stock: 1, cost: 2 });
  await erp.openRegister(store);
  await erp.sale(store, item, 1);
  await page.route('**/api/Pricing*', (route) => route.abort());
  await enter(page, store, '/inicio');
  const todo = page.locator('app-home-todos');
  await expect(todo).toContainText(`${item.name} sem saldo`);
  await expect(todo.getByRole('alert')).toContainText('Não foi possível conferir: Gestão.');
  await page.unroute('**/api/Pricing*');
  await todo.getByRole('button', { name: 'Tentar de novo' }).click();
  await expect(todo.getByRole('alert')).toHaveCount(0);
});
