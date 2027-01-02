// Baixa o contrato da API de um projeto, já em execução, e gera os tipos das telas dele.
//   npm run api                    no endereço padrão da API do projeto
//   npm run api -- contrato.json   usa um contrato já salvo (ou outro endereço)
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';

const [standard, source = standard] = process.argv.slice(2);
const read = async () => {
  if (!source.startsWith('http')) return JSON.parse(readFileSync(source, 'utf8'));
  const url = source.endsWith('.json') ? source : `${source}/openapi/v1.json`;
  return (await fetch(url)).json();
};

const spec = await read();
delete spec.tags;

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
