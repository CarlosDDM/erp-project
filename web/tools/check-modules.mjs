// Mantém os módulos separados. Roda antes dos testes: npm test
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, posix, relative, sep } from 'node:path';

const root = 'src/app';
// De que pastas cada módulo pode importar, além da própria.
const allowed = {
  core: [],
  ui: ['core'],
  shared: ['core', 'ui'],
  entry: ['core', 'ui', 'shared'],
  pdv: ['core', 'ui', 'shared'],
  backoffice: ['core', 'ui', 'shared'],
};
const errors = [];

for (const entry of readdirSync(root, { recursive: true, withFileTypes: true })) {
  if (!entry.isFile() || !entry.name.endsWith('.ts') || entry.name.endsWith('.spec.ts')) continue;
  const file = relative(root, join(entry.parentPath, entry.name)).split(sep).join('/');
  const module = file.split('/')[0];
  if (!(module in allowed)) continue;
  const text = readFileSync(join(root, file), 'utf8');

  for (const [, path] of text.matchAll(/(?:from |import\()'(\.[^']*)'/g)) {
    const target = posix.join(dirname(file), path).split('/')[0];
    if (target !== module && !allowed[module].includes(target))
      errors.push(`${file}: ${module} não pode usar ${target} (${path})`);
  }

  // Só serviços falam com a API; telas e componentes usam os serviços.
  const isService =
    /\.(service|store)\.ts$/.test(file) ||
    file.startsWith('core/') ||
    file === 'shared/stores/lookups.ts';
  if (!isService && /import (?!type)\{[^}]*\bApi\b[^}]*\} from/.test(text))
    errors.push(`${file}: use um serviço em vez de chamar a API direto`);
}

if (errors.length) {
  console.error(errors.join('\n'));
  process.exit(1);
}
console.log('Módulos separados corretamente.');
