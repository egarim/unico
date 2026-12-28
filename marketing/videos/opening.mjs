// The films' music, and the times the opening's picture cuts on: node opening.mjs <folder>
// Writes <folder>/music-opening.wav (the song), music-under.wav (the same chords, key and tempo, played softly for under a
// voice), music-groove.wav (the song's groove alone, to let through between scenes) and src/opening.json. Every sound is computed here; no recording and no sample is used.
// The style: short slices with hard silences between them, a four-on-the-floor drum machine, and a break where every
// instrument plays the same odd-length figure together.
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';

const R = 44100, BPM = 126, S = 60 / BPM / 4, BAR = 16 * S, BARS = 33;   // S is one sixteenth note
let N, music, drums, duck;
const fresh = bars => { N = Math.ceil((bars * BAR + 1.5) * R); music = new Float64Array(N); drums = new Float64Array(N); duck = new Float64Array(N).fill(1); };
fresh(BARS);
const hz = n => 440 * 2 ** ((n - 69) / 12), TAU = 2 * Math.PI;
let seed = 7; const rnd = () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const saw = p => 2 * (p - Math.floor(p)) - 1, sq = p => p - Math.floor(p) < 0.5 ? 1 : -1;
const hits = [], mark = (t, k) => hits.push({ t: +t.toFixed(3), k });

/** One sound: `f(t)` gives the sample at second t; the gate is hard, with a few milliseconds of fade so it does not click. */
const play = (bus, at, len, v, f, attack = 0.003, release = 0.005) => { const a = Math.round(at * R), n = Math.round(len * R);
  for (let i = 0; i < n && a + i < N; i++) { const t = i / R; bus[a + i] += f(t) * v * Math.min(1, t / attack) * Math.min(1, (len - t) / release); } };
const lowpass = cut => { let y = 0; return (x, c = cut) => (y += (1 - Math.exp(-TAU * c / R)) * (x - y)); };
const band = (f, q) => { const w = TAU * f / R, al = Math.sin(w) / (2 * q), a0 = 1 + al, b = al / a0, a1 = -2 * Math.cos(w) / a0, a2 = (1 - al) / a0; let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  return x => { const y = b * x - b * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }; };

const stab = (at, len, notes, cut, v = 0.11) => { const lp = lowpass(cut); play(music, at, len, v, t => lp(notes.reduce((s, n) => s + saw(hz(n) * 1.003 * t) + saw(hz(n) * 0.997 * t + 0.3), 0))); };
const VOWELS = [[800, 1150], [400, 1900], [320, 2300], [450, 850], [330, 720]];
const voice = (at, len, note, v = 0.5) => { const [f1, f2] = VOWELS[Math.floor(rnd() * 5)], a = band(f1, 7), b = band(f2, 9); play(music, at, len, v, t => { const x = saw(hz(note) * t); return a(x) + 0.7 * b(x); }); };
const lead = (at, len, note, v = 0.1) => { const lp = lowpass(3800); play(music, at, len, v, t => lp(sq(hz(note) * t) + 0.6 * saw(hz(note) * 1.005 * t))); };
const bass = (at, len, note, v = 0.34) => { const lp = lowpass(900); play(music, at, len, v, t => lp(saw(hz(note) * t) + 0.5 * sq(hz(note) * t), 200 + 1400 * Math.exp(-t * 14))); };
const kick = (at, v = 1) => { let p = 0; play(drums, at, 0.32, 0.9 * v, t => { p += (45 + 120 * Math.exp(-t * 32)) / R; return Math.sin(TAU * p) * Math.exp(-t * 8); });
  for (let a = Math.round(at * R), i = 0; i < R * 0.4 && a + i < N; i++) duck[a + i] = Math.min(duck[a + i], 1 - 0.7 * Math.exp(-i / R * 9)); mark(at, 'kick'); };
