// O módulo Integrações pelas telas: criar o canal, ver o erro, corrigir e resolver.
import { enter, expect, test, toast } from './base';
import { Outside, channel, order, wooOrder } from './canais';

test('cria o canal, mostra a chave uma vez e guarda o segredo do webhook', async ({
  page,
  erp,
}) => {
  const store = await erp.store(),
    name = `Site ${store.code}`;
  await enter(page, store, '/gerencial/inicio');
  await page.getByRole('link', { name: 'Integrações' }).click();
  await page.getByRole('link', { name: 'Canais', exact: true }).click();
  await page.getByRole('button', { name: 'Novo canal' }).click();
  const form = page.getByRole('dialog', { name: 'Novo canal' });
  await form.getByLabel('Nome').fill(name);
  await form.getByRole('button', { name: 'Salvar canal' }).click();

  const keyDialog = page.getByRole('dialog', { name: 'Chave do canal' });
  const key = await keyDialog.getByRole('textbox', { name: 'Chave do canal' }).inputValue();
  expect(key).toMatch(/^erp_[0-9a-f]{32}_.{40,}$/);
  await keyDialog.getByRole('button', { name: 'Já guardei a chave' }).click();

  await page.getByRole('button', { name, exact: true }).click();
  const edit = page.getByRole('dialog', { name });
  await expect(edit.getByRole('textbox', { name: 'Endereço de entrega do webhook' })).toHaveValue(
    new RegExp(`/gerencial/api/integracao/woocommerce/${key.split('_')[1]}$`),
  );
  await edit.getByRole('button', { name: 'Gerar um segredo' }).click();
  const secret = await edit.getByLabel('Segredo do webhook').inputValue();
  expect(secret).toMatch(/^[0-9a-f]{48}$/);
  await edit.getByRole('button', { name: 'Guardar o segredo' }).click();
  await toast(page, 'Segredo guardado.');

  // Nada do que é segredo volta a aparecer.
  await page.getByRole('button', { name, exact: true }).click();
  await expect(page.getByText('Já há um segredo guardado.')).toBeVisible();
  await expect(page.getByLabel('Segredo do webhook')).toHaveValue('');
  await page.getByRole('button', { name: 'Fechar janela' }).click();
  await expect(page.getByText(`Termina em ${key.slice(-4)}`)).toBeVisible();
  await page.getByRole('button', { name: `Mais ações de ${name}` }).click();
  await page.getByRole('menuitem', { name: 'Desligar' }).click();
  await toast(page, 'Canal desligado.');
});

test('pedido com erro: aviso no módulo e no resumo, atalho, correção e nova tentativa', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Cafe', { price: 10, stock: 1 });
  const site = new Outside(request, await channel(erp, store));
  await site.webhook('order.created', wooOrder(9001, item.barcode, { quantity: 3 }));
  await site.processed('9001');

  await enter(page, store, '/gerencial/inicio');
  await expect(page.getByRole('link', { name: 'Integrações' })).toHaveAccessibleDescription(
    /1\s*pedido com erro/,
  );
  await page.goto('/gerencial/gestao');
  await expect(page.getByText('1 pedido com erro')).toBeVisible();
  await page.getByRole('link', { name: 'Ver pedidos' }).click();

  const row = page.getByRole('row', { name: /Pedido WC-9001/ });
  await expect(row).toContainText('Com erro');
  await expect(row).toContainText('o pedido quer 3 e a loja tem 1');
  await row.getByRole('link', { name: 'Pedido WC-9001' }).click();
  const dialog = page.getByRole('dialog', { name: 'Pedido recebido' });
  await expect(dialog.getByRole('alert')).toContainText('Dê entrada no estoque');
  await expect(
    dialog.getByRole('alert').getByRole('link', { name: 'Ajustar estoque' }),
  ).toBeVisible();
  await expect(dialog.getByText('João "Zé" Conceição & Filhos')).toBeVisible();
  // O corpo original só aparece quando alguém pede.
  await expect(dialog.getByText('customer_note')).toHaveCount(0);
  await dialog.getByText('O que o canal enviou').click();
  await expect(dialog.getByText('customer_note')).toBeVisible();

  await erp.send('post', 'stock/adjustments', {
    companyId: store.companyId,
    productId: item.id,
    userId: store.userId,
    quantity: 5,
    reason: 'Chegou',
  });
  await dialog.getByRole('button', { name: 'Processar de novo' }).click();
  await expect(dialog.getByText('Virou venda').first()).toBeVisible();
  await expect(dialog.getByRole('alert')).toHaveCount(0);
  // Resolvido, sai da lista de quem veio ver só o que tem erro.
  await expect(page.getByText('Nenhum pedido com erro ou pendência.')).toBeVisible();

  await dialog.getByRole('link', { name: /^Venda \d+/ }).click();
  await expect(page).toHaveURL(/vendas\?venda=\d+/);
  const sale = page.getByRole('dialog');
  await expect(sale).toContainText(`Venda do canal ${site.channel.name}`);
  await sale.getByRole('button', { name: 'Cancelar venda' }).click();
  await expect(page.getByText('Nenhum caixa muda: devolva o dinheiro pelo canal.')).toBeVisible();
  await page.getByLabel('Motivo do cancelamento').fill('Cliente desistiu');
  await page.getByRole('dialog').getByRole('button', { name: 'Cancelar venda' }).last().click();
  await toast(page, 'Venda cancelada.');
  expect(await erp.stock(store, item)).toBe(6);
  expect((await site.status('9001')).status).toBe('Canceled');
});

