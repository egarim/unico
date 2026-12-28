// Reads the takes (artifacts/takes) and the narration into src/timeline.json: how long each one is. node timeline.mjs
// FILM_LANG=es reads narration.es.lines and artifacts/takes/narration-es instead, for the Spanish films.
import { execFileSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
const root = new URL('../../', import.meta.url).pathname, takes = join(root, 'artifacts/takes');
const length = file => Number(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file]));
// The lines are written the way they are said. This is how they are shown.
const shown = t => t.replaceAll('S S H', 'SSH').replaceAll('C sharp', 'C#').replace('gooey dot C S', 'gui.cs').replace('gúi punto C S', 'gui.cs').replace('dot net', '.NET').replace('punto net', '.NET').replaceAll('Único', 'Unico').replaceAll('Yooz Console', 'UseConsole').replaceAll('Yus Cónsol', 'UseConsole');
const lang = process.env.FILM_LANG || 'en', es = lang === 'es', read = f => readFileSync(new URL(f, import.meta.url), 'utf8').trim().split('\n').map(l => l.split('|'));
const out = { lang, takes: {}, narration: {} };
for (const take of readdirSync(takes)) if (existsSync(join(takes, take, 'film.mp4'))) out.takes[take] = { film: length(join(takes, take, 'film.mp4')) };
const long = (dir, name, text) => { const file = join(takes, dir, `${name}.wav`); return existsSync(file) ? length(file) : text.split(' ').length / 2.6; };
for (const [name, text] of read(es ? 'narration.es.lines' : 'narration.lines')) out.narration[name] = { text: shown(text), len: long(es ? 'narration-es' : 'narration', name, text) };
writeFileSync(new URL('src/timeline.json', import.meta.url), JSON.stringify(out, null, 1));
for (const [k, v] of Object.entries(out.takes)) console.log(k, v.film.toFixed(1));
console.log('narration', Object.values(out.narration).reduce((a, b) => a + b.len, 0).toFixed(1), 's');
