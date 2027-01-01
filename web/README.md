# Telas do ERP

Angular 22. Uma casca (entrada e tela de módulos) e seis módulos isolados, no espírito de micro-frontends.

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

| Pasta             | Conteúdo                                                                             |
| ----------------- | ------------------------------------------------------------------------------------ |
| `src/app/core`    | Acesso à API, operador, formatos e avisos                                            |
| `src/app/ui`      | Componentes visuais, sem regra de negócio                                            |
| `src/app/shared`  | Peças e serviços usados nas duas áreas: busca de produto, vendas, devoluções e lojas |
| `src/app/shell`   | A casca: entrada, tela de módulos e moldura com o menu                               |
| `src/app/modules` | Um módulo por pasta: `pdv`, `sales`, `catalog`, `stock`, `management` e `registry`   |
| `e2e`             | Testes de tela                                                                       |

### Regras entre módulos

- Um módulo não usa nada de outro. O que serve a mais de um fica em `shared`.
- A casca só conhece o `module.ts` de cada módulo: nome, endereço, menu e como carregar. O resto é baixado ao abrir.
- Telas e componentes não chamam a API: usam um serviço (`*.service.ts`), que só existe dentro do módulo.
- Para criar um módulo: uma pasta com `module.ts` e as rotas, uma linha em `shell/modules.ts` e o nome em `core/modules.ts` e `core/access.ts`.
- Quem pode abrir cada módulo é decidido em `core/access.ts`. Veja `docs/permissoes.md`.
- `npm run modulos` confere essas regras e roda junto com `npm test`.

`src/app/core/api/schema.ts` e `openapi.json` são gerados: não edite à mão.

Na loja, a própria API entrega as telas: o Dockerfile já as inclui. Sem Docker, copie `dist/web/browser` para a pasta `wwwroot` ao lado da API publicada.
