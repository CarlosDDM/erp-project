import type { APIRequestContext } from '@playwright/test';
import type { Client } from 'pg';
import { CONFERENCIA, PDV, enter, expect, test, toast } from './base';
import { Outside, channel, database, order, sign, wooOrder } from './canais';

// Estes testes param um serviço de verdade, então rodam um de cada vez.
// O serviço religado compila as consultas de novo na primeira chamada.
test.describe.configure({ mode: 'serial', timeout: 90_000 });

test.afterEach(async ({ request }) => {
  await service(request, 'pdv', 'iniciar');
  await service(request, 'gerencial', 'iniciar');
  await service(request, 'conferencia', 'iniciar');
});

const service = (
  request: APIRequestContext,
  name: 'pdv' | 'gerencial' | 'conferencia',
  action: string,
) => request.post(`/__teste/${name}/${action}`);

/** Quantas transações do banco estão esperando uma trava: prova que o processamento parou no meio da gravação. */
const blocked = async (db: Client) =>
  Number(
    (await db.query(`select count(*) from pg_stat_activity where wait_event_type = 'Lock'`)).rows[0]
      .count,
  );

const count = async (db: Client, sql: string, id: number) =>
  Number((await db.query(sql, [id])).rows[0].count);

const completed = `select count(*) from "InboundOrders" where "ChannelId" = $1 and "Status" = 'Completed'`;

const sold = `select count(*) from "Orders" where "ChannelId" = $1`;

const movements = `select count(*) from "StockMovements" m join "Orders" o on o."Id" = m."OrderId" where o."ChannelId" = $1`;

test('com o Gerencial parado o PDV abre, entra e conclui uma venda', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Autonomo', { price: 7, stock: 5 });
  await service(request, 'gerencial', 'parar');
  expect((await request.get('/inicio')).status()).toBe(503);

  await page.goto(`${PDV}/`);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await page.getByRole('button', { name: 'Entrar' }).click();
  // Sem opção ligada, o PDV vai direto para a venda: o caixa abre sozinho.
  const field = page.getByRole('combobox', { name: 'Produto', exact: true });
  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.locator('app-ticket').getByTestId('total')).toHaveText('R$ 7,00');
  await page.getByTestId('receber-Pix').click();
  await page.getByTestId('concluir').click();
  await expect(page.getByRole('dialog', { name: 'Venda concluída' })).toBeVisible();
  await page.getByTestId('nova-venda').click();
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();

  // Sair do PDV fica no próprio PDV: nada ali depende do Gerencial.
  await page.getByRole('button', { name: 'Sair do PDV' }).click();
  await expect(page).toHaveURL(`${PDV}/entrar`);
  await expect(page.getByLabel('Loja')).toBeVisible();

  await service(request, 'gerencial', 'iniciar');
  expect(await erp.stock(store, item)).toBe(4);
});

test('com o PDV parado o Gerencial funciona, e o PDV volta sozinho', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Retaguarda', { price: 3 });
  await service(request, 'pdv', 'parar');
  expect((await request.get(`${PDV}/`)).status()).toBe(503);

  await enter(page, store, '/inicio');
  await page.getByRole('link', { name: 'Estoque', exact: true }).click();
  await page.getByRole('button', { name: 'Ajustar estoque' }).click();
  await page.getByRole('combobox', { name: 'Produto do ajuste' }).fill(item.name);
  await page.getByRole('option', { name: item.name }).click();
  await page.getByTestId('ajuste-quantidade').fill('6');
  await page.getByLabel('Motivo').fill('Contagem inicial');
  await page.getByRole('button', { name: 'Salvar ajuste' }).click();
  await toast(page, /[Ee]stoque/);
  expect(await erp.stock(store, item)).toBe(6);

  await service(request, 'pdv', 'iniciar');
  await page.goto(`${PDV}/`);
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
});

test('com o Gerencial parado a Conferência entra, conta e finaliza', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Contado', { price: 5 });
  const supplier = await erp.supplier(`Sozinha ${store.code}`);
  const receipt = await erp.receipt(store, supplier.id, [
    { productId: item.id, quantity: 2, unitPrice: 1 },
  ]);
  await erp.act(store, receipt, 'send');
  await service(request, 'gerencial', 'parar');
  expect((await request.get('/inicio')).status()).toBe(503);

  await page.goto(`${CONFERENCIA}/`);
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await page.getByRole('button', { name: 'Entrar' }).click();
  await page.getByRole('link', { name: new RegExp(`Sozinha ${store.code}`) }).click();
  const field = page.getByLabel('Código ou nome do produto');
  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.getByTestId('contado')).toHaveText('1');
  await page.getByRole('button', { name: 'Somar um' }).click();
  await expect(page.getByTestId('contado')).toHaveText('2');
  await page.getByRole('button', { name: 'Finalizar contagem' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Finalizar contagem' }).click();
  await toast(page, 'Contagem finalizada.');

  await service(request, 'gerencial', 'iniciar');
  expect((await erp.send<{ status: string }>('get', `receipt/${receipt.id}`)).status).toBe(
    'Counted',
  );
});

