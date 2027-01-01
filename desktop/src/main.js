// Casca do PDV: abre a tela do servidor da loja. Nenhuma regra, banco ou cópia de tela fica aqui.
const { app, BrowserWindow, Menu, ipcMain, protocol, session } = require('electron');
const fs = require('node:fs');
const path = require('node:path');
const config = require('./config');
const server = require('./server');
const { printReceipt } = require('./receipt');

const LOCAL = 'erp-pdv:';
const LOCAL_FILES = {
  'configuracao.html': 'text/html',
  'fora-do-ar.html': 'text/html',
  'local.css': 'text/css',
  'configuracao.js': 'text/javascript',
  'fora-do-ar.js': 'text/javascript',
};
const ICON = path.join(__dirname, 'icon.png');
const RETRY_MS = 5000;

// Os testes (e quem quiser uma segunda configuração) apontam outra pasta de dados.
const dataDir = app.commandLine.getSwitchValue('user-data-dir');
if (dataDir) app.setPath('userData', path.resolve(dataDir));
app.setAppUserModelId('erp.pdv');
app.commandLine.appendSwitch('lang', 'pt-BR');
protocol.registerSchemesAsPrivileged([
  { scheme: 'erp-pdv', privileges: { standard: true, secure: true } },
]);

let settings;
let window;
let settingsWindow;
/** Enquanto a tela "fora do ar" está aberta: para onde voltar, o motivo e o próximo teste. */
let offline;
let printing = false;

const local = (page) => `${LOCAL}//local/${page}`;
const originOf = (url) => {
  try {
    return new URL(url).origin;
  } catch {
    return null;
  }
};
const isConfigured = (url) => Boolean(settings.endereco) && originOf(url) === settings.endereco;

function createWindow(options) {
  return new BrowserWindow({
    icon: ICON,
    backgroundColor: '#f3f5f7',
    ...options,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      sandbox: true,
      nodeIntegration: false,
      webviewTag: false,
      // O corretor baixaria dicionários da internet.
      spellcheck: false,
    },
  });
}

function openMain() {
  window = createWindow({
    width: 1280,
    height: 800,
    minWidth: 360,
    minHeight: 500,
    show: false,
    title: 'ERP PDV',
    fullscreen: settings.telaCheia,
  });
  if (!settings.telaCheia) window.maximize();
  window.once('ready-to-show', () => window.show());
  // Também aparece se o servidor demorar a responder.
  setTimeout(() => window?.show(), 3000);

  const contents = window.webContents;
  contents.on('did-fail-load', (_event, code, _text, url, isMainFrame) => {
    // -3 é uma navegação interrompida por outra.
    if (isMainFrame && code !== -3 && isConfigured(url)) showOffline(url);
  });
  contents.on('did-navigate', (_event, url, status) => {
    if (status >= 400 && isConfigured(url)) showOffline(url, { status });
  });
  // O redirecionamento barrado não gera erro de carregamento: sem isto a janela ficaria em branco.
  contents.on('will-redirect', (event) => {
    if (event.isMainFrame && !isConfigured(event.url))
      showOffline(settings.endereco, { elsewhere: true });
  });
  contents.on('did-finish-load', () => contents.focus());
  contents.on('render-process-gone', () => settings.endereco && load(settings.endereco));
  window.on('closed', () => {
    stopRetrying();
    window = null;
    app.quit();
  });

  if (settings.endereco) load(settings.endereco);
  else window.loadURL(local('configuracao.html'));
}

function load(url) {
  stopRetrying();
  // A falha chega por did-fail-load.
  window.loadURL(url).catch(() => {});
}

function stopRetrying() {
  clearTimeout(offline?.timer);
  offline = null;
}

async function showOffline(url, { status, elsewhere } = {}) {
  if (offline) return;
  const current = (offline = { url, message: '' });
  const result = elsewhere
    ? {
        ok: false,
        message:
          'O servidor manda para outro endereço. Nas configurações, digite o endereço final, de preferência começando com https://.',
      }
    : await server.alive(settings.endereco);
  if (offline !== current) return;
  current.message = result.ok
    ? `O servidor está no ar, mas a tela do PDV não abriu${status ? ` (código ${status})` : ''}.`
    : result.message;
  await window.loadURL(local('fora-do-ar.html')).catch(() => {});
  // Redirecionando, tentar sozinho só faria a tela piscar: espera a pessoa.
  if (!elsewhere) schedule(current);
}

function schedule(current) {
  current.timer = setTimeout(async () => {
    const back = await retry();
    if (!back && offline === current) schedule(current);
  }, RETRY_MS);
}

/** Testa o servidor e, se respondeu, volta para onde estava. */
async function retry() {
  const current = offline;
  if (!current) return true;
  const result = await server.alive(settings.endereco);
  if (offline !== current) return true;
  if (!result.ok) {
    current.message = result.message;
    return false;
  }
  load(current.url);
  return true;
}

function openSettings() {
  if (!window) return;
  // Na primeira abertura a configuração já é a própria janela.
  if (!settings.endereco) return;
  if (settingsWindow) return settingsWindow.focus();
  settingsWindow = createWindow({
    parent: window,
    modal: true,
    width: 560,
    height: 720,
    title: 'Configurações do PDV',
    minimizable: false,
    maximizable: false,
  });
  settingsWindow.setMenu(null);
  settingsWindow.on('closed', () => {
    settingsWindow = null;
    window?.webContents.focus();
  });
  settingsWindow.loadURL(local('configuracao.html'));
}

