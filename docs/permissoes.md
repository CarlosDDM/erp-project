# Permissões por usuário

Decisão: cada usuário terá uma permissão e verá só os módulos liberados para ele.

## Situação

- **Telas: prontas.** `web/src/app/core/access.ts` é o único ponto que decide quais módulos a pessoa abre. O módulo sem permissão some da tela de módulos, o endereço digitado não abre, o código dele não é baixado e o aviso dele não é consultado.
- **Regra real: falta.** Ainda não há login, então hoje todo operador vê tudo.
- **APIs: falta.** As duas aceitam qualquer chamada, de qualquer pessoa. Separar o PDV do Gerencial limita o que cada endereço faz, mas não identifica quem chama.

## Regras para quando fizermos o login

1. **Quem protege é a API.** Cada endpoint confere o usuário, a permissão e a loja, e recusa o que não for permitido. Esconder tela ou endereço não é segurança: qualquer pessoa pode chamar a API direto.
2. O usuário vem do login, nunca do `userId` enviado na chamada.
3. O login devolve os módulos liberados, e `access.ts` passa a usar essa lista.
4. Custo e lucro não saem da API para quem não pode vê-los, mesmo dentro de um módulo liberado.
5. Registro de outra loja responde 404, como se não existisse.

## Serviços

São dois, no mesmo site: o PDV (`/pdv`) e o Gerencial (`/gerencial`), este com os demais módulos. O PDV não tem rota de custo, lucro, relatório nem cadastro.

## Módulos

| Módulo | Endereço | Conteúdo |
|---|---|---|
| PDV | `/pdv` | Venda e caixa do operador |
| Vendas | `/gerencial/vendas` | Vendas, devoluções e caixas |
| Catálogo | `/gerencial/catalogo` | Produtos, fotos, categorias, bloqueios e preço atual, sem custo nem margem |
| Estoque | `/gerencial/estoque` | Saldos, compras, transferências e fornecedores |
| Gestão | `/gerencial/gestao` | Preços, custos, markup, lucro e relatórios |
| Cadastros | `/gerencial/cadastros` | Lojas, logins e perfis |
| Integrações | `/gerencial/integracoes` | Pedidos recebidos de fora e canais (chaves e segredos) |

Cada módulo é aberto pela tela de módulos e o menu dele não leva a outro. Atalhos pontuais (por exemplo "Mudar preço" no Resumo) só aparecem para quem tem o módulo de destino.

## Integrações

- A entrada dos outros serviços (`/gerencial/api/integracao/`) já é protegida: exige a chave do canal ou, no WooCommerce, a assinatura do corpo.
- A administração (`/gerencial/api/SalesChannel` e `/gerencial/api/InboundOrder`) não tem login, como o resto do sistema. Quem alcança essas rotas cria canal, troca chave e vê dados de compradores: não as deixe acessíveis pela internet (veja `docs/integracoes.md`).
- Quando houver login, este módulo pede permissão própria: ver pedidos e mexer em canais podem ficar com pessoas diferentes.

## Proposta de perfis, ainda não confirmada

| Perfil | Módulos |
|---|---|
| Operador | PDV |
| Gerente | PDV, Vendas, Estoque e Gestão, só das suas lojas |
| Administrador | Todos, e só ele com Integrações |
