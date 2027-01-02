import type { Page, Request } from '@playwright/test';
import { Erp, Item, PDV, Store, enter, expect, test, toast } from '../../../tests/e2e/base';

// O servidor que demora ou que não responde: a tela desiste, confere o que ficou gravado e não repete nada
// sozinha. O relógio da tela é adiantado para o limite de tempo vencer na hora.

const LIMIT = 30_000;

const field = (page: Page) => page.getByRole('combobox', { name: 'Produto' });

const total = (page: Page) => page.locator('app-ticket').getByTestId('total');

const done = (page: Page) => page.getByRole('dialog', { name: 'Venda concluída' });

const scan = async (page: Page, item: Item) => {
  await field(page).fill(item.barcode);
  await field(page).press('Enter');
};

/**
 * Prende os pedidos de um endereço: `lost` deixa o servidor gravar e some com a resposta; `slow` nem chega a
 * ele. `arrived` espera o pedido sair da tela e `late` o entrega agora, como uma gravação atrasada.
 */
async function hang(page: Page, url: RegExp, method: string, mode: 'lost' | 'slow') {
  const requests: Request[] = [];
  await page.route(url, async (route) => {
    if (route.request().method() !== method) return route.fallback();
    if (mode === 'lost') await route.fetch();
    requests.push(route.request());
  });
  return {
    requests,
    arrived: (count = 1) => expect.poll(() => requests.length).toBe(count),
    release: () => page.unroute(url),
    late: async (index = 0) => {
      const request = requests[index];
      return page.request.post(request.url(), { data: request.postDataJSON() });
    },
  };
}

/** Derruba as consultas de um endereço, para a conferência também falhar. */
const deaf = (page: Page, url: RegExp) =>
  page.route(url, (route) =>
    route.request().method() === 'GET' ? route.abort() : route.fallback(),
  );

async function ready(page: Page, erp: Erp): Promise<{ store: Store; item: Item }> {
  const store = await erp.store();
  await erp.options(store, true, true);
  await erp.openRegister(store);
  const item = await erp.product(store, 'Café', { price: 10, stock: 20 });
  await page.clock.install();
  await enter(page, store, `${PDV}/`);
  await expect(field(page)).toBeFocused();
  return { store, item };
}

/** Uma venda de R$ 10,00 na janela de receber em dinheiro, com a nota de R$ 20,00. */
async function paying(page: Page, erp: Erp) {
  const context = await ready(page, erp);
  await scan(page, context.item);
  await expect(total(page)).toHaveText('R$ 10,00');
  await page.keyboard.press('F4');
  return {
    ...context,
    note: page.getByRole('button', { name: /R\$ 20,00.*troco R\$ 10,00/ }),
  };
}

const CHECKOUT = /\/api\/Order\/\d+\/checkout$/;

const ITEMS = /\/api\/Order\/\d+\/items$/;

const ORDER = /\/api\/Order\/\d+$/;

const WITHDRAWAL = /\/api\/CashSession\/\d+\/withdrawal$/;

const CURRENT = /\/api\/CashSession\/current/;

async function withdrawing(page: Page, erp: Erp) {
  const { store } = await ready(page, erp);
  await page.getByRole('button', { name: 'Sangria' }).click();
  await page.getByTestId('valor-movimento').fill('3000');
  await page.getByLabel('Motivo').fill('Cofre');
  const submit = page.getByRole('button', { name: 'Registrar sangria' });
  const movements = async () =>
    (await erp.send<{ movements: unknown[] }>('get', `cashsession/current?userId=${store.userId}`))
      .movements.length;
  return { submit, movements };
}

test('pagamento que não chega: avisa, libera o botão e cobra uma vez só', async ({ page, erp }) => {
  const { store, item, note } = await paying(page, erp);
  const server = await hang(page, CHECKOUT, 'POST', 'slow');
  await note.click();
  await server.arrived();
  await expect(note).toBeDisabled();
  await page.clock.fastForward(LIMIT);

  await toast(page, /O pagamento não foi registrado/);
  await expect(note).toBeEnabled();
  expect(await erp.stock(store, item)).toBe(20);
  await server.release();
  await note.click();
  await expect(done(page).getByTestId('total')).toHaveText('R$ 10,00');
  expect(await erp.stock(store, item)).toBe(19);
});

