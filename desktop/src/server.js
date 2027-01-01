// Confere se um endereço é o do PDV de uma loja e se ele está respondendo.
const { net } = require('electron');

function get(url) {
  // Um redirecionamento levaria a outro endereço, e o programa só abre o configurado.
  return net.fetch(url, {
    redirect: 'error',
    cache: 'no-store',
    signal: AbortSignal.timeout(8000),
  });
}

function explain(error) {
  const text = String(error?.cause?.message ?? error?.message ?? error);
  if (/ERR_CERT|SSL/i.test(text))
    return 'O certificado deste endereço não é aceito por este computador. Instale o certificado do servidor no Windows (veja o guia de instalação).';
  if (/redirect/i.test(text))
    return 'O servidor manda para outro endereço. Digite o endereço final, de preferência começando com https://.';
  if (/ERR_NAME_NOT_RESOLVED/.test(text))
    return 'Não achei nenhum computador com esse nome. Confira o endereço.';
  return 'O servidor não respondeu. Confira o endereço, se o computador da loja está ligado e a rede.';
}

/** Só a resposta de "estou no ar". */
async function alive(origin) {
  try {
    const response = await get(`${origin}/api/status`);
    const text = await response.text();
    if (response.ok && text.trim() === 'Healthy') return { ok: true };
    return {
      ok: false,
      message:
        response.status >= 500
          ? `O servidor respondeu, mas o sistema não está funcionando (código ${response.status}).`
          : 'Este endereço responde, mas não é o do sistema. Confira o endereço e a porta.',
    };
  } catch (error) {
    return { ok: false, message: explain(error) };
  }
}

/** Antes de guardar um endereço: está no ar e é o PDV, e não o Gerencial ou outra coisa. */
async function check(origin) {
  const status = await alive(origin);
  if (!status.ok) return status;
  try {
    const entry = await get(`${origin}/api/Entry`);
    await entry.arrayBuffer();
    if (entry.ok && entry.headers.get('content-type')?.includes('json')) return { ok: true };
    return {
      ok: false,
      message:
        entry.status >= 500
          ? `O servidor respondeu, mas o PDV não está funcionando (código ${entry.status}).`
          : 'Este endereço não é o do PDV. Confira a porta: a do Gerencial é outra.',
    };
  } catch (error) {
    return { ok: false, message: explain(error) };
  }
}

module.exports = { alive, check };
