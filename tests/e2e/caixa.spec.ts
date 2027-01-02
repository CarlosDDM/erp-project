import { PDV, enter, expect, test } from './base';
import { sessions, sellCash, close } from './helpers/caixa';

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