test('pagamento gravado sem resposta: segue para a venda concluída com o troco', async ({
  page,
  erp,
}) => {
  const { store, item, note } = await paying(page, erp);
  const server = await hang(page, CHECKOUT, 'POST', 'lost');
  await note.click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(done(page).getByTestId('total')).toHaveText('R$ 10,00');
  expect(server.requests).toHaveLength(1);
  expect(await erp.stock(store, item)).toBe(19);
});

test('sem conseguir conferir o pagamento, não deixa cobrar de novo', async ({ page, erp }) => {
  const { store, item, note } = await paying(page, erp);
  const server = await hang(page, CHECKOUT, 'POST', 'lost');
  await deaf(page, ORDER);
  await note.click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  const dialog = page.getByRole('dialog', { name: 'Receber em Dinheiro' });
  await expect(dialog.getByRole('alert')).toContainText('Não foi possível confirmar');
  await expect(note).toBeDisabled();
  await expect(dialog.getByTestId('exato')).toBeDisabled();
  await dialog.getByRole('button', { name: 'Fechar janela' }).click();
  await expect(page.getByTestId('receber-Cash')).toBeDisabled();
  await expect(page.getByRole('button', { name: 'Deixar em espera' })).toBeDisabled();

  // Recarregar a página não libera: a conferência continua pendente.
  await page.reload();
  await expect(page.getByRole('button', { name: 'Conferir de novo' })).toBeVisible();
  await scan(page, item);
  await toast(page, /Confira a última operação/);

  await page.unroute(ORDER);
  await page.getByRole('button', { name: 'Conferir de novo' }).click();
  await expect(done(page).getByTestId('total')).toHaveText('R$ 10,00');
  expect(await erp.stock(store, item)).toBe(19);
});

test('pagamento que chega depois da conferência não é cobrado duas vezes', async ({
  page,
  erp,
}) => {
  const { store, item, note } = await paying(page, erp);
  const server = await hang(page, CHECKOUT, 'POST', 'slow');
  await note.click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);
  await toast(page, /O pagamento não foi registrado/);

  expect((await server.late()).status()).toBe(200);
  await server.release();
  await note.click();
  // A API recusa pagar a venda já paga, e a tela mostra o que ficou gravado.
  await expect(done(page).getByTestId('total')).toHaveText('R$ 10,00');
  expect(await erp.stock(store, item)).toBe(19);
});

test('item gravado sem resposta aparece uma vez, sem ser enviado de novo', async ({
  page,
  erp,
}) => {
  const { item } = await ready(page, erp);
  await scan(page, item);
  await expect(total(page)).toHaveText('R$ 10,00');
  const server = await hang(page, ITEMS, 'POST', 'lost');
  await scan(page, item);
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(total(page)).toHaveText('R$ 20,00');
  await expect(page.getByTestId('receber-Cash')).toBeEnabled();
  expect(server.requests).toHaveLength(1);
});

test('item que chega atrasado depois de lido de novo não soma duas vezes', async ({
  page,
  erp,
}) => {
  const { item } = await ready(page, erp);
  await scan(page, item);
  await expect(total(page)).toHaveText('R$ 10,00');
  const server = await hang(page, ITEMS, 'POST', 'slow');
  await scan(page, item);
  await server.arrived();
  await page.clock.fastForward(LIMIT);
  await toast(page, /O item não foi gravado/);
  await expect(total(page)).toHaveText('R$ 10,00');

  await server.release();
  await scan(page, item);
  await expect(total(page)).toHaveText('R$ 20,00');
  expect((await server.late()).status()).toBe(409);
});

test('venda nova gravada sem resposta é encontrada, sem criar outra', async ({ page, erp }) => {
  const { store, item } = await ready(page, erp);
  const server = await hang(page, /\/api\/Order$/, 'POST', 'lost');
  await scan(page, item);
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(total(page)).toHaveText('R$ 10,00');
  await expect(page.getByRole('heading', { name: /^Venda \d+$/ })).toBeVisible();
  const orders = await erp.send<{ totalCount: number }>(
    'get',
    `order?companyId=${store.companyId}`,
  );
  expect(orders.totalCount).toBe(1);
});

test('abertura do caixa gravada sem resposta abre a tela de venda', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.options(store, true, true);
  await page.clock.install();
  await enter(page, store, `${PDV}/`);
  const server = await hang(page, /\/api\/CashSession\/open$/, 'POST', 'lost');
  await page.getByRole('button', { name: /^Abrir caixa com/ }).click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
});

