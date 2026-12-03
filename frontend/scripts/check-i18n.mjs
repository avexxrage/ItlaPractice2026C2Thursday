// Verifica que todas las claves de traducción usadas en la app existan en español e inglés.
// Uso: npm run check:i18n
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { execSync } from 'node:child_process';

const root = new URL('../src/app/', import.meta.url).pathname;

function files(dir) {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    return statSync(path).isDirectory() ? files(path) : /\.(ts|html)$/.test(name) && !name.endsWith('.spec.ts') ? [path] : [];
  });
}

// Compila los diccionarios a JS temporal para poder importarlos.
const out = '/tmp/i18n-check';
execSync(`npx tsc --ignoreConfig --outDir ${out} --module es2022 --target es2022 --skipLibCheck ${root}core/i18n/es.ts ${root}core/i18n/en.ts`, { stdio: 'inherit' });
const { ES } = await import(pathToFileURL(`${out}/es.js`).href);
const { EN } = await import(pathToFileURL(`${out}/en.js`).href);

const get = (dict, key) => key.split('.').reduce((node, part) => (node && typeof node === 'object' ? node[part] : undefined), dict);

const NOT_KEYS = new Set(['session.refresh']);
const used = new Set();
for (const file of files(root)) {
  const text = readFileSync(file, 'utf8');
  // Claves usadas con el pipe (| t) o con i18n.t(...)
  for (const m of text.matchAll(/'([a-zA-Z]+(?:\.[a-zA-Z0-9]+)+)'\s*(?:\)\s*)?\|\s*t\b/g)) used.add(m[1]);
  for (const m of text.matchAll(/\bt\(\s*'([a-zA-Z]+(?:\.[a-zA-Z0-9]+)+)'/g)) used.add(m[1]);
  for (const m of text.matchAll(/\?\s*'([a-zA-Z]+(?:\.[a-zA-Z0-9]+)+)'\s*:\s*'([a-zA-Z]+(?:\.[a-zA-Z0-9]+)+)'/g)) {
    used.add(m[1]);
    used.add(m[2]);
  }
  for (const m of text.matchAll(/return '([a-z]+\.[a-zA-Z.]+)';/g)) used.add(m[1]);
}

// Claves que se arman con valores de enumeraciones.
const enums = {
  category: ['Economy', 'Compact', 'Sedan', 'Suv', 'Pickup', 'Van', 'Luxury'],
  transmission: ['Automatic', 'Manual'],
  fuel: ['Gasoline', 'Diesel', 'Hybrid', 'Electric', 'Lpg'],
  sort: ['Recommended', 'PriceAscending', 'PriceDescending', 'TopRated', 'Newest'],
  documentType: ['Registration', 'Insurance', 'TaxSticker', 'TechnicalInspection', 'Other'],
  party: ['Renter', 'Provider', 'Admin', 'System'],
  'status.reservation': ['Pending', 'Confirmed', 'Active', 'Completed', 'Cancelled'],
  'status.deposit': ['Pending', 'Held', 'Released', 'Retained'],
  'status.claim': ['Submitted', 'UnderReview', 'Accepted', 'Rejected'],
  'status.vehicle': ['Draft', 'Active', 'Inactive', 'UnderMaintenance'],
  'status.verification': ['Pending', 'Verified', 'Rejected'],
  'status.user': ['PendingVerification', 'Active', 'Suspended', 'Inactive'],
  inspection: ['Delivery', 'Return'],
  'reservation.pendingHint': ['renter', 'host', 'admin'],
  'reservation.action': ['accept', 'decline', 'cancel', 'registerDeposit', 'deliveryInspection', 'start', 'returnInspection', 'complete', 'claim', 'releaseDeposit', 'review', 'message'],
  'host.dashboard': ['verificationPending', 'verificationRejected'],
  'host.manage': ['publishDone', 'pauseDone', 'maintenanceDone'],
  company: ['tradeName', 'rnc', 'commercialRegistry', 'contactEmail', 'contactPhone', 'address'],
};
for (const [prefix, values] of Object.entries(enums)) for (const v of values) used.add(`${prefix}.${v}`);
for (const status of enums['status.reservation']) for (const role of ['renter', 'host', 'admin']) used.add(`reservation.state.${status}.${role}`);

const missing = [];
for (const key of [...used].sort()) {
  if (NOT_KEYS.has(key)) continue;
  if (typeof get(ES, key) !== 'string') missing.push(`es: ${key}`);
  if (typeof get(EN, key) !== 'string') missing.push(`en: ${key}`);
}

if (missing.length) {
  console.error(`Faltan ${missing.length} traducciones:\n` + missing.join('\n'));
  process.exit(1);
}

console.log(`OK: ${used.size} claves de traducción verificadas en español e inglés.`);
