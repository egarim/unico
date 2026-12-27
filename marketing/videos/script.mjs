// Writes script.md (the words of the films and when they are said) and prints the movie's chapters for YouTube,
// from the films themselves. node script.mjs
import { build } from 'esbuild'; import { readFileSync, rmSync, writeFileSync } from 'node:fs';
const load = async entry => { const r = await build({ entryPoints: [new URL(entry, import.meta.url).pathname], bundle: true, write: false, format: 'esm', platform: 'node', packages: 'external', jsx: 'automatic', loader: { '.json': 'json' } });
  const file = new URL(`.${entry.replaceAll('/', '-')}.mjs`, import.meta.url); writeFileSync(file, r.outputFiles[0].text); try { return await import(file.href); } finally { rmSync(file); } };
const { movieScript, movieSeconds } = await load('src/Movie.tsx'), { shorts, shortSeconds } = await load('src/Shorts.tsx');
const { narration } = JSON.parse(readFileSync(new URL('src/timeline.json', import.meta.url), 'utf8'));
const at = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
const chapters = { m1: 'Terminal apps are back', m2: 'One line: UseConsole', m3: 'Stock WinUI controls', m4: 'An agent in the terminal', m5: 'A code editor', m6: 'SSH into your Uno app', m7: 'How it works', m8: 'Where it comes from' };
let out = `# The words of the films\n\nMade by \`node script.mjs\` from the films. The voice in the rendered films is a computer voice; say them your own way.\n\n## The movie (movie.mp4), ${at(movieSeconds)}\n\n| Time | Chapter | Say |\n| --- | --- | --- |\n`;
for (const s of movieScript) out += `| ${at(s.at)} | ${chapters[s.say]} | ${narration[s.say].text} |\n`;
out += `\n## The shorts (upright)\n\n| Film | Length | Say |\n| --- | --- | --- |\n`;
for (const [name, s] of Object.entries(shorts)) out += `| short-${name}.mp4 | ${at(shortSeconds(name))} | ${narration[s.say].text} |\n`;
writeFileSync(new URL('script.md', import.meta.url), out);
console.log('movie'); for (const s of movieScript) console.log(at(s.at), chapters[s.say]);