test('sangria gravada sem resposta é confirmada, e não repetida', async ({ page, erp }) => {
  const { submit, movements } = await withdrawing(page, erp);
  const server = await hang(page, WITHDRAWAL, 'POST', 'lost');
  await submit.click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await toast(page, 'Sangria registrada.');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  expect(await movements()).toBe(1);
});

test('sangria que chega atrasada não sai duas vezes', async ({ page, erp }) => {
  const { submit, movements } = await withdrawing(page, erp);
  const server = await hang(page, WITHDRAWAL, 'POST', 'slow');
  await submit.click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);
  await toast(page, /A sangria não foi registrada/);
  await expect(submit).toBeEnabled();
  expect(await movements()).toBe(0);

  // A primeira chega agora; registrar de novo só confirma que ela entrou.
  expect((await server.late()).status()).toBe(200);
  await server.release();
  await submit.click();
  await toast(page, /já tinha sido registrada/);
  expect(await movements()).toBe(1);
});

test('sangria sem conferência fica travada, mesmo reabrindo a janela', async ({ page, erp }) => {
  const { submit, movements } = await withdrawing(page, erp);
  const server = await hang(page, WITHDRAWAL, 'POST', 'lost');
  // A primeira consulta é a de antes de gravar; só as seguintes falham.
  let reads = 0;
  await page.route(CURRENT, (route) => (reads++ ? route.abort() : route.fallback()));
  await submit.click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  const dialog = page.getByRole('dialog', { name: 'Sangria' });
  await expect(dialog.getByRole('alert')).toContainText('Não foi possível confirmar');
  await expect(submit).toBeDisabled();
  await dialog.getByRole('button', { name: 'Fechar janela' }).click();
  await page.getByRole('button', { name: 'Sangria' }).click();
  await expect(submit).toBeDisabled();

  await page.unroute(CURRENT);
  await dialog.getByRole('button', { name: 'Conferir de novo' }).click();
  await toast(page, 'Sangria registrada.');
  expect(await movements()).toBe(1);
});

