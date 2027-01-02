# PDV

A tela do caixa. Projeto Angular independente: precisa só desta pasta e de `../comum`.

| Comando         | O que faz                                                                |
| --------------- | ------------------------------------------------------------------------ |
| `npm ci`        | Instala                                                                  |
| `npm start`     | Tela em `http://localhost:4203`, com a API em `5122`                     |
| `npm test`      | Testes de lógica                                                         |
| `npm run build` | Versão final em `dist/browser`                                           |
| `npm run e2e`   | Testes de tela deste serviço (precisa do repositório inteiro)            |
| `npm run api`   | Atualiza `openapi.json` e o schema, com a API rodando em desenvolvimento |

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

Organizado por tipo: `pages`, `components`, `layout` e `services`. A entrada é `/entrar` e as telas do caixa,
carregadas depois dela, estão em `pdv.routes.ts`.
