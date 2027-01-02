import { enter, expect, test } from '../../../tests/e2e/base';
import { notice, block } from '../../../tests/e2e/helpers/bloqueio';

test('entrada bloqueada avisa e recusa compra, transferência e ajuste de entrada, mas aceita a saída', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const other = await erp.store();
  const arroz = await erp.product(store, 'AA Arroz', { price: 20, stock: 10 });
  const name = `Fornecedor ${store.code}`;
  const supplier = await erp.supplier(name);
  await block(erp, store, arroz, 'StockEntry', [store.companyId], 'embalagem avariada');
  const message = `A entrada de '${arroz.name}' no estoque está bloqueada nesta loja. Motivo: embalagem avariada.`;
  await erp.withoutCount(store);
  await enter(page, store, '/estoque/entradas/nova');

  const pick = async (label: string) => {
    const field = page.getByRole('combobox', { name: label });
    await field.fill(arroz.name);
    await expect(page.getByRole('option', { name: arroz.name })).toContainText('Entrada bloqueada');
    await field.press('Enter');
  };

  await pick('Produto da nota');
  await notice(page, message);
  await page.getByRole('combobox', { name: 'Fornecedor' }).fill(name);
  await page.getByRole('option', { name }).click();
  await page.getByTestId('preco-0').fill('10');
  await expect(page.getByRole('button', { name: 'Concluir entrada' })).toBeDisabled();

  const receipt = await erp.receipt(store, supplier.id, [
    { productId: arroz.id, quantity: 1, unitPrice: 10 },
  ]);
  const refused = await request.post(`/api/receipt/${receipt.id}/complete`, {
    data: { userId: store.userId, version: receipt.version },
  });
  expect(refused.status()).toBe(409);
  expect(((await refused.json()) as { message: string }).message).toBe(message);
  expect(await erp.stock(store, arroz)).toBe(10);

  await page.goto('/estoque');
  await page.getByRole('button', { name: /Ajustar/ }).click();
  const dialog = page.getByRole('dialog');
  await pick('Produto do ajuste');
  await dialog.getByRole('textbox', { name: 'Motivo' }).fill('Perda');
  await dialog.getByTestId('ajuste-quantidade').fill('2');
  await notice(page, message);
  await expect(dialog.getByRole('button', { name: 'Salvar ajuste' })).toBeDisabled();
  await dialog.getByRole('radio', { name: 'Saída' }).check();
  await dialog.getByRole('button', { name: 'Salvar ajuste' }).click();
  await expect(dialog).toBeHidden();
  expect(await erp.stock(store, arroz)).toBe(8);

  // Transferir para a loja bloqueada é recusado.
  await page.goto('/estoque/transferencias');
  await page.getByRole('button', { name: /Nova transferência/ }).click();
  await dialog.getByRole('combobox').first().selectOption({ label: other.companyName });
  await dialog.getByRole('combobox').nth(1).selectOption({ label: store.companyName });
  await dialog.getByRole('combobox', { name: 'Produto da transferência' }).fill(arroz.name);
  await page.getByRole('option', { name: arroz.name }).click();
  await notice(page, 'está bloqueada na loja de destino. Motivo: embalagem avariada.');
  await expect(dialog.getByRole('button', { name: 'Criar transferência' })).toBeDisabled();

  // Na outra loja a entrada continua liberada.
  await erp.send('post', 'stock/adjustments', {
    companyId: other.companyId,
    productId: arroz.id,
    userId: other.userId,
    quantity: 3,
    reason: 'Contagem',
  });
  expect(await erp.stock(other, arroz)).toBe(3);
});
