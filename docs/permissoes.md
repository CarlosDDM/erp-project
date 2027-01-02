# Permissões por usuário

Decisão: cada usuário terá uma permissão e verá só os módulos liberados para ele.

## Situação

- **Telas: prontas.** `web/comum/src/core/access.ts` é o único ponto que decide quais módulos a pessoa abre. O módulo sem permissão some da tela de módulos, o endereço digitado não abre, o código dele não é baixado e o aviso dele não é consultado.
- **Regra real: falta.** Ainda não há login, então hoje todo operador vê tudo.
- **APIs: falta.** As três aceitam qualquer chamada, de qualquer pessoa. Separar o PDV e a Conferência do Gerencial limita o que cada endereço faz, mas não identifica quem chama.

## Regras para quando fizermos o login

1. **Quem protege é a API.** Cada endpoint confere o usuário, a permissão e a loja, e recusa o que não for permitido. Esconder tela ou endereço não é segurança: qualquer pessoa pode chamar a API direto.
2. O usuário vem do login, nunca do `userId` enviado na chamada.
3. O login devolve os módulos liberados, e `access.ts` passa a usar essa lista.
4. Custo e lucro não saem da API para quem não pode vê-los, mesmo dentro de um módulo liberado.
5. Registro de outra loja responde 404, como se não existisse.

## Serviços

São três sites, cada um com o seu endereço: o PDV, a Conferência e o Gerencial, este com os demais módulos. O PDV não tem rota de custo, lucro, relatório nem cadastro, e só lê as opções do caixa da loja dele.

A Conferência não mostra preço, custo, quantidade da nota nem diferença, e não tem rota de cadastro, relatório ou devolução. Ela entrega só o necessário para contar: lojas e operadores da entrada, as notas a conferir (fornecedor, número e chegada), a busca de produtos pelo nome ou código e o que já foi contado.

## Módulos

| Módulo        | Endereço         | Conteúdo                                                                   |
| ------------- | ---------------- | -------------------------------------------------------------------------- |
| PDV           | site próprio     | Venda e caixa do operador                                                  |
| Conferência   | site próprio     | Contagem da mercadoria que chegou                                          |
| Vendas        | `/vendas`        | Vendas, devoluções e caixas                                                |
| Catálogo      | `/catalogo`      | Produtos, fotos, categorias, bloqueios e preço atual, sem custo nem margem |
| Estoque       | `/estoque`       | Saldos, entradas de mercadoria, transferências e fornecedores              |
| Gestão        | `/gestao`        | Preços, custos, markup, lucro e relatórios                                 |
| Configurações | `/configuracoes` | Lojas, logins, perfis e opções do caixa                                    |
| Integrações   | `/integracoes`   | Pedidos recebidos de fora e canais (chaves e segredos)                     |

A tela inicial mostra o vendido hoje e os caixas abertos só para quem abre Vendas ou Gestão, e "Para resolver" só dos módulos permitidos.

Cada módulo é aberto pela tela de módulos e o menu dele não leva a outro. Atalhos pontuais (por exemplo "Mudar preço" no Resumo) só aparecem para quem tem o módulo de destino.

## Integrações

- A entrada dos outros serviços (`/api/integracao/`) já é protegida: exige a chave do canal ou, no WooCommerce, a assinatura do corpo.
- A administração (`/api/SalesChannel` e `/api/InboundOrder`) não tem login, como o resto do sistema. Quem alcança essas rotas cria canal, troca chave e vê dados de compradores: não as deixe acessíveis pela internet (veja `docs/integracoes.md`).
- Quando houver login, este módulo pede permissão própria: ver pedidos e mexer em canais podem ficar com pessoas diferentes.

## Proposta de perfis, ainda não confirmada

| Perfil        | Módulos                                          |
| ------------- | ------------------------------------------------ |
| Operador      | PDV                                              |
| Conferente    | Conferência, só das suas lojas                   |
| Gerente       | PDV, Vendas, Estoque e Gestão, só das suas lojas |
| Administrador | Todos, e só ele com Integrações                  |
