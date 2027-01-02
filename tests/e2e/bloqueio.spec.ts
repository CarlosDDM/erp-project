import type { Page } from '@playwright/test';
import { PDV, Item, enter, expect, test } from './base';
import { notice, total, onShelf, scan } from './helpers/bloqueio';

async function openBlocks(page: Page, item: Item) {
  await page.goto('/catalogo/produtos');
  const search = page.getByRole('searchbox', { name: 'Buscar produto' });
  await search.fill(item.name);
  await search.press('Enter');
  await page.getByRole('button', { name: `Mais ações de ${item.name}` }).press('Enter');
  await page.getByRole('menuitem', { name: 'Bloquear' }).press('Enter');
  return page.getByRole('dialog', { name: `Bloqueios: ${item.name}` });
}

test('bloquear a venda no catálogo, ver o motivo no PDV, liberar e vender', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  const leite = await erp.product(store, 'AA Leite', { price: 5, stock: 10 });
  await erp.openRegister(store);
  await enter(page, store, '/catalogo/produtos');

  // Tudo pelo teclado.
  let dialog = await openBlocks(page, leite);
  await dialog
    .getByRole('group', { name: 'Venda', exact: true })
    .getByRole('radio', { name: 'Bloqueado em todas as lojas' })
    .press('Space');
  await dialog
    .getByRole('textbox', { name: 'Motivo do bloqueio: Venda' })
    .fill('recolhimento do lote');
  await dialog.getByRole('button', { name: 'Salvar bloqueios' }).press('Enter');
  await expect(dialog).toBeHidden();
  await expect(
    page.getByRole('row').filter({ hasText: leite.name }).getByText('Venda bloqueada'),
  ).toBeVisible();

  await page
    .getByRole('combobox', { name: 'Bloqueio' })
    .selectOption({ label: 'Com entrada bloqueada' });
  await expect(page.getByText('Nenhum produto com esse filtro.')).toBeVisible();
  await page
    .getByRole('combobox', { name: 'Bloqueio' })
    .selectOption({ label: 'Com venda bloqueada' });
  await expect(page.getByRole('row').filter({ hasText: leite.name })).toBeVisible();

  const message = `A venda de '${leite.name}' está bloqueada nesta loja. Motivo: recolhimento do lote.`;
  await page.goto(`${PDV}/`);
  await expect(onShelf(page, leite)).toContainText('Venda bloqueada');
  await expect(onShelf(page, leite)).toHaveAttribute('aria-disabled', 'true');
  await onShelf(page, leite).press('Enter');
  await notice(page, message);
  await scan(page, leite.barcode);
  await notice(page, message);
  await expect(total(page)).toHaveText('R$ 0,00');

  dialog = await openBlocks(page, leite);
  await dialog
    .getByRole('group', { name: 'Venda', exact: true })
    .getByRole('radio', { name: 'Liberado' })
    .check();
  await dialog.getByRole('button', { name: 'Salvar bloqueios' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('Venda bloqueada', { exact: true })).toHaveCount(0);

  await page.goto(`${PDV}/`);
  await onShelf(page, leite).click();
  await expect(total(page)).toHaveText('R$ 5,00');
});

test('bloqueio em uma loja não afeta a outra', async ({ page, erp }) => {
  const store = await erp.store();
  const other = await erp.store();
  const cafe = await erp.product(store, 'AA Cafe', { price: 12, stock: 10 });
  await erp.send('post', 'stock/adjustments', {
    companyId: other.companyId,
    productId: cafe.id,
    userId: other.userId,
    quantity: 5,
    reason: 'Contagem',
  });
  await erp.openRegister(other);
  await enter(page, other, '/catalogo/produtos');

  const dialog = await openBlocks(page, cafe);
  const sale = dialog.getByRole('group', { name: 'Venda', exact: true });
  await sale.getByRole('radio', { name: 'Bloqueado em algumas lojas' }).check();
  await expect(dialog.getByRole('button', { name: 'Salvar bloqueios' })).toBeDisabled();
  await sale.getByRole('checkbox', { name: store.companyName }).check();
  await dialog.getByRole('button', { name: 'Salvar bloqueios' }).click();
  await expect(dialog).toBeHidden();
  await expect(
    page.getByRole('row').filter({ hasText: cafe.name }).getByText('Venda bloqueada em 1 loja'),
  ).toBeVisible();

  await page.goto(`${PDV}/`);
  await expect(onShelf(page, cafe)).not.toContainText('Venda bloqueada');
  await onShelf(page, cafe).click();
  await expect(total(page)).toHaveText('R$ 12,00');
});
