// npm start de um projeto: node start.mjs <porta> <variável que troca a porta>, na pasta do projeto.
import { connect } from 'node:net';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [standard, variable] = process.argv.slice(2);
const port = Number(process.env[variable] ?? standard);

const answers = (host) =>
  new Promise((done) => {
    const socket = connect({ host, port });
    const finish = (busy) => {
      socket.destroy();
      done(busy);
    };
    socket.setTimeout(1000, () => finish(false));
    socket.on('connect', () => finish(true)).on('error', () => finish(false));
  });

// O ng serve escuta só em ::1 e conviveria calado com um programa em 127.0.0.1 (ou o contrário): o endereço
// localhost abriria ora um, ora outro.
const busy = [];
for (const host of ['127.0.0.1', '::1']) if (await answers(host)) busy.push(host);

if (busy.length) {
  console.error(
    `A porta ${port} já está em uso (${busy.join(' e ')}). Feche o programa que a usa ou escolha outra com ${variable}.`,
  );
  process.exit(1);
}

// O ng serve roda neste mesmo processo: quem o encerra (dev.mjs, o terminal) não deixa um servidor para trás.
const ng = resolve('node_modules/@angular/cli/bin/ng.js');
process.argv = [process.argv[0], ng, 'serve', '--port', String(port)];
await import(pathToFileURL(ng).href);