function setOpenAtLogin(openAtLogin) {
  app.setLoginItemSettings({
    openAtLogin,
    name: 'ERP PDV',
    // Rodando do código, o Windows precisa saber qual pasta abrir.
    ...(!app.isPackaged && { args: [app.getAppPath()] }),
  });
}

async function save(input) {
  const next = config.sanitize(input);
  if (!next.endereco)
    return { ok: false, message: 'Digite o endereço do PDV, por exemplo http://servidor:8081' };
  const changed = next.endereco !== settings.endereco;
  // Com o mesmo endereço dá para mudar a impressora mesmo com o servidor fora do ar.
  if (changed) {
    const result = await server.check(next.endereco);
    if (!result.ok) return result;
  }
  const before = settings;
  settings = config.write(app.getPath('userData'), next);
  if (before.abrirComWindows !== settings.abrirComWindows) setOpenAtLogin(settings.abrirComWindows);
  if (before.telaCheia !== settings.telaCheia) window.setFullScreen(settings.telaCheia);
  // Cada endereço tem o seu armazenamento: a venda em andamento de um servidor não aparece em outro.
  if (changed) load(settings.endereco);
  settingsWindow?.close();
  return { ok: true };
}

/** Confere quem está pedindo antes de atender. Só a moldura principal das nossas janelas. */
function handle(channel, allowed, listener) {
  ipcMain.handle(channel, (event, ...args) => {
    const frame = event.senderFrame;
    const owner = [window, settingsWindow].find((w) => w && w.webContents === event.sender);
    if (!owner || !frame || frame !== event.sender.mainFrame || !allowed(frame.url, owner))
      throw new Error('Pedido recusado.');
    return listener(...args);
  });
}
const fromLocal = (url) => url.startsWith(`${LOCAL}//local/`);
const fromPdv = (url, owner) => owner === window && isConfigured(url);

function registerBridge() {
  handle('cupom:imprimir', fromPdv, async () => {
    if (printing) return { ok: false, message: 'Já há um cupom sendo impresso.' };
    printing = true;
    try {
      return await printReceipt(window.webContents, settings);
    } catch {
      return { ok: false, message: 'Não foi possível imprimir o cupom.' };
    } finally {
      printing = false;
    }
  });
  handle('programa:estado', fromLocal, async () => ({
    configuracao: settings,
    impressoras: (await window.webContents.getPrintersAsync()).map((p) => ({
      nome: p.name,
      titulo: p.displayName || p.name,
    })),
    motivo: offline?.message ?? '',
    versao: app.getVersion(),
  }));
  handle('programa:salvar', fromLocal, save);
  handle('programa:tentar', fromLocal, async () => ({
    ok: await retry(),
    message: offline?.message ?? '',
  }));
  handle('programa:configurar', fromLocal, () => openSettings());
  handle('programa:fechar', fromLocal, () => settingsWindow?.close());
}

function secure() {
  // Câmera, microfone, localização, notificações e o resto: nada é liberado.
  session.defaultSession.setPermissionRequestHandler((_contents, _permission, done) => done(false));
  session.defaultSession.setPermissionCheckHandler(() => false);
  session.defaultSession.setDevicePermissionHandler(() => false);
  session.defaultSession.on('will-download', (event) => event.preventDefault());
  // Erro de certificado não é tratado de propósito: o Chromium recusa.

  app.on('web-contents-created', (_event, contents) => {
    const guard = (event) => {
      if (!isConfigured(event.url)) event.preventDefault();
    };
    contents.on('will-navigate', guard);
    contents.on('will-redirect', guard);
    contents.on('will-attach-webview', (event) => event.preventDefault());
    contents.setWindowOpenHandler(() => ({ action: 'deny' }));
  });
}

function menu() {
  // F2 e F4 a F8 são do PDV: nenhum atalho do programa pode usá-los (nem F5 para recarregar).
  return Menu.buildFromTemplate([
    {
      label: 'Programa',
      submenu: [
        { label: 'Configurações…', accelerator: 'Ctrl+,', click: openSettings },
        {
          label: 'Recarregar a tela',
          accelerator: 'Ctrl+R',
          click: () => settings.endereco && load(offline?.url ?? window.webContents.getURL()),
        },
        {
          label: 'Tela cheia',
          accelerator: 'F11',
          click: () => window.setFullScreen(!window.isFullScreen()),
        },
        { type: 'separator' },
        { label: 'Sair', click: () => app.quit() },
      ],
    },
    {
      label: 'Exibir',
      submenu: [
        { label: 'Aumentar', role: 'zoomIn' },
        { label: 'Diminuir', role: 'zoomOut' },
        { label: 'Tamanho normal', role: 'resetZoom' },
      ],
    },
  ]);
}

if (!app.requestSingleInstanceLock()) app.quit();
else {
  app.on('second-instance', () => {
    if (!window) return;
    if (window.isMinimized()) window.restore();
    window.show();
    window.focus();
  });
  app.on('window-all-closed', () => app.quit());
  // A venda em andamento fica no armazenamento da página: grava em disco antes de fechar.
  app.on('before-quit', () => session.defaultSession.flushStorageData());

  app.whenReady().then(() => {
    settings = config.read(app.getPath('userData'));
    protocol.handle('erp-pdv', (request) => {
      const { host, pathname } = new URL(request.url);
      const name = pathname.slice(1);
      if (host !== 'local' || !Object.hasOwn(LOCAL_FILES, name))
        return new Response('', { status: 404 });
      return new Response(fs.readFileSync(path.join(__dirname, 'local', name)), {
        headers: { 'content-type': `${LOCAL_FILES[name]}; charset=utf-8` },
      });
    });
    secure();
    registerBridge();
    Menu.setApplicationMenu(menu());
    openMain();
  });
}
