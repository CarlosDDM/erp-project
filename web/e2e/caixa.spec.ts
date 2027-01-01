import type { Page } from '@playwright/test';
import { Erp, PDV, Store, enter, expect, test, toast } from './base';

// O caixa com cada combinação de "pedir o dinheiro ao abrir" e "contar ao fechar".

const field = (page: Page) => page.getByRole('combobox', { name: 'Produto' });
const total = (page: Page) => page.locator('app-ticket').getByTestId('total');

interface Session {
  id: number;
  status: string;
  openingKnown: boolean;
  countsOnClose: boolean;
  totalDifference: number | null;
}

const sessions = (erp: Erp, store: Store) =>
  erp.send<{ totalCount: number; items: Session[] }>(
    'get',
    `cashsession?companyId=${store.companyId}`,
  );

/** Uma venda de R$ 10,00 em dinheiro, recebida com a nota de R$ 20,00. */
async function sellCash(page: Page, barcode: string): Promise<void> {
  await field(page).fill(barcode);
  await field(page).press('Enter');
  await expect(total(page)).toHaveText('R$ 10,00');
  await page.keyboard.press('F4');
  await page.getByRole('button', { name: /R\$ 20,00.*troco R\$ 10,00/ }).click();
  await page.getByTestId('nova-venda').click();
}

async function close(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Fechar caixa' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Fechar caixa' }).click();
  await expect(page.getByRole('heading', { name: 'Caixa fechado' })).toBeVisible();
}

for (const ask of [false, true])
  for (const count of [false, true])
    test(`caixa: ${ask ? 'pede' : 'não pede'} o dinheiro ao abrir e ${count ? 'conta' : 'não conta'} ao fechar`, async ({
      page,
      erp,
    }) => {
      const store = await erp.store();
      const item = await erp.product(store, 'Combina', { price: 10, stock: 20 });
      await erp.options(store, ask, count);
      await enter(page, store, `${PDV}/`);

      if (ask) {
        await page.getByTestId('abertura').fill('5000');
        await page.getByRole('button', { name: 'Abrir caixa com R$ 50,00' }).click();
      } else {
        await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
        await expect(page.getByTestId('abertura')).toHaveCount(0);
        // Ainda não há caixa: nada para fechar.
        await expect(page.getByRole('link', { name: 'Fechar caixa' })).toHaveCount(0);
        expect((await sessions(erp, store)).totalCount).toBe(0);
      }
      await sellCash(page, item.barcode);
      await page.getByRole('link', { name: 'Fechar caixa' }).click();

      if (count) {
        await page.getByTestId('contado-Cash').fill('5500');
        await close(page);
      } else {
        await expect(page.getByTestId('contado-Cash')).toHaveCount(0);
        await close(page);
      }

      const [session] = (await sessions(erp, store)).items;
      expect([session.openingKnown, session.countsOnClose]).toEqual([ask, count]);
      // Só há diferença quando há o que comparar: 50 de abertura mais 10 da venda, contados 55.
      expect(session.totalDifference).toBe(ask && count ? -5 : null);

      const result = ask && count ? 'Faltaram R$ 5,00' : count ? 'Sem comparação' : 'Sem contagem';
      await expect(page.locator('ui-page-header').getByText(result, { exact: true })).toBeVisible();
      if (!(ask && count)) {
        await expect(page.getByText(/Faltaram|Sobraram|Conferido/)).toHaveCount(0);
        await expect(page.getByTestId('diferenca')).toHaveCount(0);
      }

      await enter(page, store, '/vendas/caixas');
      await page.getByLabel('Loja').selectOption({ label: store.companyName });
      const row = page.getByRole('row', { name: new RegExp(`Caixa ${session.id} `) });
      await expect(row).toContainText(result);
      await expect(row).toContainText(ask ? 'R$ 50,00' : 'Não informada');
    });

test('sem contagem, sangria e suprimento abrem o caixa e nada é recusado por falta de dinheiro', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await enter(page, store, `${PDV}/`);
  await expect(page.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();

  await page.getByRole('button', { name: 'Sangria' }).click();
  await page.getByTestId('valor-movimento').fill('50000');
  await page.getByLabel('Motivo').fill('Cofre');
  await page.getByRole('button', { name: 'Registrar sangria' }).click();
  await toast(page, 'Sangria registrada.');
  await expect(page.getByRole('link', { name: 'Fechar caixa' })).toBeVisible();

  await page.getByRole('button', { name: 'Suprimento' }).click();
  await page.getByTestId('valor-movimento').fill('1000');
  await page.getByLabel('Motivo').fill('Troco');
  await page.getByRole('button', { name: 'Registrar suprimento' }).click();
  await toast(page, 'Suprimento registrado.');
  expect((await sessions(erp, store)).totalCount).toBe(1);
});

