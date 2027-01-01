// Imprime o cupom que está na tela, sem a janela de impressão, no tamanho da bobina escolhida.

// Medidas em milímetros: a bobina, a margem da esquerda e a área que a impressora térmica imprime.
const PAPERS = {
  80: { paper: 80, left: 4, width: 72, font: 13 },
  58: { paper: 58, left: 5, width: 48, font: 11 },
};
const PX_PER_MM = 96 / 25.4;

/** Estilos do cupom no papel. Valem só durante a impressão feita pelo programa. */
const styles = ({ left, width, font }, height) => `
  @media print {
    html, body, app-root {
      height: ${height}mm !important;
      min-height: 0 !important;
      overflow: hidden !important;
    }
    /* A impressora térmica não imprime cinza claro. */
    .print td {
      border-color: #000 !important;
    }
    dialog::backdrop { display: none; }
    .print {
      left: ${left}mm !important;
      width: ${width}mm !important;
      padding: 0 !important;
      border-radius: 0 !important;
      color: #000 !important;
      font-size: ${font}px !important;
      overflow: visible !important;
    }
  }`;

/** Altura do cupom na largura do papel, em milímetros; null quando não há cupom na tela. */
const measure = ({ width, font }) => `(() => {
  const receipt = document.querySelector('.print');
  if (!receipt) return null;
  const before = receipt.getAttribute('style');
  receipt.style.cssText +=
    ';width:${width}mm;max-height:none;padding:0;font-size:${font}px';
  const height = receipt.scrollHeight;
  if (before === null) receipt.removeAttribute('style');
  else receipt.setAttribute('style', before);
  return height;
})()`;

async function printReceipt(contents, { impressora, largura }) {
  const paper = PAPERS[largura];
  const pixels = await contents.executeJavaScript(measure(paper));
  if (!pixels) return { ok: false, message: 'Não há cupom na tela para imprimir.' };

  const printers = await contents.getPrintersAsync();
  if (impressora && !printers.some((p) => p.name === impressora))
    return {
      ok: false,
      message: `A impressora "${impressora}" não foi encontrada. Escolha outra em Programa, Configurações.`,
    };
  if (!printers.length)
    return { ok: false, message: 'Este computador não tem impressora instalada.' };

  // A folga no fim é para o corte do papel.
  const height = Math.ceil(pixels / PX_PER_MM) + 8;
  const key = await contents.insertCSS(styles(paper, height));
  try {
    return await new Promise((resolve) => {
      // Sem resposta do Windows, o botão não pode ficar preso para sempre.
      const timer = setTimeout(
        () =>
          resolve({ ok: false, message: 'A impressora não respondeu. Confira se o cupom saiu.' }),
        60_000,
      );
      contents.print(
        {
          silent: true,
          printBackground: false,
          ...(impressora && { deviceName: impressora }),
          margins: { marginType: 'none' },
          // Em mícrons.
          pageSize: { width: paper.paper * 1000, height: height * 1000 },
        },
        (success, reason) => {
          clearTimeout(timer);
          resolve(
            success
              ? { ok: true }
              : {
                  ok: false,
                  message: /cancel/i.test(reason)
                    ? 'A impressão foi cancelada.'
                    : 'Não foi possível imprimir. Confira se a impressora está ligada e com papel.',
                },
          );
        },
      );
    });
  } finally {
    await contents.removeInsertedCSS(key);
  }
}

module.exports = { printReceipt };
