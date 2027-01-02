// Baixa o contrato das três APIs em execução e gera os tipos usados pelas telas.
//   npm run api                                Gerencial em :5121, PDV em :5122 e Conferência em :5123
//   npm run api -- gerencial.json pdv.json conferencia.json  usa contratos já salvos (ou endereços)
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';

const [
  gerencial = 'http://localhost:5121',
  pdv = 'http://localhost:5122',
  conferencia = 'http://localhost:5123',
] = process.argv.slice(2);
const read = async (source) => {
  if (!source.startsWith('http')) return JSON.parse(readFileSync(source, 'utf8'));
  const url = source.endsWith('.json') ? source : `${source}/openapi/v1.json`;
  return (await fetch(url)).json();
};

// O PDV e a Conferência acrescentam o que só eles têm. No endereço que mais de um tem, vale o do Gerencial,
// que é o completo: as telas compartilhadas leem só o que o PDV também entrega (veja
// shared/catalog/product-search.ts).
const spec = await read(gerencial);
for (const source of [pdv, conferencia]) {
  const extra = await read(source);
  for (const [path, operations] of Object.entries(extra.paths))
    spec.paths[path] = { ...operations, ...spec.paths[path] };
  spec.components.schemas = { ...extra.components.schemas, ...spec.components.schemas };
}
spec.info.title = 'ERP (Gerencial, PDV e Conferência)';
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
