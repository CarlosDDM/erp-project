# Telas do ERP

Angular 22. Duas áreas: `/pdv` (frente de caixa) e `/backoffice` (administração da loja).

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

| Pasta                | Conteúdo                                                                                    |
| -------------------- | ------------------------------------------------------------------------------------------- |
| `src/app/core`       | Acesso à API, operador, formatos e avisos                                                   |
| `src/app/ui`         | Componentes visuais, sem regra de negócio                                                   |
| `src/app/shared`     | Peças e serviços usados nas duas áreas: busca de produto, vendas, devoluções e lojas        |
| `src/app/entry`      | Escolha de loja e operador                                                                  |
| `src/app/pdv`        | Frente de caixa: `pages`, `components` e `services`                                         |
| `src/app/backoffice` | Administração por assunto: `catalog`, `stock`, `sales`, `reports`, `registry` e `dashboard` |
| `e2e`                | Testes de tela                                                                              |

### Regras entre módulos

- O PDV não usa nada do backoffice, nem o contrário. O que serve aos dois fica em `shared`.
- Telas e componentes não chamam a API: usam um serviço (`*.service.ts`). Os serviços de cada área só existem dentro dela.
- `npm run modulos` confere essas regras e roda junto com `npm test`.

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

Na loja, a própria API entrega as telas: o Dockerfile já as inclui. Sem Docker, copie `dist/web/browser` para a pasta `wwwroot` ao lado da API publicada.