test('fechamento gravado sem resposta mostra a conferência do caixa', async ({ page, erp }) => {
  await ready(page, erp);
  await page.getByRole('link', { name: 'Fechar caixa' }).click();
  await page.getByTestId('contado-Cash').fill('9000');
  const server = await hang(page, /\/api\/CashSession\/\d+\/close$/, 'POST', 'lost');
  await page.getByRole('button', { name: 'Fechar caixa' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Fechar caixa' }).click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(page.getByRole('heading', { name: 'Caixa fechado' })).toBeVisible();
  await expect(page.getByTestId('diferenca')).toHaveText('-R$ 10,00');
});

test('abertura sem conferência: "Conferir de novo" encontra o caixa aberto', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.options(store, true, true);
  await page.clock.install();
  await enter(page, store, `${PDV}/`);
  await page.getByTestId('abertura').fill('5000');
  const server = await hang(page, /\/api\/CashSession\/open$/, 'POST', 'lost');
  await deaf(page, CURRENT);
  await page.getByRole('button', { name: /^Abrir caixa com/ }).click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(page.locator('app-unconfirmed').first()).toContainText('Não foi possível confirmar');
  await expect(page.getByRole('button', { name: /^Abrir caixa com/ })).toBeDisabled();
  await page.unroute(CURRENT);
  await page.getByRole('button', { name: 'Conferir de novo' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
  expect(server.requests).toHaveLength(1);
});

test('fechamento sem conferência: "Conferir de novo" mostra o caixa fechado', async ({
  page,
  erp,
}) => {
  await ready(page, erp);
  await page.getByRole('link', { name: 'Fechar caixa' }).click();
  await page.getByTestId('contado-Cash').fill('9000');
  const server = await hang(page, /\/api\/CashSession\/\d+\/close$/, 'POST', 'lost');
  const CLOSING = /\/api\/CashSession\/\d+\/closing/;
  await deaf(page, CLOSING);
  await page.getByRole('button', { name: 'Fechar caixa' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Fechar caixa' }).click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(page.locator('app-unconfirmed').first()).toContainText('Não foi possível confirmar');
  await expect(page.getByRole('button', { name: 'Fechar caixa' })).toBeDisabled();
  await page.unroute(CLOSING);
  await page.getByRole('button', { name: 'Conferir de novo' }).click();
  await expect(page.getByTestId('diferenca')).toHaveText('-R$ 10,00');
  expect(server.requests).toHaveLength(1);
});

test('venda que abre o caixa sem resposta: conferida, abre um caixa só', async ({ page, erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Chá', { price: 10, stock: 20 });
  await page.clock.install();
  await enter(page, store, `${PDV}/`);
  await scan(page, item);
  await expect(total(page)).toHaveText('R$ 10,00');
  const server = await hang(page, CHECKOUT, 'POST', 'lost');
  await deaf(page, ORDER);
  await page.keyboard.press('F4');
  await page.getByRole('button', { name: /R\$ 20,00.*troco R\$ 10,00/ }).click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);
  await expect(page.locator('app-unconfirmed').first()).toContainText('Não foi possível confirmar');
  await page.getByRole('button', { name: 'Fechar janela' }).click();

  await page.unroute(ORDER);
  await page.getByRole('button', { name: 'Conferir de novo' }).click();
  await expect(done(page).getByTestId('total')).toHaveText('R$ 10,00');
  expect(await erp.stock(store, item)).toBe(19);
  const open = await erp.send<{ totalCount: number }>(
    'get',
    `cashsession?companyId=${store.companyId}&status=Open`,
  );
  expect(open.totalCount).toBe(1);
});

test('sangria que abre o caixa sem resposta é confirmada, e não repetida', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await page.clock.install();
  await enter(page, store, `${PDV}/`);
  await page.getByRole('button', { name: 'Sangria' }).click();
  await page.getByTestId('valor-movimento').fill('3000');
  await page.getByLabel('Motivo').fill('Cofre');
  const server = await hang(page, /\/api\/CashSession\/withdrawal$/, 'POST', 'lost');
  await page.getByRole('button', { name: 'Registrar sangria' }).click();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await toast(page, 'Sangria registrada.');
  const session = await erp.send<{ movements: unknown[]; openingKnown: boolean }>(
    'get',
    `cashsession/current?userId=${store.userId}`,
  );
  expect([session.movements.length, session.openingKnown]).toEqual([1, false]);
  await expect(page.getByRole('link', { name: 'Fechar caixa' })).toBeVisible();
});

test('consulta sem resposta desiste e permite tentar de novo', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.options(store, true, true);
  await page.clock.install();
  const server = await hang(page, CURRENT, 'GET', 'slow');
  await enter(page, store, `${PDV}/`);
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(page.getByRole('alert')).toContainText('O servidor demorou demais para responder');
  await server.release();
  await page.getByRole('button', { name: 'Tentar de novo' }).click();
  await expect(page.getByRole('heading', { name: 'Abrir o caixa' })).toBeVisible();
});

test('fechamento que não chega avisa e deixa fechar de novo', async ({ page, erp }) => {
  const { store } = await ready(page, erp);
  await page.getByRole('link', { name: 'Fechar caixa' }).click();
  await page.getByTestId('contado-Cash').fill('10000');
  const server = await hang(page, /\/api\/CashSession\/\d+\/close$/, 'POST', 'slow');
  const confirm = async () => {
    await page.getByRole('button', { name: 'Fechar caixa' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Fechar caixa' }).click();
  };
  await confirm();
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await toast(page, /O caixa não foi fechado/);
  // O caixa aberto não se lê por esta rota: a contagem continua cega.
  const { id } = await erp.send('get', `cashsession/current?userId=${store.userId}`);
  const early = await page.request.get(
    `${PDV}/api/CashSession/${id}/closing?userId=${store.userId}`,
  );
  expect(early.status()).toBe(404);
  await server.release();
  await confirm();
  await expect(page.getByRole('heading', { name: 'Caixa fechado' })).toBeVisible();
});

test('peso gravado sem resposta é reconhecido, apesar das casas decimais', async ({
  page,
  erp,
}) => {
  const { store } = await ready(page, erp);
  const meat = await erp.product(store, 'Carne', { price: 10, stock: 5, type: 'Kg' });
  await scan(page, { ...meat, barcode: `0,1*${meat.barcode}` });
  await expect(total(page)).toHaveText('R$ 1,00');
  const server = await hang(page, ITEMS, 'POST', 'lost');
  await scan(page, { ...meat, barcode: `0,2*${meat.barcode}` });
  await server.arrived();
  await page.clock.fastForward(LIMIT);

  await expect(total(page)).toHaveText('R$ 3,00');
  await expect(page.getByTestId('receber-Cash')).toBeEnabled();
  await expect(page.locator('ui-toasts').getByText(/não foi gravado/)).toHaveCount(0);
});
