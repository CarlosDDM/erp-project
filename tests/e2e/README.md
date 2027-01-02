# Testes de tela de mais de um serviço

Aqui ficam os que abrem telas ou param serviços de mais de um lado, e o servidor de teste (`server.mjs`), os
auxiliares (`base.ts`, `canais.ts`, `helpers/`) e a configuração do Playwright. Os de um serviço só estão em
`web/<projeto>/e2e` e importam daqui. Preparar os dados pela API do Gerencial não torna um teste de mais de um
serviço.

Na primeira vez, `npm ci` aqui e nos três projetos de `web/`. `npm run e2e` gera as telas e roda todos;
`npm run e2e -- web/pdv/` roda os de um projeto.
