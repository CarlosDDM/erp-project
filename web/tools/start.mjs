// npm start: a tela do Gerencial em http://localhost:4200, a do PDV em :4201 e a da Conferência em :4202.
// Portas diferentes: WEB_PORT, PDV_WEB_PORT, CONFERENCIA_WEB_PORT, GERENCIAL_API_PORT, PDV_API_PORT e
// CONFERENCIA_API_PORT.
import { spawn } from 'node:child_process';

const serve = (args, port) =>
  spawn(
    process.execPath,
    ['node_modules/@angular/cli/bin/ng.js', 'serve', '--port', port, ...args],
    {
      stdio: 'inherit',
    },
  );

const servers = [
  serve(['--proxy-config', 'tools/proxy.gerencial.mjs'], process.env.WEB_PORT ?? '4200'),
  serve(
    ['--configuration', 'pdv', '--proxy-config', 'tools/proxy.pdv.mjs'],
    process.env.PDV_WEB_PORT ?? '4201',
  ),
  serve(
    ['--configuration', 'conferencia', '--proxy-config', 'tools/proxy.conferencia.mjs'],
    process.env.CONFERENCIA_WEB_PORT ?? '4202',
  ),
];

// Se um cair, derruba os outros: meio ambiente no ar só confunde.
for (const server of servers)
  server.on('exit', (code) => {
    for (const other of servers) other.kill();
    process.exitCode ||= code ?? 0;
  });
