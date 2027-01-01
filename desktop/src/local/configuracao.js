const field = (id) => document.getElementById(id);

async function start() {
  const { configuracao, impressoras, versao } = await window.programa.estado();
  const first = !configuracao.endereco;
  field('titulo').textContent = first ? 'Bem-vindo ao PDV' : 'Configurações do PDV';
  field('boas-vindas').hidden = !first;
  field('cancelar').hidden = first;
  field('aviso-troca').hidden = first;
  field('salvar').textContent = first ? 'Conferir e abrir o PDV' : 'Salvar';
  field('versao').textContent = `Versão ${versao}`;

  const printers = [{ nome: '', titulo: 'Impressora padrão do Windows' }, ...impressoras];
  // A escolhida que sumiu continua na lista, para não trocar sem a pessoa ver.
  if (configuracao.impressora && !impressoras.some((p) => p.nome === configuracao.impressora))
    printers.push({
      nome: configuracao.impressora,
      titulo: `${configuracao.impressora} (não encontrada)`,
    });
  field('impressora').replaceChildren(...printers.map((p) => new Option(p.titulo, p.nome)));

  field('endereco').value = configuracao.endereco;
  field('impressora').value = configuracao.impressora;
  field('largura').value = String(configuracao.largura);
  field('telaCheia').checked = configuracao.telaCheia;
  field('abrirComWindows').checked = configuracao.abrirComWindows;
  field('endereco').focus();
}

field('formulario').addEventListener('submit', async (event) => {
  event.preventDefault();
  const button = field('salvar');
  const label = button.textContent;
  button.disabled = true;
  button.textContent = 'Conferindo…';
  field('erro').hidden = true;
  const result = await window.programa.salvar({
    endereco: field('endereco').value,
    impressora: field('impressora').value,
    largura: Number(field('largura').value),
    telaCheia: field('telaCheia').checked,
    abrirComWindows: field('abrirComWindows').checked,
  });
  if (result.ok) return;
  button.disabled = false;
  button.textContent = label;
  field('erro').textContent = result.message;
  field('erro').hidden = false;
  field('erro').scrollIntoView({ block: 'nearest' });
});
field('cancelar').addEventListener('click', () => window.programa.fechar());
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape' && !field('cancelar').hidden) window.programa.fechar();
});
start();
