// A única ligação entre as páginas e o programa. Nada do Electron nem do Node chega à página.
const { contextBridge, ipcRenderer } = require('electron');

if (window.location.protocol === 'erp-pdv:') {
  // Telas do próprio programa: configuração e servidor fora do ar.
  contextBridge.exposeInMainWorld('programa', {
    estado: () => ipcRenderer.invoke('programa:estado'),
    salvar: (settings) => ipcRenderer.invoke('programa:salvar', settings),
    tentar: () => ipcRenderer.invoke('programa:tentar'),
    configurar: () => ipcRenderer.invoke('programa:configurar'),
    fechar: () => ipcRenderer.invoke('programa:fechar'),
  });
} else {
  // A tela do PDV, vinda do servidor: existir já diz que é o programa, e só dá para imprimir o cupom.
  contextBridge.exposeInMainWorld('erpDesktop', {
    printReceipt: () => ipcRenderer.invoke('cupom:imprimir'),
  });
}
