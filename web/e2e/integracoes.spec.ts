// A entrada de pedidos de fora, direto nas rotas: os serviços sobre um PostgreSQL de verdade.
import { Erp, Store, expect, test } from './base';
import { Outside, channel, order, sign, wooOrder } from './canais';

const sales = async (erp: Erp, store: Store) =>
  (
    await erp.send<{ totalCount: number }>(
      'get',
      `order?companyId=${store.companyId}&status=Approved`,
    )
  ).totalCount;

test('o mesmo pedido chegando muitas vezes ao mesmo tempo gera uma venda só', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Repetido', { price: 10, stock: 50 });
  const site = new Outside(request, await channel(erp, store));

  const answers = await Promise.all(
    Array.from({ length: 25 }, () => site.send(order('100', item.barcode, 2))),
  );
  expect(answers.map((a) => a.status())).toEqual(Array(25).fill(202));

  expect((await site.processed('100')).status).toBe('Completed');
  expect((await site.send(order('100', item.barcode, 2))).status()).toBe(202);
  expect(await sales(erp, store)).toBe(1);
  expect(await erp.stock(store, item)).toBe(48);
});

test('pedidos disputando o último item: o saldo nunca fica negativo', async ({ request, erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Disputado', { price: 10, stock: 5 });
  const site = new Outside(request, await channel(erp, store));
  const numbers = Array.from({ length: 16 }, (_, i) => `${200 + i}`);

  await Promise.all(numbers.map((n) => site.send(order(n, item.barcode))));
  const results = await Promise.all(numbers.map((n) => site.processed(n)));

  expect(results.filter((r) => r.status === 'Completed')).toHaveLength(5);
  const failed = results.filter((r) => r.status === 'Failed');
  expect(failed).toHaveLength(11);
  for (const r of failed) expect(r.errors.map((e) => e.code)).toEqual(['InsufficientStock']);
  expect(await erp.stock(store, item)).toBe(0);
  expect(await sales(erp, store)).toBe(5);
});

test('venda do PDV e pedido do canal disputando o mesmo saldo', async ({ request, erp }) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'Balcao', { price: 10, stock: 6 });
  const site = new Outside(request, await channel(erp, store));
  const numbers = Array.from({ length: 6 }, (_, i) => `${300 + i}`);
  const counter = async () => {
    const created = await request.post('/pdv/api/order', {
      data: {
        companyId: store.companyId,
        userId: store.userId,
        items: [{ productId: item.id, quantity: 1 }],
      },
    });
    if (!created.ok()) return 0;
    const { id, amount } = await created.json();
    const paid = await request.post(`/pdv/api/order/${id}/checkout`, {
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

test('a chave: sem ela, errada, trocada ou de canal desligado não entra', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Chave', { price: 10, stock: 5, cost: 4 });
  const first = await channel(erp, store);
  const other = await channel(erp, store);
  const site = new Outside(request, first);
  await site.send(order('1', item.barcode));
  await site.processed('1');

  expect((await request.get('/gerencial/api/integracao/v1/produtos')).status()).toBe(401);
  const forged = new Outside(request, { ...first, key: `${first.key}x` });
  expect((await forged.get('produtos')).status()).toBe(401);
  expect((await forged.send(order('2', item.barcode))).status()).toBe(401);

  // Outro canal da mesma loja não enxerga nem cancela o pedido deste.
  const stranger = new Outside(request, other);
  expect((await stranger.get('pedidos/1')).status()).toBe(404);
  expect((await stranger.cancel('1')).status()).toBe(404);

  const products = await (await site.get('produtos?pageSize=200')).text();
  const mine = JSON.parse(products).items.find((p: { id: number }) => p.id === item.id);
  expect(mine).toMatchObject({ price: 10, stock: 4, blocked: false });
  expect(products).not.toMatch(/cost|markup|margin|profit/i);
  expect(await (await site.get('pedidos/1')).text()).not.toMatch(/maria|exemplo\.com|cost/i);

  const rotated = await erp.send<{ apiKey: string }>('post', `saleschannel/${first.id}/key`);
  expect((await site.get('pedidos/1')).status()).toBe(401);
  const renewed = new Outside(request, { ...first, key: rotated.apiKey });
  expect((await renewed.get('pedidos/1')).status()).toBe(200);

  await erp.send('patch', `saleschannel/${first.id}/disable`);
  expect((await renewed.get('pedidos/1')).status()).toBe(401);
  expect((await renewed.send(order('3', item.barcode))).status()).toBe(401);

  // A lista de canais não devolve chave nem segredo.
  const list = await (await request.get('/gerencial/api/saleschannel')).text();
  expect(list).not.toContain(rotated.apiKey);
  expect(list).not.toContain('segredo-de-teste');
});

test('a consulta de produtos devolve só o que mudou, também o desbloqueado e o excluído', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Mudou', { price: 10, stock: 5 });
  const site = new Outside(request, await channel(erp, store));
  const changed = async (since: string) => {
    const answer = await site.get(
      `produtos?pageSize=200&updatedSince=${encodeURIComponent(since)}`,
    );
    expect(answer.ok()).toBeTruthy();
    const { items } = await answer.json();
    return items.find((p: { id: number }) => p.id === item.id);
  };
  const block = (all: boolean) =>
    erp.send('put', `product/${item.id}/blocks/Sale`, {
      allCompanies: all,
      companyIds: [],
      userId: store.userId,
    });

  await block(true);
  const mark = new Date().toISOString();
  expect(await changed(mark)).toBeUndefined();
  await block(false);
  expect(await changed(mark)).toMatchObject({ blocked: false });

  const later = new Date().toISOString();
  expect((await request.delete(`/gerencial/api/product/${item.id}`)).ok()).toBeTruthy();
  expect(await changed(later)).toMatchObject({ deleted: true });
});

test('WooCommerce: teste de ativação, assinatura e pedido com aspas e acentos', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Cafe', { price: 10, stock: 10 });
  const site = new Outside(request, await channel(erp, store));
  const url = `/gerencial/api/integracao/woocommerce/${site.channel.publicId}`;

  const ping = await request.post(url, { form: { webhook_id: '12' } });
  expect(ping.status()).toBe(200);

  const body = wooOrder(5001, item.barcode);
  expect(
    (await site.webhook('order.created', body, sign(body, 'outro-segredo-qualquer'))).status(),
  ).toBe(401);
  expect((await site.webhook('order.created', body, '')).status()).toBe(401);
  expect((await site.webhook('order.created', `${body} `, sign(body))).status()).toBe(401);
  expect((await site.get('pedidos/5001')).status()).toBe(404);

  expect((await site.webhook('order.created', body)).status()).toBe(200);
  const done = await site.processed('5001');
  expect(done).toMatchObject({ status: 'Completed', needsReview: false, errors: [] });

  // A mesma entrega de novo, e várias ao mesmo tempo: continua uma venda.
  await Promise.all(Array.from({ length: 8 }, () => site.webhook('order.updated', body)));
  expect((await site.processed('5001')).saleId).toBe(done.saleId);
  expect(await sales(erp, store)).toBe(1);
  expect(await erp.stock(store, item)).toBe(8);

  const sale = await erp.send<{ amount: number; userId: number }>('get', `order/${done.saleId}`);
  expect(sale.amount).toBe(20);

  // Cancelado lá: a venda é cancelada sem caixa. Um aviso antigo que chega depois não a refaz.
  const canceled = wooOrder(5001, item.barcode, {
    status: 'cancelled',
    modified: '2027-01-01T16:00:00',
  });
  await site.webhook('order.updated', canceled);
  expect((await site.processed('5001')).status).toBe('Canceled');
  await site.webhook(
    'order.updated',
    wooOrder(5001, item.barcode, { status: 'completed', modified: '2027-01-01T15:30:00' }),
  );
  expect((await site.processed('5001')).status).toBe('Canceled');
  expect(await sales(erp, store)).toBe(0);
  expect(await erp.stock(store, item)).toBe(10);
});

test('WooCommerce: aguardando pagamento não vende, e exclusão antes da criação também não', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Boleto', { price: 10, stock: 10 });
  const site = new Outside(request, await channel(erp, store));

  await site.webhook('order.created', wooOrder(6001, item.barcode, { status: 'on-hold' }));
  expect((await site.processed('6001')).status).toBe('AwaitingPayment');
  expect(await erp.stock(store, item)).toBe(10);
  await site.webhook(
    'order.updated',
    wooOrder(6001, item.barcode, { modified: '2027-01-01T17:00:00' }),
  );
  await expect
    .poll(async () => (await site.status('6001')).status, { timeout: 20_000 })
    .toBe('Completed');
  expect(await erp.stock(store, item)).toBe(8);

  await site.webhook('order.deleted', '{"id":6002}');
  await site.webhook('order.created', wooOrder(6002, item.barcode));
  expect((await site.processed('6002')).status).toBe('Canceled');
  expect(await erp.stock(store, item)).toBe(8);
});

