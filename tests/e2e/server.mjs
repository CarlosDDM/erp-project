// Sobe um PostgreSQL vazio em uma pasta temporária, aplica as migrations e inicia os três serviços com as
// telas, cada um no seu endereço, como os três sites no IIS. O Gerencial fica na porta pedida, o PDV na
// seguinte e a Conferência na outra.
import EmbeddedPostgres from 'embedded-postgres';
import pg from 'pg';
import { execFileSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { createServer, request as forward } from 'node:http';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const port = Number(process.argv[2]);
const dbPort = 54400 + (process.pid % 500);
const root = resolve(import.meta.dirname, '../..');
const services = {
  gerencial: { port: port + 10, project: 'Erp.Api', warmUp: 'Company' },
  pdv: { port: port + 11, project: 'Erp.Pdv.Api', warmUp: 'Entry' },
  conferencia: { port: port + 12, project: 'Erp.Conferencia.Api', warmUp: 'Entry' },
  // Uma segunda cópia do Gerencial, como na troca de processo do IIS. Só sobe quando um teste pede.
  gerencial2: {
    port: port + 13,
    project: 'Erp.Api',
    screens: 'gerencial',
    warmUp: 'Company',
    optional: true,
  },
  // Sobre o banco semeado na versão anterior e migrado, para a prova da migration (migracao.spec.ts).
  antigo: {
    port: port + 14,
    project: 'Erp.Api',
    screens: 'gerencial',
    database: 'antigo',
    warmUp: 'Company',
    optional: true,
  },
};
const screens = (name) => join(root, 'web', name, 'dist/browser');
const temp = mkdtempSync(join(tmpdir(), 'erp-e2e-'));
const run = (...args) =>
  execFileSync('dotnet', args, { cwd: root, stdio: ['ignore', 'ignore', 'inherit'] });

for (const name of ['gerencial', 'pdv', 'conferencia'])
  if (!existsSync(join(screens(name), 'index.html')))
    throw new Error('Gere as telas antes: npm run build');

run('tool', 'restore');
// Release, para não disputar os arquivos com uma API aberta em desenvolvimento.
for (const project of new Set(Object.values(services).map((s) => s.project)))
  run('build', `src/${project}`, '-c', 'Release');
const migrations = (name, ...range) => {
  const file = join(temp, name);
  run(
    'ef',
    'migrations',
    'script',
    ...range,
    '--no-build',
    '--configuration',
    'Release',
    '--project',
    'src/Erp.Infra.Data',
    '--startup-project',
    'src/Erp.Api',
    '-o',
    file,
  );
  return readFileSync(file, 'utf8').replace(/^\uFEFF/, '');
};
const schema = migrations('banco.sql');
// A última versão antes das embalagens, e o que veio depois dela.
const before = 'AddCashOptions';
const oldData = readFileSync(join(root, 'tests/e2e/migracao/antigo.sql'), 'utf8');
const upgrade = [migrations('antes.sql', '0', before), oldData, migrations('depois.sql', before)];

const database = new EmbeddedPostgres({
  databaseDir: join(temp, 'dados'),
  user: 'postgres',
  password: 'e2e',
  port: dbPort,
  persistent: false,
  onLog: () => {},
  onError: console.error,
});
await database.initialise();
await database.start();
await database.createDatabase('erp');

const connection = {
  host: '127.0.0.1',
  port: dbPort,
  user: 'postgres',
  password: 'e2e',
  database: 'erp',
};
async function apply(name, scripts) {
  const client = new pg.Client({ ...connection, database: name });
  await client.connect();
  for (const sql of scripts) await client.query(sql);
  await client.end();
}
await apply('erp', [schema]);
await database.createDatabase('antigo');
await apply('antigo', upgrade);

let stopping = false;
/** Fim da saída de cada serviço e os pedidos sem resposta: a evidência quando um teste falha. */
const output = { gerencial: '', pdv: '', conferencia: '', gerencial2: '', antigo: '' };
const waiting = new Map();
const keep = (name) => (chunk) => (output[name] = (output[name] + chunk).slice(-200_000));
const report = () =>
  [
    'Pedidos sem resposta:',
    ...[...waiting.values()].map(
      (w) => `  ${w.what} há ${((Date.now() - w.since) / 1000).toFixed(1)} s`,
    ),
    ...Object.entries(output).map(([name, text]) => `\n===== ${name} =====\n${text}`),
  ].join('\n');

async function start(name) {
  const service = services[name];
  if (service.process) return;
  const folder = join(root, 'src', service.project);
  // Os valores de S3 são falsos: nenhum teste pode tocar o armazenamento real.
  const child = spawn('dotnet', [join(folder, `bin/Release/net11.0/${service.project}.dll`)], {
    cwd: folder,
    stdio: ['ignore', 'pipe', 'pipe'],
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Production',
      Logging__Console__FormatterOptions__ColorBehavior: 'Disabled',
      ASPNETCORE_URLS: `http://127.0.0.1:${service.port}`,
      ASPNETCORE_WEBROOT: screens(service.screens ?? name),
      // Nada fora da pasta temporária.
      Integrations__KeysPath: join(temp, 'chaves'),
      ConnectionStrings__DefaultConnection: `Host=127.0.0.1;Port=${dbPort};Database=${service.database ?? 'erp'};Username=postgres;Password=e2e;SSL Mode=Disable`,
      AWS__S3__ServiceURL: 'http://127.0.0.1:1',
      AWS__S3__AccessKey: 'x',
      AWS__S3__SecretKey: 'x',
      AWS__S3__Region: 'x',
      AWS__S3__BucketName: 'x',
      AWS__S3__BaseUrl: 'http://127.0.0.1:1',
    },
  });
  service.process = child;
  child.stdout.setEncoding('utf8').on('data', keep(name));
  child.stderr.setEncoding('utf8').on('data', (chunk) => {
    process.stderr.write(chunk);
    keep(name)(chunk);
  });
  child.on('exit', () => {
    // Parado sem ninguém pedir: não adianta continuar os testes.
    if (service.process === child) void stop();
  });
  for (let i = 0; i < 240; i++) {
    const up = await fetch(`http://127.0.0.1:${service.port}/api/status`)
      .then((r) => r.ok)
      .catch(() => false);
    // A primeira consulta ao banco demora alguns segundos: fica aqui, e não no primeiro teste.
    if (up) return void (await fetch(`http://127.0.0.1:${service.port}/api/${service.warmUp}`));
    await new Promise((done) => setTimeout(done, 250));
  }
  throw new Error(`O serviço ${name} não subiu.`);
}

