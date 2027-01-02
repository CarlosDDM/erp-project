import { PDV, expect, test } from './base';
import { Outside, channel, order } from './canais';
import { sales } from './helpers/integracoes';

test('venda do PDV e pedido do canal disputando o mesmo saldo', async ({ request, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Balcao', { price: 10, stock: 6 });
  const site = new Outside(request, await channel(erp, store));
  const numbers = Array.from({ length: 6 }, (_, i) => `${300 + i}`);
  const counter = async () => {
    const created = await request.post(`${PDV}/api/order`, {
      data: {
        companyId: store.companyId,
        userId: store.userId,
        items: [{ productId: item.id, quantity: 1 }],
      },
    });
    if (!created.ok()) return 0;
    const { id, amount } = await created.json();
    const paid = await request.post(`${PDV}/api/order/${id}/checkout`, {
      data: { payments: [{ method: 'Cash', amount }] },
    });
    return paid.ok() ? 1 : 0;
  };

  const [sold] = await Promise.all([
    Promise.all(Array.from({ length: 4 }, counter)),
    Promise.all(numbers.map((n) => site.send(order(n, item.barcode)))),
  ]);
  const results = await Promise.all(numbers.map((n) => site.processed(n)));

  const atCounter = sold.reduce<number>((a, b) => a + b, 0);
  const online = results.filter((r) => r.status === 'Completed').length;
  expect(await erp.stock(store, item)).toBe(6 - atCounter - online);
  expect(atCounter + online).toBeLessThanOrEqual(6);
  expect(await sales(erp, store)).toBe(atCounter + online);
});

test('corpo grande demais e JSON quebrado são recusados; o PDV não tem a entrada', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const site = new Outside(request, await channel(erp, store));
  const huge = { ...order('1', '789'), reference: 'x'.repeat(300 * 1024) };
  expect((await site.send(huge)).status()).toBe(413);
  const broken = await request.post('/api/integracao/v1/pedidos', {
    headers: { 'X-Api-Key': site.channel.key, 'Content-Type': 'application/json' },
    data: '{"number":',
  });
  expect(broken.status()).toBe(400);

  for (const path of ['integracao/v1/produtos', 'saleschannel', 'inboundorder'])
    expect((await request.get(`${PDV}/api/${path}`)).status(), path).toBe(404);
  const hook = await request.post(`${PDV}/api/integracao/woocommerce/${site.channel.publicId}`, {
    data: '{}',
  });
  expect(hook.status()).toBeGreaterThanOrEqual(404);
});
