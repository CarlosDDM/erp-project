import { Erp, Item, Store, expect, test } from '../../../tests/e2e/base';
import { Outside, channel, order } from '../../../tests/e2e/canais';
import { code, revenue } from '../../../tests/e2e/helpers/embalagens';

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
