# Telas do ERP

Angular 22. Duas aplicações, uma para cada serviço, que compartilham o código de `core`, `ui` e `shared`:

- **PDV**: venda e caixa do operador, com entrada própria.
- **Gerencial**: a tela inicial, Vendas, Catálogo, Estoque, Gestão e Integrações, e Configurações no topo.

Cada uma é entregue pelo seu serviço (`src/Erp.Pdv.Api` e `src/Erp.Api`), na raiz do próprio endereço, e um funciona com o outro parado. Nenhuma tela leva à outra.

## Desenvolver

Um terminal para cada comando, na raiz do repositório, com o banco atualizado:

| Comando                                | Porta | O que sobe        |
| -------------------------------------- | ----- | ----------------- |
| `dotnet run --project src/Erp.Api`     | 5121  | API do Gerencial  |
| `dotnet run --project src/Erp.Pdv.Api` | 5122  | API do PDV        |
| `npm start` (nesta pasta)              | 4200  | Tela do Gerencial |
|                                        | 4201  | Tela do PDV       |

Na primeira vez, `npm install`. Abra `http://localhost:4200` (Gerencial) ou `http://localhost:4201` (PDV); cada tela passa as chamadas de `/api` para a API dela. Outras portas: `WEB_PORT`, `PDV_WEB_PORT`, `GERENCIAL_API_PORT` e `PDV_API_PORT`.

As duas APIs leem o mesmo `src/Erp.Api/appsettings.json`.

Enquanto não há login, a entrada só pergunta a loja e o operador, sem senha. Não use em uma loja de verdade.

## Comandos

| Comando         | O que faz                                                                                       |
| --------------- | ----------------------------------------------------------------------------------------------- |
| `npm start`     | Telas em desenvolvimento, com atualização automática                                            |
| `npm test`      | Testes de lógica e a separação dos módulos e das aplicações                                     |
| `npm run e2e`   | Testes de tela no Edge, com os dois serviços e um PostgreSQL temporário. Não usa o seu banco    |
| `npm run api`   | Atualiza os tipos depois de uma mudança nas APIs, que precisam estar rodando em desenvolvimento |
| `npm run build` | Gera a versão final em `dist/gerencial/browser` e `dist/pdv/browser`                            |

Quando um teste de tela falha, `test-results/<teste>/servicos.log` guarda a saída dos dois serviços e os
pedidos que ficaram sem resposta. A próxima execução apaga a pasta: copie antes o que for analisar.

## Navegação

- `/inicio` (no Gerencial) é a tela inicial: o vendido hoje, os caixas abertos, "Para resolver" e um bloco por módulo permitido, com um aviso só quando há o que fazer. Loja nova vê os primeiros passos. Quem tem um módulo só vai direto para ele ao entrar.
- No celular a ordem é: vendido hoje, módulos, "Para resolver" com três linhas e "Ver todos", e os caixas abertos.
- "Para resolver" junta as linhas de cada módulo (`module-todos.service.ts`), carregadas à parte: a falha de um não esconde as dos outros. As regras ficam em `shared/todo`, também usadas no Resumo da Gestão.
- **Configurações** (`/configuracoes`, antes `/cadastros`) abre pelo botão do topo: lojas, logins, perfis e opções.
- Dentro de um módulo, o menu mostra só as telas dele e "Todos os módulos". No celular abre por botão.
- "Sair do PDV" volta à entrada do próprio PDV. O que o navegador guarda (operador, venda em andamento, lançamento a conferir) é de cada endereço, e a venda é guardada por operador.
- O registro aberto em janela fica no endereço (`?venda=12`), e o voltar do navegador a fecha.

## Identidade visual

- Fundo cinza claro, superfícies brancas, linhas finas e um azul para ação. Vermelho é problema, verde é resultado bom e o amarelo aparece só no total do PDV. As cores ficam em `src/styles.css`.
- IBM Plex Sans, embutida (sem rede). Sem caixa alta nos rótulos.
- Cada departamento tem uma cor, a mesma em todas as telas (`shared/catalog/departments.ts`), sempre ao lado do nome.
- Listas: tabela com linha de 48 px; no celular viram blocos (classe `list` e `m-title`, `m-value`, `m-sub`, `m-tag`, `m-menu`). A linha abre o registro (`uiRow`) e ações raras ficam no menu `⋯`.
- Produto com foto mostra a foto; sem foto, só o texto.

## PDV

