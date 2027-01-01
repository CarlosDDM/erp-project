// Baixa o contrato da API em execução e gera os tipos usados pelas telas.
//   npm run api            com a API em http://localhost:5121
//   npm run api -- arquivo usa um openapi.json já salvo
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';

const source = process.argv[2] ?? 'http://localhost:5121/openapi/v1.json';
const text = source.startsWith('http')
  ? await (await fetch(source)).text()
  : readFileSync(source, 'utf8');
const spec = JSON.parse(text);

// O .NET aceita número também como texto e declara os dois; as telas sempre enviam e recebem número.
const clean = (node) => {
  if (Array.isArray(node)) return node.forEach(clean);
  if (!node || typeof node !== 'object') return;
  if (Array.isArray(node.type) && node.type.some((t) => t === 'integer' || t === 'number')) {
    const types = node.type.filter((t) => t !== 'string');
    node.type = types.length === 1 ? types[0] : types;
    delete node.pattern;
  }
  Object.values(node).forEach(clean);
};
clean(spec);
delete spec.servers;
writeFileSync('openapi.json', JSON.stringify(spec, null, 2) + '\n');

execFileSync(
  'npx --yes -p openapi-typescript@7.13.0 -p typescript@5.9.3 openapi-typescript openapi.json --default-non-nullable=false -o src/app/core/api/schema.ts',
  { stdio: 'inherit', shell: true },
);
