import type { APIResponse } from '@playwright/test';
import { CONFERENCIA, PDV, enter, expect, test } from './base';

test('cada serviço só responde às suas rotas', async ({ request }) => {
  const onlyManagement = [
    'company',
    'user',
    'role',
    'pricing',
    'report/sales',
    'report/inventory/csv',
    'stock',
    'purchase',
    'receipt',
    'counting',
    'supplier',
    'stocktransfer',
    'cashsession',
    'cashsession/1',
    'product/1',
    'options',
  ];
  for (const path of onlyManagement) {
    const answer = await request.get(`${PDV}/api/${path}`);
    expect(answer.status(), `PDV: ${path}`).toBe(404);
    expect(((await answer.json()) as { message: string }).message).toBe('Endereço não encontrado.');
  }
  for (const path of ['company', 'user', 'role', 'product', 'category', 'sellingprice'])
    expect((await request.post(`${PDV}/api/${path}`, { data: {} })).status(), path).toBe(404);

  const onlyRegister = [
    'order',
    'order/1/items',
    'order/1/checkout',
    'cashsession/open',
    'cashsession/1/supply',
    'cashsession/1/withdrawal',
    'cashsession/1/close',
    'cashsession/supply',
    'cashsession/withdrawal',
  ];
  for (const path of onlyRegister)
    expect((await request.post(`/api/${path}`, { data: {} })).status(), path).toBe(404);
  expect((await request.get('/api/entry')).status()).toBe(404);
  expect((await request.post('/api/counting/1/reads', { data: {} })).status()).toBe(404);
  expect((await request.post('/api/purchase', { data: {} })).ok()).toBe(false);

  // A Conferência não vende, não cadastra, não mexe em nota nem mostra preço.
  for (const path of [
    ...onlyManagement.filter((p) => p !== 'counting'),
    'product',
    'product/barcode/1',
    'order',
    'devolution',
    'category',
    'sellingprice',
    'purchase/1',
    'receipt/1',
  ])
    expect((await request.get(`${CONFERENCIA}/api/${path}`)).status(), path).toBe(404);
  for (const path of [
    ...onlyRegister,
    'devolution',
    'order/1/cancel',
    'stock/adjustments',
    'receipt',
  ])
    expect((await request.post(`${CONFERENCIA}/api/${path}`, { data: {} })).status(), path).toBe(
      404,
    );
});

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

test('recarregar um endereço interno abre a tela, e endereço de API errado é 404', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  await enter(page, store, '/gestao/precos');
  await expect(page.getByRole('heading', { name: 'Preços', level: 1 })).toBeVisible();
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Preços', level: 1 })).toBeVisible();
  await page.goto(`${PDV}/fechar`);
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Fechar o caixa' })).toBeVisible();
  for (const service of [PDV, '']) {
    expect((await page.request.get(`${service}/api/nao-existe`)).status()).toBe(404);
    expect((await page.request.get(`${service}/api/status`)).status()).toBe(200);
  }
});

test('vendas no PDV e ajustes no Gerencial ao mesmo tempo no mesmo saldo', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Disputado', { price: 5, stock: 100, cost: 2 });
  const canceled = await erp.sale(store, item, 4); // saldo 96

  const orders: { id: number; amount: number }[] = [];
  for (let i = 0; i < 8; i++)
    orders.push(
      await erp.send('post', 'order', {
        companyId: store.companyId,
        userId: store.userId,
        items: [{ productId: item.id, quantity: 2 }],
      }),
    );

  // Gravações no mesmo saldo podem se recusar com "tente novamente"; nenhuma pode se perder nem valer duas.
  const untilSaved = async (send: () => Promise<APIResponse>) => {
    for (let attempt = 1; ; attempt++) {
      const answer = await send();
      if (answer.status() !== 409 || attempt === 30) {
        expect(answer.status(), await answer.text()).toBeLessThan(300);
        return;
      }
    }
  };

  await Promise.all([
    ...orders.map((o) =>
      untilSaved(() =>
        request.post(`${PDV}/api/order/${o.id}/checkout`, {
          data: { payments: [{ method: 'Cash', amount: o.amount }] },
        }),
      ),
    ),
    ...Array.from({ length: 8 }, () =>
      untilSaved(() =>
        request.post('/api/stock/adjustments', {
          data: {
            companyId: store.companyId,
            productId: item.id,
            userId: store.userId,
            quantity: 1,
            reason: 'Contagem',
          },
        }),
      ),
    ),
    untilSaved(() =>
      request.post(`/api/order/${canceled.id}/cancel`, {
        data: { userId: store.userId, reason: 'Teste' },
      }),
    ),
  ]);

  // 96 - 8 vendas de 2 + 8 ajustes de 1 + 4 da venda cancelada.
  expect(await erp.stock(store, item)).toBe(92);
});
