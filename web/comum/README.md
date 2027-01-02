# @erp/comum

O que os três projetos usam: `core` (acesso à API, operador, formatos, permissões), `ui` (componentes visuais),
`catalog`, `sales` e `entry` (telas e regras que mais de um serviço mostra), os estilos e o ícone.

## Como é ligado

Cada projeto o declara em `package.json` como `"@erp/comum": "file:../comum"`. O npm cria um atalho em
`node_modules` e o Angular compila o código-fonte direto, sem etapa de build e com recarga no `npm start`. Para isso:

- `preserveSymlinks` (angular.json e tsconfig): o comum procura o Angular no `node_modules` do projeto, e há uma
  só cópia em execução.
- `paths` no tsconfig do projeto: faz o comum ser compilado também nos testes, e não carregado como pacote pronto.
- `prebundle.exclude` no `npm start`: uma mudança aqui aparece na tela.
- Aqui o Angular é `peerDependencies` e **não há `node_modules`**: não rode `npm install` nesta pasta.

## Regras

- Sem rota, sem regra de um serviço só e sem tipo do schema de uma API. O que é enviado e lido está em
  `catalog/contract.ts` e `sales/contract.ts`, e cada projeto confere o schema dele contra esses contratos em
  `core/api/api.ts`: se a API mudar, a compilação quebra.
- Em `ui/index.ts`, cada componente é importado pelo nome do pacote (`@erp/comum/ui/badge`), e não por
  `./badge`: sem isso o pacote de abertura cresce.

## Testes

Em `web/comum-testes`: `npm ci` e `npm test`. Os `*.spec.ts` ficam aqui, junto do código.