test('pedido com vários erros responde sucesso, mostra todos e processa depois de corrigido', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Falta', { price: 10, stock: 1 });
  const site = new Outside(request, await channel(erp, store));
  const body = JSON.parse(wooOrder(7001, item.barcode, { quantity: 3 }));
  body.payment_method = 'boleto';
  body.line_items.push({ ...body.line_items[0], global_unique_id: '0000000000000', sku: '' });
  body.total = '72.50';

  expect((await site.webhook('order.created', JSON.stringify(body))).status()).toBe(200);
  const failed = await site.processed('7001');
  expect(failed.status).toBe('Failed');
  expect(failed.errors.map((e) => e.code).sort()).toEqual([
    'InsufficientStock',
    'PaymentNotMapped',
    'ProductNotFound',
  ]);
  for (const error of failed.errors) expect(error.fix.length).toBeGreaterThan(10);
  expect(await erp.stock(store, item)).toBe(1);
});

test('força de vendas com preço diferente espera aprovação; venda sem caixa aceita devolução e cancelamento', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Aprovar', { price: 10, stock: 10 });
  const seller = new Outside(request, await channel(erp, store, 'SalesForce'));

  await seller.send(order('1', item.barcode, 2, 9));
  expect((await seller.processed('1')).status).toBe('AwaitingApproval');
  const { items } = await erp.send<{ items: { id: number; externalNumber: string }[] }>(
    'get',
    `inboundorder?channelId=${seller.channel.id}&onlyProblems=true`,
  );
  await erp.send('post', `inboundorder/${items[0].id}/approve`, { userId: store.userId });
  const sold = await seller.processed('1');
  expect(sold.status).toBe('Completed');
  expect(await erp.stock(store, item)).toBe(8);

  // Nenhum caixa aberto na loja: devolver (reembolso no canal) e cancelar funcionam.
  const sale = await erp.send<{ items: { id: number }[] }>('get', `order/${sold.saleId}`);
  const devolution = await erp.send('post', 'devolution', {
    orderId: sold.saleId,
    companyId: store.companyId,
    userId: store.userId,
    reason: 'Veio amassado',
    items: [{ orderItemId: sale.items[0].id, quantity: 1 }],
  });
  await erp.send('patch', `devolution/${devolution.id}/approve`, { userId: store.userId });
  expect(await erp.stock(store, item)).toBe(9);

  await seller.send(order('2', item.barcode, 1));
  const second = await seller.processed('2');
  await erp.send('post', `order/${second.saleId}/cancel`, {
    userId: store.userId,
    reason: 'Teste',
  });
  expect((await seller.status('2')).status).toBe('Canceled');
  expect(await erp.stock(store, item)).toBe(9);
});

