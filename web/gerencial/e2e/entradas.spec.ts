import { randomUUID } from 'node:crypto';
import { enter, expect, test, toast } from '../../../tests/e2e/base';
import { setup, note } from '../../../tests/e2e/helpers/entradas';

test('estorno sem saldo é recusado, e o número repetido também', async ({ page, erp, request }) => {
  const d = await setup(erp);
  await erp.withoutCount(d.store);
  const receipt = await note(erp, d);

  const again = await request.post('/api/receipt', {
    data: {
      clientId: randomUUID(),
      companyId: d.store.companyId,
      supplierId: d.supplier.id,
      userId: d.store.userId,
      number: '0004512',
      series: '1',
      items: [],
    },
  });
  expect(again.status()).toBe(409);

  await erp.act(d.store, receipt, 'complete');
  await erp.send('post', 'stock/adjustments', {
    companyId: d.store.companyId,
    productId: d.sabao.id,
    userId: d.store.userId,
    quantity: -1,
    reason: 'Quebra',
  });
  await enter(page, d.store, `/estoque/entradas/${receipt.id}`);
  await page.getByRole('button', { name: 'Estornar' }).click();
  await page.getByRole('textbox', { name: 'Motivo do estorno' }).fill('Engano');
  await page.getByRole('dialog').getByRole('button', { name: 'Estornar' }).click();
  await toast(page, new RegExp(`'${d.sabao.name}' tem 29 e a nota deu entrada em 30`));
  expect(await erp.stock(d.store, d.arroz)).toBe(24);
  await expect(page.getByRole('button', { name: 'Estornar' })).toBeVisible();
});
