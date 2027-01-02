# Conferência

A contagem da mercadoria que chegou. Projeto Angular independente: precisa só desta pasta e de `../comum`.

| Comando         | O que faz                                                                |
| --------------- | ------------------------------------------------------------------------ |
| `npm ci`        | Instala                                                                  |
| `npm start`     | Tela em `http://localhost:4202`, com a API em `5123`                     |
| `npm test`      | Testes de lógica                                                         |
| `npm run build` | Versão final em `dist/browser`                                           |
| `npm run e2e`   | Testes de tela deste serviço (precisa do repositório inteiro)            |
| `npm run api`   | Atualiza `openapi.json` e o schema, com a API rodando em desenvolvimento |

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

Organizado por tipo: `pages` e `services`. `/entrar` é a entrada, `/` a lista de notas e `/nota/:id` a contagem.
