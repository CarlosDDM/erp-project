import type { Locator, Page } from '@playwright/test';
import { PDV, Erp, Item, Store, enter, expect, test, toast } from './base';
import { Outside, channel, order } from './canais';

const field = (page: Page) => page.getByRole('combobox', { name: 'Produto', exact: true });
const total = (page: Page) => page.locator('app-ticket').getByTestId('total');
const scan = async (page: Page, text: string) => {
  await field(page).fill(text);
  await field(page).press('Enter');
};
const code = () => String(1e12 + Math.floor(Math.random() * 8e12));

/** Com PASTA_FOTOS, guarda a tela para revisão. */
const photo = async (target: Page | Locator, name: string) => {
  const folder = process.env['PASTA_FOTOS'];
  if (folder) await target.screenshot({ path: `${folder}/${name}.png` });
};

interface Sale {
  id: number;
  amount: number;
  items: {
    id: number;
    quantity: number;
    unitPrice: number;
    total: number;
    packagingId: number | null;
    packageUnits: number;
  }[];
}

const packaging = async (
  erp: Erp,
  item: Item,
  options: { name?: string; units?: number; price?: number | null } = {},
) => {
  const { name = 'Caixa com 12', units = 12, price = 100 } = options;
  const barcode = code();
  const { id } = await erp.send('post', `product/${item.id}/packagings`, {
    name,
    units,
    barcode,
    price,
  });
  return { id, barcode };
};

const revenue = async (erp: Erp, store: Store) => {
  const report = await erp.send<{ total: { revenue: number; quantity: number; netCost: number } }>(
    'get',
    `report/sales?companyId=${store.companyId}&groupBy=Product`,
  );
  return report.total;
};

