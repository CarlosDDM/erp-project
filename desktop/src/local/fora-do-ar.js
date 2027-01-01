const field = (id) => document.getElementById(id);

async function refresh() {
  const { configuracao, motivo } = await window.programa.estado();
  field('endereco').textContent = configuracao.endereco;
  if (motivo) field('motivo').textContent = motivo;
}

field('tentar').addEventListener('click', async () => {
  const button = field('tentar');
  button.disabled = true;
  button.textContent = 'Tentando…';
  const result = await window.programa.tentar();
  if (result.ok) return;
  button.disabled = false;
  button.textContent = 'Tentar de novo';
  field('motivo').textContent = result.message;
});
field('configurar').addEventListener('click', () => window.programa.configurar());
refresh().then(() => field('tentar').focus());
setInterval(refresh, 2000);
