import { PDV, enter, expect, test } from '../../../tests/e2e/base';

test('recebe direto: as teclas não vão para o navegador, Pix confirma e a nota dá o troco', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const item = await erp.product(store, 'AA Feijao', { price: 8.5, stock: 10 });
  await enter(page, store, `${PDV}/`);
  const field = page.getByRole('combobox', { name: 'Produto', exact: true });
  await expect(field).toBeFocused();

  // F5 sem venda não recarrega a página.
  await page.evaluate(() => ((window as { mark?: number }).mark = 1));
  await page.keyboard.press('F5');
  expect(await page.evaluate(() => (window as { mark?: number }).mark)).toBe(1);

  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.locator('app-ticket').getByTestId('total')).toHaveText('R$ 8,50');

  await page.keyboard.press('F5');
  const pix = page.getByRole('dialog', { name: 'Receber em Pix' });
  await expect(pix.getByRole('button', { name: 'Confirmar Pix' })).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(pix).toBeHidden();
  expect(await erp.stock(store, item)).toBe(10);

  await page.keyboard.press('F4');
  const cash = page.getByRole('dialog', { name: 'Receber em Dinheiro' });
  await cash.getByRole('button', { name: /R\$ 10,00.*troco R\$ 1,50/ }).click();
  const done = page.getByRole('dialog', { name: 'Venda concluída' });
  await expect(done.getByTestId('total')).toHaveText('R$ 1,50');
  await done.getByTestId('nova-venda').click();

  // Dinheiro exato em um passo: F4 e Enter.
  await field.fill(item.barcode);
  await field.press('Enter');
  await expect(page.locator('app-ticket').getByTestId('total')).toHaveText('R$ 8,50');
  await page.keyboard.press('F4');
  await expect(cash.getByTestId('valor-pago')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(done.getByTestId('total')).toHaveText('R$ 0,00');
  expect(await erp.stock(store, item)).toBe(8);
});