test('cadastra a caixa, vende caixa e unidade no PDV e devolve em partes sem perder centavo', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const beer = await erp.product(store, 'Suco', { price: 10, stock: 60, cost: 5 });
  const boxCode = code();

  await enter(page, store, `/catalogo/produtos/${beer.id}`);
  const panel = page.locator('app-product-packaging');
  await expect(panel.getByRole('button', { name: 'Adicionar caixa ou fardo' })).toBeVisible();
  await photo(page, '1-cadastro-sem-embalagem');
  await panel.getByRole('button', { name: 'Adicionar caixa ou fardo' }).click();
  const dialog = page.getByRole('dialog', { name: 'Nova caixa ou fardo' });
  await dialog.getByLabel('Nome').fill('Caixa com 12');
  await dialog.getByTestId('unidades').fill('12');
  await dialog.getByLabel('Código de barras').fill(boxCode);
  await dialog.getByTestId('preco-embalagem').fill('10000');
  await photo(page, '2-cadastro-nova-embalagem');
  await dialog.getByRole('button', { name: 'Salvar' }).click();
  await toast(page, 'Embalagem salva.');
  await expect(panel).toContainText('12 unidades, R$ 100,00 (preço próprio)');
  await photo(page, '3-cadastro-com-embalagem');

  await page.goto(`${PDV}/`);
  await expect(field(page)).toBeFocused();
  await scan(page, boxCode);
  await expect(total(page)).toHaveText('R$ 100,00');
  await scan(page, beer.barcode);
  await expect(total(page)).toHaveText('R$ 110,00');
  await expect(page.getByTestId('itens')).toHaveText('2');
  await scan(page, boxCode);
  await expect(total(page)).toHaveText('R$ 210,00');
  await expect(page.locator('app-ticket')).toContainText('2 x R$ 100,00 (24 un.)');

  // Tocando no produto, o operador escolhe entre a unidade e a caixa.
  await page
    .locator('app-shelf')
    .getByRole('button', { name: new RegExp(beer.name) })
    .click();
  const choose = page.getByRole('dialog', { name: beer.name });
  await expect(choose.getByRole('button', { name: /Caixa com 12/ })).toBeVisible();
  await photo(page, '4-pdv-escolher');
  await choose.getByRole('button', { name: /Unidade/ }).click();
  await expect(total(page)).toHaveText('R$ 220,00');
  await photo(page, '5-pdv-caixa-e-unidade');

  // Alterar a linha da caixa conta caixas, e a da unidade continua como estava.
  await page.getByRole('button', { name: new RegExp(`^${beer.name}, Caixa`) }).click();
  await page.getByRole('button', { name: `Alterar ${beer.name}, Caixa com 12` }).click();
  await page.getByRole('button', { name: 'Diminuir' }).click();
  await page.getByRole('button', { name: 'Salvar item' }).click();
  await expect(total(page)).toHaveText('R$ 120,00');

  await page.keyboard.press('F4');
  await page.getByTestId('valor-pago').press('Enter');
  const done = page.getByRole('dialog', { name: 'Venda concluída' });
  await expect(done).toContainText(`${beer.name}, Caixa com 12`);
  await expect(done).toContainText('1 x R$ 100,00');
  await photo(page, '6-pdv-cupom');
  expect(await erp.stock(store, beer)).toBe(46);
  expect(await revenue(erp, store)).toMatchObject({ revenue: 120, quantity: 14, netCost: 70 });

  const saleId = Number((await done.locator('.print').innerText()).match(/Venda (\d+)/)![1]);
  const sale = await erp.send<Sale>('get', `order/${saleId}`);
  const box = sale.items.find((i) => i.packagingId !== null)!;
  expect(box).toMatchObject({ quantity: 12, unitPrice: 100, total: 100, packageUnits: 12 });

  // Devolve 5 pela tela e 7 pela API: 41,67 + 58,33 = 100,00.
  await page.goto(`/vendas?venda=${saleId}`);
  const detail = page.getByRole('dialog', { name: `Venda ${saleId}` });
  await detail.getByRole('button', { name: 'Devolver itens' }).click();
  await detail.getByLabel(`Quantidade de ${beer.name}, Caixa com 12`).fill('5');
  await detail.getByRole('button', { name: 'Registrar devolução' }).click();
  await detail.getByRole('button', { name: 'Aprovar e reembolsar R$ 41,67' }).click();
  await toast(page, 'Devolução aprovada e reembolsada.');
  await photo(page, '7-devolucao-parcial');

  const second = await erp.send<{ id: number; items: { refundAmount: number }[] }>(
    'post',
    'devolution',
    {
      orderId: saleId,
      companyId: store.companyId,
      userId: store.userId,
      items: [{ orderItemId: box.id, quantity: 7 }],
    },
  );
  expect(second.items[0].refundAmount).toBe(58.33);
  await erp.send('patch', `devolution/${second.id}/approve`, {
    userId: store.userId,
    refundMethod: 'Cash',
  });
  expect(await revenue(erp, store)).toMatchObject({ revenue: 20, quantity: 2, netCost: 10 });
  expect(await erp.stock(store, beer)).toBe(58);

  // A embalagem vendida não some do histórico: é desativada, e o código dela fica livre.
  await page.goto(`/catalogo/produtos/${beer.id}`);
  await panel.getByRole('button', { name: 'Remover Caixa com 12' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Remover embalagem' }).click();
  await expect(panel).toContainText('Desativada');
  await erp.send('post', 'product', {
    name: `Outro ${store.code}`,
    type: 'Unit',
    barcode: boxCode,
  });
  expect((await erp.send<Sale>('get', `order/${saleId}`)).items).toHaveLength(2);
});

test('produto vendido de 6 em 6: bipar soma 6, e o pagamento recusa o que não fecha', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Iogurte', { price: 3, stock: 40 });

  await enter(page, store, `/catalogo/produtos/${item.id}`);
  await page.getByRole('button', { name: 'Vender em múltiplos' }).click();
  await page.getByTestId('multiplo').fill('6');
  await page.getByRole('dialog').getByRole('button', { name: 'Salvar' }).click();
  await expect(page.locator('app-product-packaging')).toContainText('Vendido de 6 em 6');

  await page.goto(`${PDV}/`);
  await scan(page, item.barcode);
  await expect(total(page)).toHaveText('R$ 18,00');
  await toast(page, /vendido de 6 em 6: entraram 6/);

  await page.getByRole('button', { name: `Alterar ${item.name}` }).click();
  await page.getByTestId('quantidade').fill('8');
  await page.getByRole('button', { name: 'Salvar item' }).click();
  await expect(page.locator('app-ticket')).toContainText('Vendido de 6 em 6: faltam 4');
  await photo(page, '8-pdv-multiplo');
  await page.getByTestId('receber-Pix').click();
  const pix = page.getByRole('dialog', { name: 'Receber em Pix' });
  await pix.getByTestId('concluir').click();
  await toast(page, /vendido de 6 em 6: a venda tem 8, faltam 4/);
  expect(await erp.stock(store, item)).toBe(40);

  // Reduzir ou retirar nunca trava.
  await pix.getByRole('button', { name: 'Fechar janela' }).click();
  await page.getByRole('button', { name: `Remover ${item.name}` }).click();
  await expect(total(page)).toHaveText('R$ 0,00');
});

