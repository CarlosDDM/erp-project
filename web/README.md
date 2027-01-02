# Telas do ERP

Angular 22. Três projetos independentes, um para cada serviço:

- **`gerencial`**: a tela inicial, Vendas, Catálogo, Estoque, Gestão e Integrações, e Configurações no topo.
- **`pdv`**: venda e caixa do operador, com entrada própria.
- **`conferencia`**: a contagem da mercadoria que chegou, no celular ou coletor, com entrada própria.

Cada um tem o próprio `package.json`, o próprio schema (só da API dele), os próprios testes e o próprio
`npm start`: instala, compila, testa e publica sem os outros dois na máquina. O que é comum é o pacote
[`comum`](comum/README.md) (`@erp/comum`). Nenhum projeto importa de outro.

Cada tela é entregue pelo seu serviço (`src/Erp.Api`, `src/Erp.Pdv.Api` e `src/Erp.Conferencia.Api`), na raiz do
próprio endereço, e cada uma funciona com os outros parados. Nenhuma tela leva à outra.

## Desenvolver

Com o banco atualizado, as APIs na raiz do repositório e a tela na pasta dela:

| Serviço     | API (na raiz)                                  | Porta | Tela (`npm start` em) | Porta |
| ----------- | ---------------------------------------------- | ----- | --------------------- | ----- |
| Gerencial   | `dotnet run --project src/Erp.Api`             | 5121  | `web/gerencial`       | 4200  |
| PDV         | `dotnet run --project src/Erp.Pdv.Api`         | 5122  | `web/pdv`             | 4203  |
| Conferência | `dotnet run --project src/Erp.Conferencia.Api` | 5123  | `web/conferencia`     | 4202  |

Na primeira vez, `npm ci` na pasta do projeto. Para subir as três telas de uma vez, `node dev.mjs` na raiz do
repositório (opcional). Se a porta estiver em uso, o `npm start` para e diz qual. Outras portas: `WEB_PORT`,
`PDV_WEB_PORT`, `CONFERENCIA_WEB_PORT`, `GERENCIAL_API_PORT`, `PDV_API_PORT` e `CONFERENCIA_API_PORT`.

As três APIs leem o mesmo `src/Erp.Api/appsettings.json`.

Enquanto não há login, a entrada só pergunta a loja e o operador, sem senha. Não use em uma loja de verdade.

## Testes de tela

Ficam no Edge, com os três serviços e um PostgreSQL temporário; não usam o seu banco. Os que abrem telas ou param
serviços de mais de um lado estão em `tests/e2e`; os de um serviço só, na pasta `e2e` do projeto dele. Na
primeira vez, `npm ci` nos três projetos e em `tests/e2e`. `npm run e2e` em `tests/e2e` gera as três telas e roda
tudo; na pasta de um projeto, roda só os dele.

Quando um teste falha, `tests/e2e/test-results/<teste>/servicos.log` guarda a saída dos serviços e os pedidos
que ficaram sem resposta. A próxima execução apaga a pasta: copie antes o que for analisar.

## Navegação

- `/inicio` (no Gerencial) é a tela inicial: o vendido hoje, os caixas abertos, "Para resolver" e um bloco por módulo permitido, com um aviso só quando há o que fazer. Loja nova vê os primeiros passos. Quem tem um módulo só vai direto para ele ao entrar.
- No celular a ordem é: vendido hoje, módulos, "Para resolver" com três linhas e "Ver todos", e os caixas abertos.
- "Para resolver" junta as linhas de cada módulo (`module-todos.service.ts`, em cada módulo do Gerencial), carregadas à parte: a falha de um não esconde as dos outros. As regras ficam em `gerencial/src/app/shared/todo`, também usadas no Resumo da Gestão.
- **Configurações** (`/configuracoes`, antes `/cadastros`) abre pelo botão do topo: lojas, logins, perfis e opções.
- Dentro de um módulo, o menu mostra só as telas dele e "Todos os módulos". No celular abre por botão.
- "Sair do PDV" volta à entrada do próprio PDV. O que o navegador guarda (operador, venda em andamento, lançamento a conferir) é de cada endereço, e a venda é guardada por operador.
- O registro aberto em janela fica no endereço (`?venda=12`), e o voltar do navegador a fecha.

## Identidade visual

- Fundo cinza claro, superfícies brancas, linhas finas e um azul para ação. Vermelho é problema, verde é resultado bom e o amarelo aparece só no total do PDV. As cores ficam em `comum/src/styles.css`.
- IBM Plex Sans, embutida (sem rede). Sem caixa alta nos rótulos.
- Cada departamento tem uma cor, a mesma em todas as telas (`comum/src/catalog/departments.ts`), sempre ao lado do nome.
- Listas: tabela com linha de 48 px; no celular viram blocos (classe `list` e `m-title`, `m-value`, `m-sub`, `m-tag`, `m-menu`). A linha abre o registro (`uiRow`) e ações raras ficam no menu `⋯`.
- Produto com foto mostra a foto; sem foto, só o texto.