test('mudar a opção com o caixa aberto não muda o sentido dele', async ({ page, erp }) => {
  const store = await erp.store();
  await erp.options(store, true, true);
  await erp.openRegister(store, 30);
  await erp.options(store, false, false);

  await enter(page, store, `${PDV}/fechar`);
  await page.getByTestId('contado-Cash').fill('2000');
  await close(page);
  await expect(page.getByText('Faltaram R$ 10,00', { exact: true })).toBeVisible();

  // O próximo já segue a opção nova, e ligá-la de novo não alcança o que está aberto.
  const item = await erp.product(store, 'Depois', { price: 10, stock: 5 });
  await page.getByRole('button', { name: 'Voltar à venda' }).click();
  await sellCash(page, item.barcode);
  await erp.options(store, true, true);
  await page.getByRole('link', { name: 'Fechar caixa' }).click();
  await expect(page.getByTestId('contado-Cash')).toHaveCount(0);
  await close(page);
  await expect(page.getByText('Sem contagem', { exact: true })).toBeVisible();
});

test('a loja passa a pedir o dinheiro com o PDV aberto: a venda é recusada e a tela pede a abertura', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Virada', { price: 10, stock: 5 });
  await enter(page, store, `${PDV}/`);
  await field(page).fill(item.barcode);
  await field(page).press('Enter');
  await expect(total(page)).toHaveText('R$ 10,00');
  await erp.options(store, true, false);
  await page.keyboard.press('F4');
  await page.getByRole('button', { name: /R\$ 20,00.*troco R\$ 10,00/ }).click();
  await expect(page.getByRole('heading', { name: 'Abrir o caixa' })).toBeVisible();
  await page.getByRole('button', { name: 'Abrir caixa com R$ 0,00' }).click();
  // A venda em andamento continua lá.
  await expect(total(page)).toHaveText('R$ 10,00');
  expect(await erp.stock(store, item)).toBe(5);
});

test('duas vendas ao mesmo tempo abrem um caixa só', async ({ request, erp }) => {
  for (let round = 0; round < 3; round++) {
    const store = await erp.store();
    const orders: { id: number; amount: number }[] = [];
    for (const name of ['Um', 'Dois']) {
      const item = await erp.product(store, name, { price: 10, stock: 5 });
      orders.push(
        await erp.send('post', 'order', {
          companyId: store.companyId,
          userId: store.userId,
          items: [{ productId: item.id, quantity: 1 }],
        }),
      );
    }

    const pay = (order: { id: number; amount: number }) =>
      request.post(`${PDV}/api/order/${order.id}/checkout`, {
        data: { payments: [{ method: 'Cash', amount: order.amount }] },
      });
    const answers = await Promise.all(orders.map(pay));
    for (const [i, answer] of answers.entries()) {
      // A que perdeu a corrida é recusada sem gravar nada, e passa na tentativa seguinte.
      expect([200, 409]).toContain(answer.status());
      if (answer.status() === 409) expect((await pay(orders[i])).status()).toBe(200);
    }

    const open = await sessions(erp, store);
    expect(open.totalCount).toBe(1);
    const linked = await erp.send<{ items: unknown[] }>(
      'get',
      `order?companyId=${store.companyId}&status=Approved`,
    );
    expect(linked.items).toHaveLength(2);
  }
});

test('cancelar no Gerencial sem caixa aberto abre um e estorna nele', async ({ erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Estorno', { price: 10, stock: 5 });
  await erp.options(store, false, true);
  const sale = await erp.sale(store, item, 1);
  const [first] = (await sessions(erp, store)).items;
  await erp.send('post', `cashsession/${first.id}/close`, {
    userId: store.userId,
    counted: [{ method: 'Cash', amount: 10 }],
  });

  await erp.send('post', `order/${sale.id}/cancel`, { userId: store.userId, reason: 'Troca' });
  const after = await sessions(erp, store);
  expect(after.items.map((s) => s.status).sort()).toEqual(['Closed', 'Open']);
  expect(await erp.stock(store, item)).toBe(5);
});