test('força de vendas: aprova um pedido, recusa outro e devolve sem caixa', async ({
  page,
  erp,
  request,
}) => {
  const store = await erp.store();
  const item = await erp.product(store, 'AA Arroz', { price: 10, stock: 10 });
  const seller = new Outside(request, await channel(erp, store, 'SalesForce'));
  for (const number of ['71', '72']) {
    await seller.send(order(number, item.barcode, 2, 9));
    await seller.processed(number);
  }

  await enter(page, store, '/gerencial/integracoes');
  await page.getByRole('link', { name: 'Pedido 71' }).click();
  const dialog = page.getByRole('dialog', { name: 'Pedido recebido' });
  await expect(dialog.getByRole('alert')).toContainText('o preço atual dá R$ 20,00');
  await dialog.getByRole('button', { name: 'Aprovar preço e vender' }).click();
  await expect(dialog.getByText('Virou venda').first()).toBeVisible();
  await dialog.getByRole('button', { name: 'Fechar janela' }).click();

  await page.getByRole('link', { name: 'Pedido 72' }).click();
  await dialog.getByRole('button', { name: 'Recusar pedido' }).click();
  await page.getByLabel('Motivo').fill('Preço não autorizado');
  await page.getByRole('button', { name: 'Recusar pedido' }).last().click();
  await toast(page, 'Pedido recusado.');
  await expect(dialog.getByText('Recusado').first()).toBeVisible();
  expect(await erp.stock(store, item)).toBe(8);

  const saleId = (await seller.status('71')).saleId!;
  await page.goto(`/gerencial/vendas?venda=${saleId}`);
  const sale = page.getByRole('dialog', { name: `Venda ${saleId}` });
  await sale.getByRole('button', { name: 'Devolver itens' }).click();
  await sale
    .getByRole('spinbutton')
    .or(sale.getByLabel(/Quantidade/))
    .first()
    .fill('1');
  await sale.getByLabel('Motivo').fill('Amassado');
  await sale.getByRole('button', { name: /Registrar devolução/ }).click();
  await expect(sale.getByLabel('Reembolsar em')).toBeVisible();
  await expect(sale.getByText('nenhum caixa muda')).toBeVisible();
  await sale.getByRole('button', { name: /Aprovar e reembolsar/ }).click();
  await toast(page, 'Devolução aprovada.');
  expect(await erp.stock(store, item)).toBe(9);
});

test('no celular a lista e o pedido cabem sem rolar para o lado', async ({
  page,
  erp,
  request,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  const store = await erp.store();
  const item = await erp.product(store, 'AA Celular', { price: 10, stock: 1 });
  const site = new Outside(request, await channel(erp, store));
  await site.send(order('55', item.barcode, 4));
  await site.processed('55');
  await enter(page, store, '/gerencial/integracoes?problemas=1');
  const wide = () =>
    page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    );
  await expect(page.getByRole('link', { name: 'Pedido 55' })).toBeVisible();
  expect(await wide()).toBe(false);
  await page.getByRole('link', { name: 'Pedido 55' }).click();
  const dialog = page.getByRole('dialog', { name: 'Pedido recebido' });
  await expect(dialog.getByRole('alert')).toBeVisible();
  expect(
    await dialog.evaluate((d) =>
      [...d.querySelectorAll('div')].some((e) => e.scrollWidth > e.clientWidth + 1),
    ),
  ).toBe(false);
});
