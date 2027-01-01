// O que o programa guarda e como o endereço digitado é entendido. Sem nada do Electron, para testar sozinho.
const fs = require('node:fs');
const path = require('node:path');

const DEFAULTS = Object.freeze({
  endereco: '',
  telaCheia: false,
  abrirComWindows: false,
  /** Vazio usa a impressora padrão do Windows. */
  impressora: '',
  largura: 80,
});

/**
 * Devolve só a origem (`http://servidor:8081`): é o que o PDV usa para guardar a venda em andamento, e o que o
 * programa deixa navegar. Sem `http://` ou `https://`, vale `http://`. Devolve null quando não é um endereço.
 */
function normalizeAddress(text) {
  if (typeof text !== 'string') return null;
  const typed = text.trim();
  if (!typed || typed.length > 2000 || /\s|\\/.test(typed)) return null;
  let url;
  try {
    url = new URL(/^[a-z][a-z0-9+.-]*:\/\//i.test(typed) ? typed : `http://${typed}`);
  } catch {
    return null;
  }
  if (!['http:', 'https:'].includes(url.protocol) || url.username || url.password || !url.hostname)
    return null;
  return url.origin;
}

/** Aceita só os campos conhecidos, no tipo certo; o resto vira o padrão. */
function sanitize(value) {
  const v = value && typeof value === 'object' ? value : {};
  return {
    endereco: normalizeAddress(v.endereco) ?? DEFAULTS.endereco,
    telaCheia: v.telaCheia === true,
    abrirComWindows: v.abrirComWindows === true,
    impressora: typeof v.impressora === 'string' ? v.impressora.slice(0, 300) : DEFAULTS.impressora,
    largura: v.largura === 58 ? 58 : 80,
  };
}

function read(folder) {
  try {
    return sanitize(JSON.parse(fs.readFileSync(path.join(folder, 'config.json'), 'utf8')));
  } catch {
    return { ...DEFAULTS };
  }
}

/** Grava em um arquivo à parte e troca: uma queda no meio não deixa a configuração pela metade. */
function write(folder, value) {
  const clean = sanitize(value);
  const file = path.join(folder, 'config.json');
  fs.mkdirSync(folder, { recursive: true });
  fs.writeFileSync(`${file}.novo`, JSON.stringify(clean, null, 2));
  fs.renameSync(`${file}.novo`, file);
  return clean;
}

module.exports = { DEFAULTS, normalizeAddress, sanitize, read, write };