async function halt(name) {
  const child = services[name].process;
  if (!child) return;
  services[name].process = undefined;
  const gone = once(child, 'exit');
  child.kill();
  await gone;
}

// Faz o papel do IIS: um endereço para cada site, e um site parado responde 503. As rotas /__teste existem
// em todos, para os testes pararem um serviço e lerem a saída dele.
const site = (name) =>
  createServer(async (req, res) => {
    if (req.url === '/__teste/log')
      return res.writeHead(200, { 'content-type': 'text/plain; charset=utf-8' }).end(report());
    // Para os testes olharem e travarem o banco temporário.
    if (req.url === '/__teste/banco')
      return res
        .writeHead(200, { 'content-type': 'application/json' })
        .end(JSON.stringify(connection));
    const control =
      /^\/__teste\/(gerencial2|gerencial|pdv|conferencia|antigo)\/(parar|iniciar)$/.exec(req.url);
    if (control) {
      await (control[2] === 'parar' ? halt : start)(control[1]);
      return res.writeHead(204).end();
    }

    waiting.set(res, { what: `${name} ${req.method} ${req.url}`, since: Date.now() });
    res.on('close', () => res.writableFinished && waiting.delete(res));

    const upstream = forward(
      {
        host: '127.0.0.1',
        port: services[name].port,
        path: req.url,
        method: req.method,
        headers: req.headers,
        // Sem reaproveitar conexões: uma guardada para um serviço que foi parado derrubaria a seguinte.
        agent: false,
      },
      (answer) => {
        // Respondeu o serviço, mesmo que a tela já tenha desistido.
        waiting.delete(res);
        res.writeHead(answer.statusCode, answer.headers);
        answer.pipe(res);
      },
    );
    // Parado no meio de uma resposta, o cabeçalho já foi e só resta cortar.
    upstream.on('error', () =>
      res.headersSent ? res.destroy() : res.writeHead(503).end('Service Unavailable'),
    );
    req.pipe(upstream);
  });
const sites = [site('gerencial'), site('pdv'), site('conferencia')];

const stop = async () => {
  if (stopping) return;
  stopping = true;
  for (const s of sites) s.close();
  await Promise.all(Object.keys(services).map(halt));
  await database.stop().catch(() => {});
  rmSync(temp, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
  process.exit();
};
for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP']) process.on(signal, stop);

await Promise.all(
  Object.keys(services)
    .filter((name) => !services[name].optional)
    .map(start),
);
sites.forEach((s, i) => s.listen(port + i, '127.0.0.1'));
