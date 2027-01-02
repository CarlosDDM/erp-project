import { PDV, enter, expect, test } from '../../../tests/e2e/base';
import { notice, total, onShelf, scan, block } from '../../../tests/e2e/helpers/bloqueio';

test('bloqueio com a venda aberta é recusado ao finalizar; sem o item a venda segue', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const leite = await erp.product(store, 'AA Iogurte', { price: 5, stock: 10 });
  const pao = await erp.product(store, 'AA Pao', { price: 8, stock: 10 });
  await erp.openRegister(store);
  await enter(page, store, `${PDV}/`);

  await scan(page, leite.barcode);
  await scan(page, pao.barcode);
  await expect(total(page)).toHaveText('R$ 13,00');
  await block(erp, store, leite, 'Sale', undefined, 'recolhimento');

  await page.getByTestId('receber-Pix').click();
  const dialog = page.getByRole('dialog', { name: 'Receber em Pix' });
  await dialog.getByTestId('concluir').click();
  await notice(page, `A venda de '${leite.name}' está bloqueada nesta loja. Motivo: recolhimento.`);
  expect(await erp.stock(store, leite)).toBe(10);

  await dialog.getByRole('button', { name: 'Fechar janela' }).click();
  await expect(onShelf(page, leite)).toContainText('Venda bloqueada');
  await page
    .locator('app-ticket')
    .getByRole('button', { name: new RegExp(`^${leite.name}`) })
    .click();
  await page.getByRole('button', { name: `Remover ${leite.name}` }).click();
  await expect(total(page)).toHaveText('R$ 8,00');

  await page.getByTestId('receber-Pix').click();
  await dialog.getByTestId('concluir').click();
  await expect(page.getByRole('dialog', { name: 'Venda concluída' })).toBeVisible();
  expect(await erp.stock(store, pao)).toBe(9);
});
