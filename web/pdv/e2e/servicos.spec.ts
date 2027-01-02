import { PDV, expect, test } from '../../../tests/e2e/base';

test('o PDV não recebe custo, markup nem dados de cadastro', async ({ request, erp }) => {
  const store = await erp.store();
  const department = await erp.send('post', 'category', {
    name: `Sigilo ${store.code}`,
    markupPercent: 30,
  });
  const item = await erp.product(store, 'Segredo', { price: 10, stock: 5, cost: 4 });
  await erp.send('put', `product/${item.id}/category`, { categoryId: department.id });

  const read = async (path: string) => JSON.stringify(await (await request.get(path)).json());
  const pdv = [
    await read(`${PDV}/api/product?companyId=${store.companyId}&search=${item.barcode}`),
    await read(`${PDV}/api/product/barcode/${item.barcode}?companyId=${store.companyId}`),
    await read(`${PDV}/api/category`),
    await read(`${PDV}/api/entry`),
  ];
  expect(pdv[0]).toContain('"price":10');
  for (const text of pdv)
    expect(text).not.toMatch(/cost|markup|margin|profit|stockQuantity|createdAt|login|cnpj/i);
});