As opções em Configurações, Opções, valem para todas as lojas, e cada loja pode ter uma exceção. As duas começam desligadas:

- **Pedir o dinheiro da gaveta ao abrir:** desligada, o caixa abre sozinho na primeira venda, sangria, suprimento, devolução ou cancelamento, na mesma gravação.
- **Contar o dinheiro ao fechar:** desligada, o fechamento só mostra o total recebido por forma de pagamento.

Sem saber quanto há na gaveta (uma das duas desligada), sangria e reembolso não são recusados por falta de dinheiro. O caixa guarda como foi aberto: mudar a opção não muda os que já estão abertos.

| Tecla | Faz                     |
| ----- | ----------------------- |
| F2    | Volta ao campo de busca |
| F4    | Receber em dinheiro     |
| F5    | Receber no Pix          |
| F6    | Receber no débito       |
| F7    | Receber no crédito      |
| F8    | Deixar em espera        |

O PDV desiste de uma consulta em 15 segundos e de uma gravação em 20 (o Gerencial, em 3 minutos; foto, em 5).
Sem resposta, nada é repetido sozinho: a tela relê o que ficou gravado e, se nem isso responder, mostra
"Conferir de novo" e não deixa cobrar antes.

### Embalagens e múltiplos

O cadastro do produto por unidade tem o painel **Caixas e múltiplos**. Uma caixa ou fardo tem nome, unidades, código
de barras e preço opcionais; sem preço próprio, custa o preço da unidade vezes as unidades. O estoque, o custo e os
relatórios continuam em unidades. Na venda, cada embalagem é uma linha à parte da venda avulsa, e as quantidades de
alterar e de "3*código" contam embalagens. Ler o código já diz o que é; tocar no produto ou achá-lo pelo nome abre a
escolha entre unidade e caixa. A embalagem já vendida não é apagada, é desativada.

Com **múltiplo de venda** (de 6 em 6), bipar a unidade soma 6, e o pagamento só passa quando a soma do produto, avulso
e em caixas, fecha o múltiplo. Reduzir e retirar nunca são recusados. Vale também nas Integrações, e não em compra,
ajuste ou transferência.

No programa instalado (opcional, em `desktop/`; veja `docs/pdv-instalado.md`), **Imprimir** manda o cupom direto para a impressora; no navegador, abre a janela de impressão.

Na tela de venda, F4 a F7 não chegam ao navegador. Cartão e Pix pedem uma confirmação; em dinheiro, o valor exato ou uma nota finalizam de uma vez.

## Organização

| Pasta             | Conteúdo                                                                                    |
| ----------------- | ------------------------------------------------------------------------------------------- |
| `src/app/core`    | Acesso à API, operador, formatos e avisos                                                   |
| `src/app/ui`      | Componentes visuais, sem regra de negócio                                                   |
| `src/app/shared`  | Peças e serviços usados nas duas áreas: busca de produto, vendas, devoluções e lojas        |
| `src/app/shell`   | A casca do Gerencial: entrada, tela inicial e moldura com o menu                            |
| `src/app/modules` | Um por pasta: `pdv`, `sales`, `catalog`, `stock`, `management`, `settings` e `integrations` |
| `e2e`             | Testes de tela                                                                              |

O Gerencial começa em `src/main.ts` e `app.routes.ts`; o PDV, em `src/main.pdv.ts` e `pdv.routes.ts`.

### Regras entre módulos

- Um módulo não usa nada de outro. O que serve a mais de um fica em `shared`.
- A casca só conhece o `module.ts` de cada módulo: nome, endereço, menu e como carregar. O resto é baixado ao abrir.
- Nenhuma aplicação leva o código da outra.
- Telas e componentes não chamam a API: usam um serviço (`*.service.ts`), que só existe dentro do módulo.
- Para criar um módulo no Gerencial: uma pasta com `module.ts` e as rotas, uma linha em `shell/modules.ts` e o nome em `core/modules.ts` e `core/access.ts`.
- Quem pode abrir cada módulo é decidido em `core/access.ts`. Veja `docs/permissoes.md`.
- `npm run modulos` confere essas regras e roda junto com `npm test`.

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

O módulo Integrações recebe pedidos de fora (lojas virtuais e vendedores) pela API do Gerencial, que também os processa em segundo plano. Veja `docs/integracoes.md`.

Na loja, cada API entrega as próprias telas. Para publicar no IIS, veja `docs/iis.md`; o `src/Erp.Api/Dockerfile` gera as duas imagens.
