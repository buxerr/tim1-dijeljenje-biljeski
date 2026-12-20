import { spawnSync } from 'node:child_process';
import { createServer } from 'node:net';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../../', import.meta.url));
async function findAvailablePort() {
  if (process.env.PROFILE_TEST_PORT) return process.env.PROFILE_TEST_PORT;

  const server = createServer();
  await new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(0, '127.0.0.1', resolve);
  });
  const { port } = server.address();
  await new Promise((resolve, reject) => server.close((error) => error ? reject(error) : resolve()));
  return String(port);
}

const port = await findAvailablePort();
const project = `tim1-profile-tests-${process.pid}`;
const baseUrl = `http://127.0.0.1:${port}`;
const env = { ...process.env, APP_PORT: port, PROFILE_TEST_BASE_URL: baseUrl };

function run(args) {
  const result = spawnSync('docker', ['compose', '-p', project, ...args], {
    cwd: root,
    env,
    encoding: 'utf8',
    stdio: 'inherit',
  });
  if (result.error) throw result.error;
  return result.status ?? 1;
}

async function waitForApi() {
  for (let attempt = 0; attempt < 80; attempt += 1) {
    try {
      const response = await fetch(`${baseUrl}/health`);
      if (response.ok) return;
    } catch {
      // Compose containers can take a few seconds to start.
    }
    await delay(500);
  }
  throw new Error(`API did not become ready at ${baseUrl}/health`);
}

let exitCode = 1;
try {
  const startStatus = run(['up', '--build', '-d']);
  if (startStatus !== 0) throw new Error(`docker compose up failed with exit code ${startStatus}`);
  await waitForApi();
  const test = spawnSync(process.execPath, [
    'node_modules/vitest/vitest.mjs', 'run',
    '--config', 'vitest.integration.config.js',
  ], { cwd: root, env, stdio: 'inherit' });
  if (test.error) throw test.error;
  exitCode = test.status ?? 1;
} catch (error) {
  console.error(error);
  exitCode = 1;
} finally {
  const stopStatus = run(['down', '--volumes', '--remove-orphans']);
  if (stopStatus !== 0) {
    console.error(`docker compose down failed with exit code ${stopStatus}`);
    exitCode = 1;
  }
}

process.exitCode = exitCode;