const snare = (at, v = 1) => play(drums, at, 0.18, 0.4 * v, t => (rnd() * 2 - 1) * Math.exp(-t * 24) + 0.6 * Math.sin(TAU * 190 * t) * Math.exp(-t * 32));
const hat = (at, open, v = 0.13) => { let last = 0; play(drums, at, open ? 0.2 : 0.05, v, t => { const x = rnd() * 2 - 1, y = x - last; last = x; return y * Math.exp(-t * (open ? 16 : 70)); }); };

// IV V iii vi in A major, and their bass notes.
const CHORDS = [[50, 57, 61, 66], [52, 56, 59, 64], [49, 56, 59, 64], [54, 57, 61, 64]], ROOTS = [38, 40, 37, 42];
const at16 = (bar, i) => bar * BAR + i * S, on = pattern => [...pattern].flatMap((c, i) => c === 'x' ? [i] : []);
const CUTS = ['x.xx..x.x..xx.x.', 'x..x.xx...x.x.xx', 'xx..x.x.x..x..x.', 'x.x..xx.x.xx...x'];

const groove = (bar, dense, withLead) => { const c = CHORDS[bar % 4], root = ROOTS[bar % 4];
  for (let b = 0; b < 4; b++) { kick(at16(bar, b * 4)); if (b % 2) snare(at16(bar, b * 4)); hat(at16(bar, b * 4 + 2), dense && b === 3); if (dense) hat(at16(bar, b * 4 + 3), false, 0.07); }
  for (const i of on('x..x..x.x..x.x..')) bass(at16(bar, i), S * 0.85, root + (i % 8 === 6 ? 12 : 0));
  for (const i of on(CUTS[(bar + (dense ? 1 : 0)) % 4])) { const r = rnd(), t = at16(bar, i); mark(t, 'cut');
    if (r < 0.45) stab(t, S * 0.8, c.map((n, k) => n + (k < Math.floor(rnd() * 3) ? 12 : 0)), 5200);
    else if (r < 0.82) voice(t, S * 0.8, c[Math.floor(rnd() * 4)] + 12);
    else lead(t, S * 0.5, c[Math.floor(rnd() * 4)] + 24, 0.07); }
  if (withLead) for (let i = 0; i < 16; i += 2) lead(at16(bar, i), S * 0.9, c[[0, 2, 3, 1, 2, 3, 1, 2][i / 2]] + 24, 0.06); };

// A, bars 0 to 3: single slices and silence, then the drum machine comes in.
[[0, 6, 12], [0, 6, 12, 14], [0, 3, 6, 10, 12, 14], [0, 3, 6, 10, 12, 14]].forEach((p, bar) => { for (const i of p) { stab(at16(bar, i), S * 1.6, CHORDS[bar], 700 + bar * 1100 + i * 60, 0.13); mark(at16(bar, i), 'word'); }
  if (bar >= 2) for (let b = 0; b < 4; b++) kick(at16(bar, b * 4)); if (bar === 3) for (let i = 8; i < 16; i++) snare(at16(bar, i), 0.4 + i / 26); });
// B, bars 4 to 11: the groove, cut up.
for (let bar = 4; bar < 12; bar++) groove(bar, false, false);
// C, bars 12 to 15: everything plays one figure of seven sixteenths, eight times, then a run up the scale.
const RIFF = [42, 45, 42, 49, 42, 45, 47, 40];
for (let g = 0; g < 8; g++) [0, 2, 3, 5].forEach((o, k) => { const t = 12 * BAR + (g * 7 + o) * S, n = RIFF[(g + k * 3) % 8] + (k === 3 ? 12 : 0);
  bass(t, S * 0.7, n, 0.4); lead(t, S * 0.7, n + 24, 0.13); kick(t, 0.8); if (k === 3) snare(t); mark(t, 'hit'); });
