// O executor não procura testes dentro de node_modules, que é por onde o pacote chega: este arquivo, gerado,
// importa todos os *.spec.ts do comum.
import { readdirSync, writeFileSync } from 'node:fs';

const specs = readdirSync('../comum/src', { recursive: true })
  .map((file) => file.replaceAll('\\', '/'))
  .filter((file) => file.endsWith('.spec.ts'))
  .sort();
writeFileSync(
  'src/comum.spec.ts',
  specs.map((file) => `import '@erp/comum/${file.slice(0, -3)}';\n`).join(''),
);
