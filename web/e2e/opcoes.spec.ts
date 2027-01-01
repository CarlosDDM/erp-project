import { PDV, enter, expect, test, toast } from './base';

test('a opção vale para todas as lojas, e cada loja pode ter uma exceção', async ({
  page,
  erp,
}) => {
  const first = await erp.store();
  const second = await erp.store();
  await enter(page, first, '/inicio');
  await page.getByRole('link', { name: 'Configurações' }).click();
  await page.getByRole('link', { name: 'Opções' }).click();

  const ask = page.getByRole('combobox', { name: 'Pedir o dinheiro da gaveta ao abrir' });
  const section = page.locator('section').filter({ has: ask });
  await expect(section).toContainText('Está desligado: é o padrão do sistema.');

  try {
    await ask.selectOption({ label: 'Ligado' });
    await toast(page, 'Opção salva.');
    await expect(section).toContainText('Está ligado: escolhido para todas as lojas.');

    await page
      .getByRole('combobox', { name: 'Vale para' })
      .or(page.getByLabel('Vale para'))
      .first()
      .selectOption({ label: second.companyName });
    await expect(section).toContainText('Está ligado: escolhido para todas as lojas.');
    await ask.selectOption({ label: 'Desligado nesta loja' });
    await expect(section).toContainText('Está desligado: vale a exceção desta loja.');

    // A primeira pede o dinheiro; a segunda vai direto à venda.
    await enter(page, first, `${PDV}/`);
    await expect(page.getByRole('heading', { name: 'Abrir o caixa' })).toBeVisible();
    const other = await page.context().newPage();
    await enter(other, second, `${PDV}/`);
    await expect(other.getByRole('heading', { name: 'Caixa livre' })).toBeVisible();
    await other.close();
  } finally {
    await erp.send('put', 'options', { askOpeningCash: null, countCashOnClose: null });
  }
});