[54, 56, 57, 59, 61, 62, 64, 66].forEach((n, i) => { const t = 12 * BAR + (56 + i) * S; bass(t, S * 0.7, n - 12, 0.4); lead(t, S * 0.7, n + 12, 0.13); snare(t, 0.5 + i / 14); mark(t, 'run'); });
// D, bars 16 to 23: the groove again, fuller, with a line on top.
for (let bar = 16; bar < 24; bar++) groove(bar, true, true);
// E, bars 24 to 27: the build. The drum doubles its speed twice and the filter opens.
for (let bar = 24; bar < 28; bar++) { const step = bar < 26 ? 4 : bar === 26 ? 2 : 1;
  for (let i = 0; i < 16; i += step) { kick(at16(bar, i), 0.85); if (bar >= 26) snare(at16(bar, i), 0.3 + (bar - 26) * 0.3 + i / 40); }
  for (let i = 0; i < 16; i += 2) { stab(at16(bar, i), S * 0.9, CHORDS[1], 500 + ((bar - 24) * 16 + i) * 95, 0.1); mark(at16(bar, i), 'build'); }
  let last = 0; play(music, at16(bar, 0), BAR, 0.05 + (bar - 24) * 0.035, () => { const x = rnd() * 2 - 1, y = x - last; last = x; return y; }); }
// F, bars 28 to 31: the name. A long chord on the first beat of every bar, and the figure from the break to end on.
for (let bar = 28; bar < 32; bar++) { groove(bar, true, bar < 31); stab(at16(bar, 0), S * 4, CHORDS[bar % 4].map(n => n + 12), 7000, 0.12); mark(at16(bar, 0), 'slam'); }
const end = 32 * BAR; kick(end); snare(end); mark(end, 'end');
stab(end, 1.4, [42, 54, 57, 61, 66, 73], 6000, 0.12); bass(end, 1.2, 30, 0.4);

const save = (name, level) => { const out = new Float64Array(N); let max = 0;
  for (let i = 0; i < N; i++) { out[i] = Math.tanh((music[i] * duck[i] + drums[i]) * 1.5); max = Math.max(max, Math.abs(out[i])); }
  const b = Buffer.alloc(44 + N * 2); b.write('RIFF', 0); b.writeUInt32LE(36 + N * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22); b.writeUInt32LE(R, 24); b.writeUInt32LE(R * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(N * 2, 40);
  for (let i = 0; i < N; i++) b.writeInt16LE(Math.round(out[i] / max * level * 32767), 44 + i * 2);
  writeFileSync(join(process.argv[2], name), b); console.log(name, (N / R).toFixed(1), 's'); };
save('music-opening.wav', 0.9);
hits.sort((x, y) => x.t - y.t);
writeFileSync(new URL('src/opening.json', import.meta.url), JSON.stringify({ bpm: BPM, bar: +BAR.toFixed(4), seconds: +(N / R).toFixed(2), hits }));
// The picture relies on these: every section starts on a bar line, and the break has its 32 hits.
console.assert(hits.filter(h => h.k === 'hit').length === 32 && hits.at(-1).k === 'end', 'the break or the ending is not as the film expects');

// For under a voice: the song's chords held softly and a quiet pulse on each beat. No drums and no slices, so words stay clear.
// Bar n of these two files has the chord of bar n of the song, so a film can go from one to another on any bar line.
const LONG = 80;
fresh(LONG);
for (let bar = 0; bar < LONG; bar++) { const lp = lowpass(650), c = CHORDS[bar % 4];
  play(music, at16(bar, 0), BAR + 0.5, 0.07, t => lp(c.reduce((s, n) => s + saw(hz(n) * 1.003 * t) + saw(hz(n) * 0.997 * t + 0.3), 0)), 0.45, 0.5);
  for (let b = 0; b < 4; b++) play(music, at16(bar, b * 4), S * 2.5, 0.2, t => Math.sin(TAU * hz(ROOTS[bar % 4] + 12) * t) * Math.exp(-t * 6)); }
save('music-under.wav', 0.6);
fresh(LONG); for (let bar = 0; bar < LONG; bar++) groove(bar, false, false); save('music-groove.wav', 0.9);
