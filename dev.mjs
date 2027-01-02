// Opcional: sobe as três telas em desenvolvimento de uma vez. Cada uma sobe sozinha com `npm start` na pasta
// dela; este comando só junta os três, com as mesmas portas.
//   node dev.mjs
import { spawn } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const servers = ['gerencial', 'pdv', 'conferencia'].map((name) => {
  const folder = join(import.meta.dirname, 'web', name);
  const { scripts } = JSON.parse(readFileSync(join(folder, 'package.json'), 'utf8'));
  const [, ...args] = scripts.start.split(' ');
  return spawn(process.execPath, args, { cwd: folder, stdio: 'inherit' });
});

// Se um cair, derruba os outros: meio ambiente no ar só confunde.
for (const server of servers)
  server.on('exit', (code) => {
    for (const other of servers) other.kill();
    process.exitCode ||= code ?? 0;
  });