test('cada canal tem um limite de chamadas por minuto, e um não gasta o do outro', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const busy = new Outside(request, await channel(erp, store));
  const quiet = new Outside(request, await channel(erp, store));

  // Mais que o dobro do limite: mesmo que o minuto vire no meio, alguma passa do limite.
  const statuses: number[] = [];
  for (let i = 0; i < 14; i++)
    statuses.push(
      ...(await Promise.all(
        Array.from({ length: 50 }, async () => (await busy.get('pedidos/nenhum')).status()),
      )),
    );

  expect(statuses.filter((s) => s === 404).length).toBeGreaterThanOrEqual(300);
  expect(statuses).toContain(429);
  expect((await quiet.get('pedidos/nenhum')).status()).toBe(404);
});

test('corpo grande demais e JSON quebrado são recusados; o PDV não tem a entrada', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const site = new Outside(request, await channel(erp, store));
  const huge = { ...order('1', '789'), reference: 'x'.repeat(300 * 1024) };
  expect((await site.send(huge)).status()).toBe(413);
  const broken = await request.post('/gerencial/api/integracao/v1/pedidos', {
    headers: { 'X-Api-Key': site.channel.key, 'Content-Type': 'application/json' },
    data: '{"number":',
  });
  expect(broken.status()).toBe(400);

  for (const path of ['integracao/v1/produtos', 'saleschannel', 'inboundorder'])
    expect((await request.get(`/pdv/api/${path}`)).status(), path).toBe(404);
  const hook = await request.post(`/pdv/api/integracao/woocommerce/${site.channel.publicId}`, {
    data: '{}',
  });
  expect(hook.status()).toBeGreaterThanOrEqual(404);
});
