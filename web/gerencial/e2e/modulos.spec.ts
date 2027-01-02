import { enter, expect, test, toast } from '../../../tests/e2e/base';

/** CNPJ válido e aleatório. */
function cnpj(): string {
  const digits = Array.from({ length: 12 }, () => Math.floor(Math.random() * 10));
  for (let i = 0; i < 2; i++) {
    const sum = digits.reduce((acc, d, n) => acc + d * (((digits.length - 1 - n) % 8) + 2), 0);
    digits.push(sum % 11 < 2 ? 0 : 11 - (sum % 11));
  }
  return digits.join('');
}

test('categorias, produto, compra e preço recomendado', async ({ page, erp }) => {
  const store = await erp.store(),
    c = store.code;
  await erp.send('post', 'supplier', {
    name: `Distribuidora ${c}`,
    cnpj: cnpj(),
    phone: '1133334444',
    email: 'a@exemplo.com',
  });
  await enter(page, store, '/catalogo/categorias');

  await page.getByRole('button', { name: 'Novo departamento' }).click();
  await page.getByLabel('Nome').fill(`Mercearia ${c}`);
  await page.getByRole('button', { name: 'Salvar' }).click();
  await page.getByRole('button', { name: `Mais ações de Mercearia ${c}` }).click();
  await page.getByRole('menuitem', { name: 'Nova seção' }).click();
  await page.getByLabel('Nome').fill(`Bebidas ${c}`);
  await page.getByRole('button', { name: 'Salvar' }).click();
  await page.getByRole('button', { name: `Mais ações de Bebidas ${c}` }).click();
  await page.getByRole('menuitem', { name: 'Nova categoria' }).click();
  await page.getByLabel('Nome').fill(`Refrigerantes ${c}`);
  await page.getByRole('button', { name: 'Salvar' }).click();
  await expect(
    page.getByRole('row', { name: new RegExp(`Refrigerantes ${c} Categoria`) }),
  ).toBeVisible();
  await page.getByRole('button', { name: `Mais ações de Mercearia ${c}` }).click();
  await page.getByRole('menuitem', { name: 'Excluir' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Excluir' }).click();
  await toast(page, /subníveis ou produtos/);

  await page.getByRole('link', { name: 'Produtos', exact: true }).click();
  await page.getByRole('link', { name: 'Novo produto' }).click();
  await page.getByLabel('Nome').fill(`Guaraná ${c}`);
  await page.getByLabel('Marca').fill('Exemplo');
  await page.getByLabel('Código de barras').fill(`78${c}`.slice(0, 13));
  await page
    .getByLabel('Categoria')
    .selectOption({ label: `Mercearia ${c} > Bebidas ${c} > Refrigerantes ${c}` });
  await page.getByTestId('preco').fill('700');
  await page.getByRole('button', { name: 'Salvar produto' }).click();
  await toast(page, 'Produto cadastrado.');
  await expect(page).toHaveURL(/produtos\/\d+$/);
  await expect(page.getByText('R$ 7,00')).toBeVisible();

  await erp.withoutCount(store);
  await page.goto('/estoque/entradas');
  await page.getByRole('link', { name: 'Nova entrada' }).click();
  await expect(page.getByRole('heading', { name: 'Nova entrada' })).toBeVisible();
  await page.getByRole('combobox', { name: 'Fornecedor' }).fill(`Distribuidora ${c}`);
  await page.getByRole('option', { name: `Distribuidora ${c}` }).click();
  await page.getByRole('combobox', { name: 'Produto da nota' }).fill(`Guaraná ${c}`);
  await page.getByRole('option', { name: `Guaraná ${c}` }).click();
  await page.getByTestId('qtd-0').fill('100');
  await page.getByTestId('preco-0').fill('5');
  await page.getByTestId('desconto').fill('2000');
  await page.getByTestId('frete').fill('4000');
  await page.getByTestId('impostos').fill('3000');
  await page.getByTestId('recuperaveis').fill('6000');
  await page.getByRole('button', { name: 'Concluir entrada' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Concluir entrada' }).click();
  await toast(page, 'Entrada concluída.');
  const bought = await erp.send<{ items: { realTotal: number; netTotal: number }[] }>(
    'get',
    `purchase?companyId=${store.companyId}`,
  );
  expect(bought.items.map((i) => [i.realTotal, i.netTotal])).toEqual([[550, 490]]);

  // O markup é definido na Gestão: a categoria herda do departamento até ter o seu.
  await page.goto('/gestao/markup');
  await page.getByRole('button', { name: `Mudar markup de Mercearia ${c}` }).click();
  await page.getByTestId('markup').fill('30');
  await page.getByRole('button', { name: 'Salvar markup' }).click();
  await expect(
    page.getByRole('row', {
      name: new RegExp(`Refrigerantes ${c} Categoria 30,0% herda de Mercearia ${c} R\\$ 13,00`),
    }),
  ).toBeVisible();
  await page.getByRole('button', { name: `Mudar markup de Refrigerantes ${c}` }).click();
  await page.getByTestId('markup').fill('50');
  await page.getByRole('button', { name: 'Salvar markup' }).click();
  await expect(
    page.getByRole('row', { name: new RegExp(`Refrigerantes ${c} Categoria 50,0% R\\$ 15,00`) }),
  ).toBeVisible();

  // Renomear no Catálogo não pode apagar o markup.
  await page.goto('/catalogo/categorias');
  await page.getByRole('button', { name: `Mais ações de Refrigerantes ${c}` }).click();
  await page.getByRole('menuitem', { name: 'Editar' }).click();
  await page.getByLabel('Nome').fill(`Refris ${c}`);
  await page.getByRole('button', { name: 'Salvar' }).click();
  await expect(page.getByRole('button', { name: `Refris ${c}`, exact: true })).toBeVisible();

  await page.goto('/gestao/precos');
  await page.getByLabel('Buscar').fill(`Guaraná ${c}`);
  await page.getByLabel('Buscar').press('Enter');
  await page.getByLabel('Só abaixo do recomendado').check();
  await expect(page.getByRole('row', { name: /R\$ 7,35/ })).toBeVisible();
  await page.getByRole('button', { name: `Mudar preço de Guaraná ${c}` }).click();
  await page.getByRole('button', { name: 'Usar este valor' }).click();
  await page.getByRole('button', { name: 'Salvar preço' }).click();
  await expect(page.getByText('Nenhum preço abaixo do recomendado.')).toBeVisible();
});

test('edita e exclui um produto', async ({ page, erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Café', { price: 20, stock: 3, cost: 10 });
  await enter(page, store, '/catalogo/produtos');
  await page.getByLabel('Buscar').fill(item.barcode);
  await page.getByLabel('Buscar').press('Enter');
  await page.getByRole('link', { name: item.name, exact: true }).click();
  await page.getByLabel('Nome').fill(`${item.name} forte`);
  await page.getByRole('button', { name: 'Salvar produto' }).click();
  await toast(page, 'Produto salvo.');
  await expect(page.getByText('R$ 20,00')).toBeVisible();
  // Custo e margem não aparecem no Catálogo.
  await expect(page.getByText(/Custo|Margem/)).toHaveCount(0);
  await page.getByRole('link', { name: 'Mudar na Gestão' }).click();
  await page.getByLabel('Buscar').fill(`${item.name} forte`);
  await page.getByLabel('Buscar').press('Enter');
  await page.getByRole('button', { name: `Mudar preço de ${item.name} forte` }).click();
  await page.getByTestId('markup').fill('12,5');
  await page.getByRole('button', { name: 'Salvar markup' }).click();
  await expect(page.getByRole('row', { name: /R\$ 11,25.*markup 12,5% do produto/ })).toBeVisible();
  await page.goto(`/catalogo/produtos/${item.id}`);
  await expect(page.getByRole('heading', { name: `${item.name} forte` })).toBeVisible();
  await page.getByRole('button', { name: 'Excluir produto' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Excluir produto' }).click();
  await toast(page, 'Produto excluído.');
  await page.getByLabel('Buscar').fill(item.barcode);
  await page.getByLabel('Buscar').press('Enter');
  await expect(page.getByText('Nenhum produto com esse filtro.')).toBeVisible();
});

test('ajusta o estoque e transfere para a filial', async ({ page, erp }) => {
  const store = await erp.store();
  const item = await erp.product(store, 'Sabão', { price: 5 });
  await enter(page, store, '/configuracoes/lojas');
  await page.getByRole('button', { name: 'Nova loja' }).click();
  await page.getByLabel('Nome').fill(`Filial ${store.code}`);
  await page.getByLabel('Matriz').selectOption({ label: store.companyName });
  await page.getByRole('button', { name: 'Salvar loja' }).click();
  await toast(page, 'Loja salva.');

  await page.goto('/estoque');
  await page.getByRole('button', { name: 'Ajustar estoque' }).click();
  await page.getByRole('combobox', { name: 'Produto do ajuste' }).fill(item.name);
  await page.getByRole('option', { name: item.name }).click();
  await page.getByTestId('ajuste-quantidade').fill('10');
  await page.getByTestId('ajuste-custo').fill('300');
  await page.getByLabel('Motivo').fill('Contagem inicial');
  await page.getByRole('button', { name: 'Salvar ajuste' }).click();
  await expect(page.getByRole('row', { name: new RegExp(`${item.name}.* 10 `) })).toBeVisible();

  await page.getByRole('link', { name: 'Transferências' }).click();
  await page.getByRole('button', { name: 'Nova transferência' }).click();
  const form = page.getByRole('dialog', { name: 'Nova transferência' });
  await form.getByLabel('Para').selectOption({ label: `Filial ${store.code}` });
  await form.getByRole('combobox', { name: 'Produto da transferência' }).fill(item.name);
  await form.getByRole('option', { name: item.name }).click();
  await form.getByLabel(`Quantidade de ${item.name}`).fill('4');
  await form.getByRole('button', { name: 'Criar transferência' }).click();
  await page.getByRole('button', { name: 'Enviar', exact: true }).click();
  await page.getByRole('button', { name: 'Confirmar recebimento' }).click();
  await expect(page.getByRole('dialog').getByText('Recebida', { exact: true })).toBeVisible();
  expect(await erp.stock(store, item)).toBe(6);
  await page.getByRole('button', { name: 'Fechar janela' }).click();

  await page.getByRole('link', { name: 'Saldos', exact: true }).click();
  await page.getByRole('tab', { name: 'Movimentações' }).click();
  await expect(page.getByRole('row', { name: /Transferência enviada -4/ })).toBeVisible();
});

test('fornecedor, perfil, usuário e dados fiscais', async ({ page, erp }) => {
  const store = await erp.store(),
    c = store.code;
  await enter(page, store, '/estoque/fornecedores');
  await page.getByRole('button', { name: 'Novo fornecedor' }).click();
  await page.getByLabel('Nome').fill(`Atacado ${c}`);
  await page.getByLabel('CNPJ').fill('11222333000180');
  await page.getByLabel('Telefone').fill('1133334444');
  await page.getByLabel('E-mail').fill('b@exemplo.com');
  await page.getByRole('button', { name: 'Salvar fornecedor' }).click();
  await toast(page, /CNPJ/);
  await page.getByLabel('CNPJ').fill(cnpj());
  await page.getByRole('button', { name: 'Salvar fornecedor' }).click();
  await toast(page, 'Fornecedor salvo.');
  await page.getByRole('button', { name: `Mais ações de Atacado ${c}` }).click();
  await page.getByRole('menuitem', { name: 'Desativar' }).click();
  await expect(page.getByText(`Atacado ${c}`)).toHaveCount(0);

  await page.goto('/configuracoes/perfis');
  await page.getByRole('button', { name: 'Novo perfil' }).click();
  await page.getByLabel('Nome do perfil').fill(`Gerente ${c}`);
  await page.getByRole('button', { name: 'Salvar perfil' }).click();
  await expect(page.getByRole('rowheader', { name: `Gerente ${c}`, exact: true })).toBeVisible();

  await page.getByRole('link', { name: 'Logins' }).click();
  await page.getByRole('button', { name: 'Novo login' }).click();
  const form = page.getByRole('dialog');
  await form.getByLabel('Nome').fill(`Bia ${c}`);
  await form.getByLabel('Login').fill(`bia${c}`);
  await form.getByLabel('Senha').fill('senha-de-teste');
  await form.getByLabel('Loja').selectOption({ label: store.companyName });
  await form.getByLabel('Perfil').selectOption({ label: `Gerente ${c}` });
  await form.getByRole('button', { name: 'Salvar login' }).click();
  await expect(page.getByText(`${store.companyName}: Gerente ${c}`)).toBeVisible();
  await page.getByRole('button', { name: `Bia ${c}`, exact: true }).click();
  await page.getByLabel(`Perfil em ${store.companyName}`).selectOption({ label: `Perfil ${c}` });
  await toast(page, 'Perfil alterado.');
  await page.getByLabel('Senha').fill('outra-senha');
  await page.getByRole('button', { name: 'Trocar senha' }).click();
  await toast(page, 'Senha trocada.');
  await page.getByRole('button', { name: 'Fechar janela' }).click();

  await page.getByRole('link', { name: 'Lojas' }).click();
  // A lista é paginada e os outros testes criam lojas: a deste pode estar adiante.
  const actions = page.getByRole('button', { name: `Mais ações de ${store.companyName}` });
  // Primeiro a tela de Lojas: antes disso a tabela na tela ainda é a de Logins.
  await expect(page.getByRole('heading', { name: 'Lojas', level: 1 })).toBeVisible();
  await expect(page.getByRole('row').nth(1)).toBeVisible();
  while (!(await actions.isVisible())) {
    const next = page.getByRole('button', { name: 'Próxima' });
    const first = await page.getByRole('row').nth(1).innerText();
    await next.click();
    await expect(page.getByRole('row').nth(1)).not.toHaveText(first, { useInnerText: true });
  }
  await actions.click();
  await page.getByRole('menuitem', { name: 'Dados fiscais' }).click();
  for (const [label, value] of [
    ['Razão social', 'Loja LTDA'],
    ['Inscrição estadual', 'ISENTO'],
    ['CEP', '01001000'],
    ['Rua', 'Rua A'],
    ['Número', '10'],
    ['Bairro', 'Centro'],
    ['Cidade', 'São Paulo'],
    ['Estado (sigla)', 'SP'],
    ['Código IBGE da cidade', '3550308'],
  ])
    await page.getByLabel(label, { exact: true }).fill(value);
  await page.getByRole('button', { name: 'Salvar dados fiscais' }).click();
  await toast(page, 'Dados fiscais salvos.');
  await expect(
    page.getByRole('row', { name: new RegExp(`${store.companyName}.*Preenchidos`) }),
  ).toBeVisible();
});

test('relatórios, CSV, resumo, caixas e devoluções', async ({ page, erp }) => {
  const store = await erp.store();
  const session = await erp.openRegister(store);
  const a = await erp.product(store, 'Bolo', { price: 30, stock: 10, cost: 15 });
  const b = await erp.product(store, 'Pão', { price: 10, stock: 10, cost: 8 });
  const order = await erp.sale(store, a, 3);
  await erp.sale(store, b, 1);
  await enter(page, store, '/gestao');
  await expect(page.getByText('R$ 100,00').first()).toBeVisible();

  await page.getByRole('link', { name: 'Relatórios' }).click();
  // O resumo também tem um campo Loja: espera a tela de relatórios.
  await expect(page.getByRole('heading', { name: 'Relatórios' })).toBeVisible();
  await page.getByLabel('Loja').selectOption({ label: store.companyName });
  await expect(page.getByTestId('faturamento')).toHaveText('R$ 100,00');
  await expect(
    page.getByRole('row', {
      name: new RegExp(`${a.name} 3 75,0% R\\$ 90,00 90,0% R\\$ 45,00 R\\$ 45,00 50,0% 100,0%`),
    }),
  ).toBeVisible();
  const [file] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('link', { name: 'Baixar para o Excel' }).click(),
  ]);
  expect(file.suggestedFilename()).toBe('vendas.csv');

  await page.getByRole('tab', { name: 'Curva ABC' }).click();
  await expect(page.getByRole('row', { name: new RegExp(`${a.name}.* A$`) })).toBeVisible();
  await page.getByRole('tab', { name: 'Estoque e custos' }).click();
  await page.getByLabel('Agrupar por').selectOption({ label: 'Produto' });
  await expect(
    page.getByRole('row', { name: new RegExp(`${a.name} 7 R\\$ 105,00`) }),
  ).toBeVisible();

  await page.goto('/vendas/caixas');
  await page.getByRole('link', { name: `Caixa ${session.id}`, exact: true }).click();
  await expect(page.getByText('O caixa ainda está aberto.')).toBeVisible();
  await page.getByRole('button', { name: 'Fechar janela' }).click();

  const detail = await erp.send<{ items: { id: number }[] }>('get', `order/${order.id}`);
  const back = await erp.send('post', 'devolution', {
    orderId: order.id,
    companyId: store.companyId,
    userId: store.userId,
    reason: 'Troca',
    items: [{ orderItemId: detail.items[0].id, quantity: 1 }],
  });
  await page.getByRole('link', { name: 'Devoluções' }).click();
  await page.getByRole('link', { name: `Devolução ${back.id}`, exact: true }).click();
  await page.getByRole('button', { name: 'Cancelar devolução' }).click();
  await page
    .getByRole('dialog', { name: 'Cancelar a devolução?' })
    .getByRole('button', { name: 'Cancelar devolução' })
    .click();
  await toast(page, 'Devolução cancelada.');
});

test('no celular, os módulos vêm logo depois do vendido e "Para resolver" mostra três', async ({
  page,
  erp,
}) => {
  const store = await erp.store();
  await erp.openRegister(store);
  const sold = await erp.product(store, 'Vendido', { price: 7, stock: 5 });
  await erp.sale(store, sold, 1);
  // Sem preço: mais um aviso, além dos três de venda bloqueada.
  await erp.product(store, 'Sem preco');
  for (const name of ['Um', 'Dois', 'Tres', 'Quatro']) {
    const item = await erp.product(store, name, { price: 5 });
    await erp.send('put', `product/${item.id}/blocks/Sale`, {
      allCompanies: false,
      companyIds: [store.companyId],
      reason: 'Recolhimento',
      userId: store.userId,
    });
  }
  await page.setViewportSize({ width: 390, height: 844 });
  await enter(page, store, '/inicio');

  const todos = page.locator('app-home-todos');
  await expect(todos.getByRole('listitem')).toHaveCount(3);
  const top = async (text: string) =>
    (await page.getByText(text, { exact: true }).boundingBox())!.y;
  expect(await top('Vendido hoje')).toBeLessThan(await top('Módulos'));
  expect(await top('Módulos')).toBeLessThan(await top('Para resolver'));
  const folder = process.env['PASTA_FOTOS'];
  if (folder) {
    await page.screenshot({ path: `${folder}/9-inicio-celular.png` });
    await page.setViewportSize({ width: 390, height: 1500 });
    await page.screenshot({ path: `${folder}/9b-inicio-celular-inteiro.png` });
    await page.setViewportSize({ width: 390, height: 844 });
  }

  await todos.getByRole('button', { name: 'Ver todos' }).click();
  expect(await todos.getByRole('listitem').count()).toBeGreaterThan(3);

  // No computador continua como era: a lista inteira, ao lado dos números e acima dos módulos.
  await page.setViewportSize({ width: 1280, height: 800 });
  await expect(todos.getByRole('button', { name: 'Ver todos' })).toHaveCount(0);
  expect(await top('Para resolver')).toBeLessThan(await top('Módulos'));
});