## PDV

As opções do caixa, em Configurações, Opções, valem para todas as lojas, e cada loja pode ter uma exceção. As duas começam desligadas:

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
e em caixas, fecha o múltiplo. Reduzir e retirar nunca são recusados. Vale também nas Integrações, e não na entrada
de mercadoria, no ajuste ou na transferência.

No programa instalado (opcional, em `desktop/`; veja `docs/pdv-instalado.md`), **Imprimir** manda o cupom direto para a impressora; no navegador, abre a janela de impressão.

Na tela de venda, F4 a F7 não chegam ao navegador. Cartão e Pix pedem uma confirmação; em dinheiro, o valor exato ou uma nota finalizam de uma vez.

## Entrada de mercadoria

Substitui o antigo "Registrar compra". No Gerencial, em **Estoque, Entradas** (`/estoque/entradas`), lança-se a nota do fornecedor (número, série, datas, frete, desconto, IPI e ICMS-ST, impostos recuperáveis e itens em unidades, caixas ou fardos). Frete, desconto e impostos são divididos entre os itens na proporção do valor de cada um, fechando nos centavos. As compras antigas continuam na lista, em **Compras sem nota**.

A nota é um **Rascunho** até ser mandada conferir (**Aguardando conferência**). Finalizada a contagem, fica **Conferida** ou **Com divergência**; depois de resolvidas as diferenças, é concluída (**Concluída**). Antes de concluir pode ser cancelada (**Cancelada**); depois, só estornada (**Estornada**). O estoque e o custo só mudam ao concluir, uma vez. A opção **Conferir a mercadoria antes de entrar no estoque** (Configurações, Opções) começa ligada, vale para todas as lojas e cada loja pode ter uma exceção. Desligada, o rascunho pode ser concluído direto.

Na **Conferência**, a pessoa escolhe a loja e o nome, vê as notas a conferir daquela loja e conta. A tela não mostra preço, custo, quantidade da nota nem diferença, e funciona com o Gerencial parado. Leitura sem resposta fica guardada no aparelho e é enviada de novo sem somar duas vezes; duas pessoas contando a mesma nota somam. Código desconhecido vira item não identificado, resolvido no Gerencial. **Pedir nova contagem** guarda a anterior.

Quando há falta ou avaria, a nota mostra **Cobrar do fornecedor**: o valor pelo preço da nota, com o desconto e os impostos somados, sem o frete.

### Estorno e custo médio

O estorno só é feito se todos os produtos da nota têm saldo suficiente; senão é recusado, dizendo quais faltam. Ele cria o movimento **Estorno de entrada** e não apaga nada.

Exemplo: havia 10 unidades a R$ 4,00 e a nota deu entrada em 10 a R$ 7,00, ficando 20 a R$ 5,50.

- **Sem outra entrada do produto depois**, a média volta a ser a de antes da nota, mesmo com vendas no meio: vendidas 5, o estorno deixa 5 unidades a R$ 4,00.
- **Com outra entrada depois**, sai da média o que a nota tinha somado: (saldo × média − unidades × custo da nota) ÷ (saldo − unidades). Entrando mais 20 a R$ 10,00, ficam 40 a R$ 7,75, e o estorno dá (40 × 7,75 − 10 × 7,00) ÷ 30 = R$ 8,00.

Se a conta não der um custo positivo, ou não sobrar saldo, a média fica como está.

## Organização

| Pasta          | Conteúdo                                                                             |
| -------------- | ------------------------------------------------------------------------------------ |
| `comum`        | O pacote `@erp/comum`: acesso à API, formatos, componentes visuais e telas repetidas |
| `comum-testes` | Só roda os testes do pacote comum                                                    |
| `gerencial`    | `shell` (entrada, tela inicial e menu), `modules` e `shared`                         |
| `pdv`          | Por tipo: `pages`, `components`, `layout` e `services`                               |
| `conferencia`  | Por tipo: `pages` e `services`                                                       |

Em cada projeto, `core/api` tem o schema da API dele e o cliente tipado por esse schema.

Os módulos do Gerencial são separados em pastas por assunto; as regras estão em
[`gerencial/README.md`](gerencial/README.md).

O módulo Integrações recebe pedidos de fora (lojas virtuais e vendedores) pela API do Gerencial, que também os processa em segundo plano. Veja `docs/integracoes.md`.

Na loja, cada API entrega as próprias telas. Para publicar no IIS, veja `docs/iis.md`; o `src/Erp.Api/Dockerfile` gera as três imagens.
