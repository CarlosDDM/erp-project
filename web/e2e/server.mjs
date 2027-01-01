// Sobe um PostgreSQL vazio em uma pasta temporária, aplica as migrations e inicia a API com as telas.
import EmbeddedPostgres from 'embedded-postgres';
import pg from 'pg';
import { execFileSync, spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const port = process.argv[2];
const dbPort = 54400 + (process.pid % 500);
const root = resolve(import.meta.dirname, '../..');
const api = join(root, 'src/Erp.Api');
const screens = join(root, 'web/dist/web/browser');
const temp = mkdtempSync(join(tmpdir(), 'erp-e2e-'));
const run = (...args) =>
  execFileSync('dotnet', args, { cwd: root, stdio: ['ignore', 'ignore', 'inherit'] });

if (!existsSync(join(screens, 'index.html'))) throw new Error('Gere as telas antes: npm run build');

run('tool', 'restore');
// Release, para não disputar os arquivos com uma API aberta em desenvolvimento.
run('build', api, '-c', 'Release');
const script = join(temp, 'banco.sql');
run(
  'ef',
  'migrations',
  'script',
  '--no-build',
  '--configuration',
  'Release',
  '--project',
  'src/Erp.Infra.Data',
  '--startup-project',
  'src/Erp.Api',
  '-o',
  script,
);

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
const client = new pg.Client(connection);
await client.connect();
await client.query(readFileSync(script, 'utf8').replace(/^\uFEFF/, ''));
await client.end();

// Os valores de S3 são falsos: nenhum teste pode tocar o armazenamento real.
const server = spawn('dotnet', [join(api, 'bin/Release/net11.0/Erp.Api.dll')], {
  cwd: api,
  stdio: ['ignore', 'ignore', 'inherit'],
  env: {
    ...process.env,
    ASPNETCORE_ENVIRONMENT: 'Production',
    ASPNETCORE_URLS: `http://127.0.0.1:${port}`,
    ASPNETCORE_WEBROOT: screens,
    ConnectionStrings__DefaultConnection: `Host=127.0.0.1;Port=${dbPort};Database=erp;Username=postgres;Password=e2e;SSL Mode=Disable`,
    AWS__S3__ServiceURL: 'http://127.0.0.1:1',
    AWS__S3__AccessKey: 'x',
    AWS__S3__SecretKey: 'x',
    AWS__S3__Region: 'x',
    AWS__S3__BucketName: 'x',
    AWS__S3__BaseUrl: 'http://127.0.0.1:1',
  },
});

let stopping = false;
const stop = async () => {
  if (stopping) return;
  stopping = true;
  server.kill();
  await database.stop().catch(() => {});
  rmSync(temp, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
  process.exit();
};
for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP']) process.on(signal, stop);
server.on('exit', stop);
