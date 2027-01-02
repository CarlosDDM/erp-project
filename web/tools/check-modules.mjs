// Mantém os módulos e as três aplicações separados. Roda antes dos testes: npm test
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { dirname, join, posix, relative, sep } from 'node:path';

const root = 'src/app';
// De que pastas cada módulo pode importar, além da própria.
const allowed = {
  core: [],
  ui: ['core'],
  shared: ['core', 'ui'],
  shell: ['core', 'ui', 'shared'],
};
const common = ['core', 'ui', 'shared'];
const areaOf = (file) =>
  file
    .split('/')
    .slice(0, file.startsWith('modules/') ? 2 : 1)
    .join('/');
const errors = [];

for (const entry of readdirSync(root, { recursive: true, withFileTypes: true })) {
  if (!entry.isFile() || !entry.name.endsWith('.ts') || entry.name.endsWith('.spec.ts')) continue;
  const file = relative(root, join(entry.parentPath, entry.name)).split(sep).join('/');
  const area = areaOf(file);
  const isModule = area.startsWith('modules/');
  if (!isModule && !(area in allowed)) continue;
  const uses = isModule ? common : allowed[area];
  const text = readFileSync(join(root, file), 'utf8');

  for (const [, path] of text.matchAll(/(?:from |import\()'(\.[^']*)'/g)) {
    const target = posix.join(dirname(file), path);
    const targetArea = areaOf(target);
    // A casca só enxerga o manifesto de cada módulo.
    const manifest = area === 'shell' && /^modules\/[^/]+\/module$/.test(target);
    if (targetArea !== area && !uses.includes(targetArea) && !manifest)
      errors.push(`${file}: ${area} não pode usar ${targetArea} (${path})`);
  }

  // Só serviços falam com a API; telas e componentes usam os serviços.
  const isService =
    /\.(service|store)\.ts$/.test(file) || area === 'core' || file === 'shared/stores/lookups.ts';
  if (!isService && /import (?!type)\{[^}]*\bApi\b[^}]*\} from/.test(text))
    errors.push(`${file}: use um serviço em vez de chamar a API direto`);
}

// Nenhuma aplicação leva o código da outra: percorre tudo o que cada entrada importa, até o sob demanda.
const apps = {
  '../main.ts': {
    name: 'Gerencial',
    forbidden: /^(modules\/(pdv|conferencia)\/|(pdv|conferencia)\.routes)/,
  },
  '../main.pdv.ts': {
    name: 'PDV',
    forbidden: /^(modules\/(?!pdv\/)|shell\/|(app|conferencia)\.routes)/,
  },
  '../main.conferencia.ts': {
    name: 'Conferência',
    forbidden: /^(modules\/(?!conferencia\/)|shell\/|(app|pdv)\.routes)/,
  },
};
for (const [entry, { name, forbidden }] of Object.entries(apps)) {
  const seen = new Set([entry]);
  for (const file of seen) {
    const text = readFileSync(join(root, file), 'utf8');
    for (const [, path] of text.matchAll(/(?:from |import\(|import )'(\.[^']*)'/g)) {
      const base = posix.join(dirname(file), path);
      const found = [`${base}.ts`, `${base}/index.ts`].find((f) => existsSync(join(root, f)));
      if (!found) continue;
      if (forbidden.test(found))
        errors.push(`${name} não pode levar ${found} (importado por ${file})`);
      else seen.add(found);
    }
  }
}

if (errors.length) {
  console.error(errors.join('\n'));
  process.exit(1);
}
console.log('Módulos e aplicações separados corretamente.');
