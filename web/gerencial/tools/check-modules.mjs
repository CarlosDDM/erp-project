// Mantém os módulos do Gerencial separados. Roda antes dos testes: npm test
// O PDV e a Conferência são outros projetos, e o que é comum é o pacote @erp/comum: nenhum deles entra aqui.
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, posix, relative, sep } from 'node:path';

const root = 'src/app';
// De que pastas cada área pode importar, além da própria.
const allowed = {
  core: [],
  shared: ['core'],
  shell: ['core', 'shared'],
};
const common = ['core', 'shared'];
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

if (errors.length) {
  console.error(errors.join('\n'));
  process.exit(1);
}
console.log('Módulos separados corretamente.');
