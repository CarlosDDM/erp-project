# Gerencial

A tela do escritório. Projeto Angular independente: precisa só desta pasta e de `../comum`.

| Comando         | O que faz                                                                |
| --------------- | ------------------------------------------------------------------------ |
| `npm ci`        | Instala                                                                  |
| `npm start`     | Tela em `http://localhost:4200`, com a API em `5121`                     |
| `npm test`      | Testes de lógica e a separação dos módulos                               |
| `npm run build` | Versão final em `dist/browser`                                           |
| `npm run e2e`   | Testes de tela deste serviço (precisa do repositório inteiro)            |
| `npm run api`   | Atualiza `openapi.json` e o schema, com a API rodando em desenvolvimento |

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

## Organização

| Pasta             | Conteúdo                                                                                          |
| ----------------- | ------------------------------------------------------------------------------------------------- |
| `src/app/core`    | O schema da API do Gerencial e o cliente dela                                                     |
| `src/app/shared`  | O que mais de um módulo usa e os outros serviços não: lojas, categorias, caixas e "Para resolver" |
| `src/app/shell`   | A casca: entrada, tela inicial e moldura com o menu                                               |
| `src/app/modules` | Um por pasta: `sales`, `catalog`, `stock`, `management`, `settings` e `integrations`              |

### Dentro de um módulo

Cada módulo é separado em pastas **por assunto**, não por tipo de arquivo. Na raiz do módulo ficam só o
`module.ts`, as rotas e os avisos (`module-status` e `module-todos`).

- `catalog`: `products`, `categories`
- `stock`: `balances`, `receipts`, `transfers`, `suppliers`
- `management`: `overview`, `pricing`, `reports`
- `settings`: `stores`, `logins`, `roles`, `options`
- `integrations`: `orders`, `channels`
- `sales` é pequeno e não tem subpastas.

O que só uma tela usa fica junto dela, e não no `comum`.

### Regras entre módulos

- Um módulo não usa nada de outro. O que serve a mais de um fica em `shared`; se o PDV ou a Conferência também
  usam, no `@erp/comum`.
- A casca só conhece o `module.ts` de cada módulo: nome, endereço, menu e como carregar. O resto é baixado ao abrir.
- Telas e componentes não chamam a API: usam um serviço (`*.service.ts`).
- Para criar um módulo: uma pasta com `module.ts` e as rotas, uma linha em `shell/modules.ts` e o nome em
  `core/modules.ts` e `core/access.ts` do comum.
- Quem pode abrir cada módulo é decidido em `core/access.ts`. Veja `docs/permissoes.md`.
- `npm run modulos` confere essas regras e roda junto com `npm test`.
