# PDV instalado no computador (opcional)

O PDV continua funcionando no navegador, igual. Este programa para Windows abre a mesma tela, carregada do servidor da loja, com o cupom sem janela de impressão. Ele não tem regra, banco nem cópia das telas: **atualizar o servidor atualiza a tela**, e sem o servidor não se vende.

O código fica em `desktop/`, separado do `web/`. Em desenvolvimento, a tela do PDV fica em `http://localhost:4203` (`npm start` em `web/pdv`).

## Gerar o instalador

Na máquina de desenvolvimento, com Node 22.12 ou mais novo e internet (na primeira vez o Electron e o NSIS são baixados):

```powershell
cd desktop
npm ci
npm run dist
```

Saem `desktop/dist/Instalar-ERP-PDV-<versão>.exe` (cerca de 108 MB, Windows 64 bits) e, ao lado, `win-unpacked/`, o programa sem instalar. Nada em `dist/` vai para o Git. Para lançar uma versão nova, aumente `version` em `desktop/package.json`.

## Instalar

Copie o `.exe` para o computador do caixa e abra. A instalação é só para o usuário do Windows que a fez, não pede administrador, cria o atalho **ERP PDV** e abre o programa.

**Aviso do Windows:** o instalador não tem assinatura digital. O SmartScreen mostra "O Windows protegeu o computador"; clique em **Mais informações** e **Executar assim mesmo**. Faça isso só com o arquivo que veio de quem cuida do sistema. Antivírus e políticas da empresa podem barrar um programa sem assinatura; o Controle de Aplicativo Inteligente do Windows 11, quando ligado, barra sem oferecer a opção.

## Configurar

Na primeira abertura, o programa pede o **endereço do PDV**, o mesmo que se digita no navegador do caixa (por exemplo `http://servidor:8081`). Sem `http://` ou `https://`, vale `http://`. Ele só guarda o endereço depois de confirmar que o servidor responde em `/api/status` e que é o PDV, e não o Gerencial.

Para mudar depois: menu **Programa, Configurações** (ou `Ctrl` + `,`).

| Opção                     | O que faz                                                                                       |
| ------------------------- | ----------------------------------------------------------------------------------------------- |
| Endereço do PDV           | De onde a tela é carregada                                                                      |
| Impressora do cupom       | A padrão do Windows ou uma específica                                                           |
| Largura da bobina         | 80 mm ou 58 mm                                                                                  |
| Abrir em tela cheia       | `F11` sai e volta                                                                               |
| Abrir junto com o Windows | Entra na inicialização do usuário. Se for desativado no Gerenciador de Tarefas, o Windows vence |

Atalhos do programa: `Ctrl+,` configurações, `Ctrl+R` recarregar a tela, `F11` tela cheia, `Ctrl` com `+`, `-` e `0` para o tamanho. As teclas do PDV (`F2` e `F4` a `F8`) chegam à tela; `F5` é Pix, não recarrega.

### Trocar o endereço

**Termine antes a venda em andamento** e resolva o que estiver em "Conferir de novo". O que o PDV guarda no computador (operador, venda em andamento, lançamento a conferir) é de cada endereço: em outro endereço nada disso aparece, mesmo que seja o mesmo servidor por outro nome ou porta. Voltando ao endereço antigo, reaparece.

## Cupom

O botão **Imprimir** manda o cupom direto para a impressora escolhida, sem janela, no comprimento do próprio cupom. Instale antes o driver da impressora no Windows e confira nele o tamanho do papel (80 ou 58 mm) e o corte.

**Ainda não foi testado em uma impressora de verdade**: os testes geram o cupom em PDF. Faça uma venda de teste antes de usar no balcão. Se sair cortado nas laterais, confira o papel configurado no driver.

## Quando o servidor não responde

Ao abrir ou recarregar sem servidor, aparece a tela "Não foi possível abrir o PDV", com **Tentar de novo** e **Configurações**. Ela também tenta sozinha a cada 5 segundos e volta para o PDV quando o servidor responde.

Se o servidor cair com o PDV já aberto, a tela não é trocada: o PDV avisa e pede "Conferir de novo", como no navegador.

## HTTPS com certificado interno

Erro de certificado **não é ignorado**. Se o servidor usa HTTPS com um certificado próprio (autoassinado ou de uma autoridade da empresa), instale o certificado da autoridade em cada computador de caixa, em **Autoridades de Certificação Raiz Confiáveis** (`certmgr.msc` para o usuário, `certlm.msc` para a máquina), e use no endereço o mesmo nome que está no certificado. Feche e abra o programa.

Em `http://`, como no navegador, o que trafega na rede da loja não é cifrado. Prefira HTTPS.

Se o servidor redireciona para outro endereço (por exemplo de `http://` para `https://`), o programa não acompanha: digite o endereço final.

## Atualizar e desinstalar

Não há atualização automática. Tela e regras vêm do servidor; só reinstale quando o programa em si mudar: rode o instalador novo por cima. A configuração é mantida.

Para desinstalar: **Configurações do Windows, Aplicativos, ERP PDV, Desinstalar**. Sai também da inicialização do Windows. A configuração e o que o PDV guardou ficam em `%APPDATA%\ERP PDV`; para apagar tudo, remova essa pasta depois de conferir que não há venda em andamento.

## Segurança

A página do servidor roda isolada (`contextIsolation` e `sandbox`, sem Node). O programa só navega no endereço configurado, não abre outras janelas, não baixa arquivos e nega câmera, microfone, localização, notificações e dispositivos. A única função que a página recebe é imprimir o cupom, e quem pede é conferido. O executável desliga os recursos do Electron que permitiriam rodar outro código por ele.

## Versões e testes

Electron 45 e electron-builder 26, fixados em `desktop/package.json`. O Electron dá suporte às três últimas versões principais, e cada uma dura poucos meses (a 45 até abril de 2027, data prevista): atualize, rode os testes e gere de novo o instalador. Calendário em https://releases.electronjs.org/schedule.

```powershell
cd web/gerencial;      npm ci; npm run build      # os testes usam as telas geradas
cd ../pdv;             npm ci; npm run build
cd ../conferencia;     npm ci; npm run build
cd ../../tests/e2e;    npm ci                     # o servidor de teste
cd ../../desktop;      npm ci; npm test
```

Os testes abrem o programa pelo código, com pasta de dados temporária, contra os dois serviços e um PostgreSQL temporário (portas 5288 a 5293, 5296 e 5297). A impressão é trocada por um PDF e a inicialização do Windows não é tocada. Precisam de uma sessão com tela, porque abrem janelas.

Fora desta versão: gaveta, balança, maquininha, venda sem conexão, assinatura digital e atualização automática.
