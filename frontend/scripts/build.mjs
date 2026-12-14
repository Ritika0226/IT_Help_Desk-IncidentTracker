import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const apiUrl = (process.env.API_URL ?? '').trim().replace(/\/+$/, '');
const define = `__API_URL__=${JSON.stringify(apiUrl)}`;
const angularCli = fileURLToPath(new URL('../node_modules/@angular/cli/bin/ng.js', import.meta.url));
const result = spawnSync(
  process.execPath,
  [angularCli, 'build', '--define', define, ...process.argv.slice(2)],
  { stdio: 'inherit' }
);

if (result.error) {
  throw result.error;
}

process.exitCode = result.status ?? 1;
