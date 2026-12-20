import { readFile } from 'node:fs/promises';

const reportPath = process.argv[2];
if (!reportPath) {
  console.error('Usage: node scripts/check-cobertura.mjs <coverage.cobertura.xml>');
  process.exit(2);
}

const xml = await readFile(reportPath, 'utf8');
const attribute = (tag, name) => {
  const match = tag.match(new RegExp(`\\b${name}="([^"]*)"`));
  return match ? Number(match[1]) : 0;
};
const root = xml.match(/<coverage\b[^>]*>/)?.[0];
if (!root) throw new Error(`No Cobertura coverage element in ${reportPath}`);

const lineRate = attribute(root, 'line-rate') * 100;
const branchRate = attribute(root, 'branch-rate') * 100;
const classes = [...xml.matchAll(/<class\b[^>]*>/g)].map((match) => match[0]);
const methods = [...xml.matchAll(/<method\b[^>]*>/g)].map((match) => match[0]);
const coveredClasses = classes.filter((tag) => attribute(tag, 'line-rate') > 0).length;
const coveredMethods = methods.filter((tag) => attribute(tag, 'line-rate') > 0).length;
const classRate = classes.length === 0 ? 100 : (coveredClasses / classes.length) * 100;
const methodRate = methods.length === 0 ? 100 : (coveredMethods / methods.length) * 100;
const metrics = { classes: classRate, methods: methodRate, lines: lineRate, branches: branchRate };

for (const [name, value] of Object.entries(metrics)) {
  console.log(`${name}: ${value.toFixed(1)}%`);
}

const failed = Object.entries(metrics).filter(([, value]) => value < 80);
if (failed.length > 0) {
  console.error(`Coverage is below 80% for: ${failed.map(([name]) => name).join(', ')}`);
  process.exit(1);
}
