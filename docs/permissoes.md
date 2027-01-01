# Permissões por usuário

Decisão: cada usuário terá uma permissão e verá só os módulos liberados para ele.

## Situação

- **Telas: prontas.** `web/src/app/core/access.ts` é o único ponto que decide quais módulos a pessoa abre. O módulo sem permissão some da tela inicial, o endereço digitado não abre e o código dele não é baixado.
- **Regra real: falta.** Ainda não há login, então hoje todo operador vê tudo.
- **API: falta.** Ela aceita qualquer chamada, de qualquer pessoa.

## Regras para quando fizermos o login

1. **Quem protege é a API.** Cada endpoint confere o usuário, a permissão e a loja, e recusa o que não for permitido. Esconder tela ou endereço não é segurança: qualquer pessoa pode chamar a API direto.
2. O usuário vem do login, nunca do `userId` enviado na chamada.
3. O login devolve os módulos liberados, e `access.ts` passa a usar essa lista.
4. Custo e lucro não saem da API para quem não pode vê-los, mesmo dentro de um módulo liberado.
5. Registro de outra loja responde 404, como se não existisse.

## Módulos

| Módulo | Endereço | Conteúdo |
|---|---|---|
| PDV | `/pdv` | Venda e caixa do operador |
| Vendas | `/vendas` | Vendas, devoluções e caixas |
| Catálogo | `/catalogo` | Produtos, fotos, categorias e preço atual, sem custo nem margem |
| Estoque | `/estoque` | Saldos, compras, transferências e fornecedores |
| Gestão | `/gestao` | Preços, custos, markup, lucro e relatórios |
| Cadastros | `/cadastros` | Lojas, usuários e perfis |

## Proposta de perfis, ainda não confirmada

| Perfil | Módulos |
|---|---|
| Operador | PDV |
| Gerente | PDV, Vendas, Estoque e Gestão, só das suas lojas |
| Administrador | Todos |