test('o código de barras não se repete entre produtos e embalagens, nem ao mesmo tempo', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const owner = await erp.product(store, 'Dono');

  for (let round = 0; round < 6; round++) {
    const barcode = code();
    const answers = await Promise.all([
      request.post('/api/product', {
        data: { name: `Novo ${round} ${store.code}`, type: 'Unit', barcode },
      }),
      request.post(`/api/product/${owner.id}/packagings`, {
        data: { name: `Caixa ${round}`, units: 6, barcode },
      }),
      request.post(`/api/product/${owner.id}/packagings`, {
        data: { name: `Fardo ${round}`, units: 12, barcode },
      }),
    ]);
    const statuses = answers.map((a) => a.status());
    expect(
      statuses.filter((s) => s === 201),
      `${statuses}`,
    ).toHaveLength(1);
    expect(statuses.filter((s) => s >= 500)).toEqual([]);
  }

  // O código da embalagem acha o produto, e diz qual embalagem.
  const box = await packaging(erp, owner, { price: null });
  const found = await erp.send<{ id: number; scannedPackagingId: number }>(
    'get',
    `product/barcode/${box.barcode}?companyId=${store.companyId}`,
  );
  expect(found).toMatchObject({ id: owner.id, scannedPackagingId: box.id });
  const listed = await erp.send<{ totalCount: number }>('get', `product?search=${box.barcode}`);
  expect(listed.totalCount).toBe(1);

  // E a criação de um produto com ele é recusada.
  const taken = await request.post('/api/product', {
    data: { name: `Repetido ${store.code}`, type: 'Unit', barcode: box.barcode },
  });
  expect(taken.ok()).toBeFalsy();
});

test('preço da caixa por loja, e o canal vende a caixa pelo código dela', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const other = await erp.store();
  const item = await erp.product(store, 'Agua', { price: 2, stock: 30 });
  const box = await packaging(erp, item, { name: 'Fardo com 6', units: 6, price: null });
  const price = async (s: Store) =>
    (
      await erp.send<{ packagings: { price: number }[] }>(
        'get',
        `product/${item.id}?companyId=${s.companyId}`,
      )
    ).packagings[0].price;

  expect(await price(store)).toBe(12);
  await erp.send('put', `product/${item.id}/packagings/${box.id}/price`, {
    price: 11,
    companyId: store.companyId,
  });
  expect(await price(store)).toBe(11);
  expect(await price(other)).toBe(12);

  const site = new Outside(request, await channel(erp, store));
  await site.send(order('900', box.barcode, 2, 11));
  const result = await site.processed('900');
  expect(result).toMatchObject({ status: 'Completed', warnings: [] });
  expect(await erp.stock(store, item)).toBe(18);
  expect(await revenue(erp, store)).toMatchObject({ revenue: 22, quantity: 12 });

  const catalog = (await (await site.get('produtos?pageSize=200')).json()) as {
    items: { id: number; packagings: unknown[] }[];
    totalPages: number;
  };
  expect(catalog.items.length).toBeGreaterThan(0);

  await erp.send('put', `product/${item.id}/sale-multiple`, { multiple: 6 });
  await site.send(order('901', item.barcode, 4, 2));
  const refused = await site.processed('901');
  expect(refused.errors.map((e) => e.code)).toEqual(['QuantityNotMultiple']);
});