test('com a Conferência parada o Gerencial dá entrada e o PDV segue', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Direto', { price: 5 });
  const supplier = await erp.supplier(`Direta ${store.code}`);
  await erp.withoutCount(store);
  await service(request, 'conferencia', 'parar');
  expect((await request.get(`${CONFERENCIA}/`)).status()).toBe(503);

  const receipt = await erp.receipt(store, supplier.id, [
    { productId: item.id, quantity: 3, unitPrice: 2 },
  ]);
  await erp.act(store, receipt, 'complete');
  await enter(page, store, `${PDV}/`);
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
  expect(await erp.stock(store, item)).toBe(3);

  await service(request, 'conferencia', 'iniciar');
  await page.goto(`${CONFERENCIA}/`);
  await expect(page.getByRole('heading', { name: 'Notas para conferir' })).toBeVisible();
});

test('matar o Gerencial no meio do processamento não perde pedido nem vende duas vezes', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Queda', { price: 10, stock: 100 });
  const site = new Outside(request, await channel(erp, store));
  const id = site.channel.id;
  const numbers = Array.from({ length: 30 }, (_, i) => `${i + 1}`);
  const db = await database(request);

  try {
    // Com o saldo travado, o processamento fica parado no meio da gravação da primeira venda.
    await db.query('begin');
    await db.query('select * from "Stocks" where "ProductId" = $1 for update', [item.id]);
    await site.send(order('1', item.barcode));
    await expect.poll(() => blocked(db), { timeout: 20_000 }).toBeGreaterThan(0);
    await Promise.all(numbers.slice(1).map((n) => site.send(order(n, item.barcode))));

    await service(request, 'gerencial', 'parar');
    await db.query('rollback');

    // Nada fica pela metade: cada venda gravada tem o pedido concluído e o estoque baixado, e o resto espera.
    await expect.poll(() => blocked(db)).toBe(0);
    const before = await count(db, sold, id);
    expect(before).toBeLessThanOrEqual(1);
    expect(await count(db, completed, id)).toBe(before);
    expect(await count(db, movements, id)).toBe(before);

    // Só o PDV no ar: ele não processa pedidos.
    await new Promise((done) => setTimeout(done, 7_000));
    expect(await count(db, sold, id)).toBe(before);

    await service(request, 'gerencial', 'iniciar');
    // As chaves de proteção ficam em disco: o segredo do webhook continua legível depois do reinício.
    const known = wooOrder(1, item.barcode, { status: 'on-hold' });
    expect(
      (await site.webhook('order.updated', known, sign(known, 'outro-segredo-qualquer'))).status(),
    ).toBe(401);
    const ping = await site.webhook('product.updated', known);
    expect(ping.status()).toBe(200);
    await expect.poll(() => count(db, completed, id), { timeout: 60_000 }).toBe(30);
    expect(await count(db, sold, id)).toBe(30);
    expect(await count(db, movements, id)).toBe(30);
    expect(await erp.stock(store, item)).toBe(70);

    // Outra queda, agora com a fila andando.
    await Promise.all(numbers.map((n) => site.send(order(`b${n}`, item.barcode))));
    await expect.poll(() => count(db, sold, id), { intervals: [5] }).toBeGreaterThan(30);
    await service(request, 'gerencial', 'parar');
    await service(request, 'gerencial', 'iniciar');
    await expect.poll(() => count(db, completed, id), { timeout: 60_000 }).toBe(60);
    expect(await count(db, sold, id)).toBe(60);
    expect(await count(db, movements, id)).toBe(60);
    expect(await erp.stock(store, item)).toBe(40);
  } finally {
    await db.end();
  }
});

test('duas cópias do Gerencial na mesma fila vendem cada pedido uma vez', async ({
  request,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Dobro', { price: 10, stock: 25 });
  const site = new Outside(request, await channel(erp, store));
  const id = site.channel.id;
  const db = await database(request);

  try {
    await service(request, 'gerencial2', 'iniciar');
    await db.query('begin');
    await db.query('select * from "Stocks" where "ProductId" = $1 for update', [item.id]);
    await Promise.all(
      Array.from({ length: 30 }, (_, i) => site.send(order(`${i + 1}`, item.barcode))),
    );
    // As duas pararam na mesma fila: só uma pode ganhar cada pedido.
    await expect.poll(() => blocked(db), { timeout: 30_000 }).toBeGreaterThanOrEqual(2);
    await db.query('commit');

    const failed = `select count(*) from "InboundOrders" where "ChannelId" = $1 and "Status" = 'Failed'`;
    await expect
      .poll(async () => (await count(db, completed, id)) + (await count(db, failed, id)), {
        timeout: 60_000,
      })
      .toBe(30);
    expect(await count(db, sold, id)).toBe(25);
    expect(await count(db, completed, id)).toBe(25);
    expect(await count(db, movements, id)).toBe(25);
    expect(await erp.stock(store, item)).toBe(0);
  } finally {
    await db.end();
    await service(request, 'gerencial2', 'parar');
  }
});
