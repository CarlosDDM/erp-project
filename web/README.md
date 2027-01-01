# Telas do ERP

Angular 22. Duas áreas: `/pdv` (frente de caixa) e `/admin` (administração).

## Desenvolver

1. Inicie a API em `http://localhost:5121` (perfil `http` do projeto `Erp.Api`), com o banco atualizado.
2. Nesta pasta: `npm install` na primeira vez e depois `npm start`.
3. Abra `http://localhost:4200`. As chamadas a `/api` são encaminhadas para a API.

Enquanto não há login, a entrada só pergunta a loja e o operador, sem senha. Não use em uma loja de verdade.

## Comandos

| Comando         | O que faz                                                                                    |
| --------------- | -------------------------------------------------------------------------------------------- |
| `npm start`     | Telas em desenvolvimento, com atualização automática                                         |
| `npm test`      | Testes de lógica                                                                             |
| `npm run e2e`   | Testes de tela no Edge, com um PostgreSQL temporário. Não usa o seu banco nem o S3           |
| `npm run api`   | Atualiza os tipos depois de uma mudança na API, que precisa estar rodando em desenvolvimento |
| `npm run build` | Gera a versão final em `dist/web/browser`                                                    |

## Organização

| Pasta                          | Conteúdo                                                        |
| ------------------------------ | --------------------------------------------------------------- |
| `src/app/core`                 | Acesso à API, operador, formatos e avisos                       |
| `src/app/ui`                   | Componentes visuais, sem regra de negócio                       |
| `src/app/shared`               | Peças usadas no PDV e na administração, como a busca de produto |
| `src/app/pdv`, `src/app/admin` | As telas                                                        |
| `e2e`                          | Testes de tela                                                  |

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

Na loja, a própria API entrega as telas: o Dockerfile já as inclui. Sem Docker, copie `dist/web/browser` para a pasta `wwwroot` ao lado da API publicada.
