// The opening: a minute of pictures cut to the marks in opening.json, which opening.mjs writes together with the music.
// ponytail: no full-screen black/white strobing. The break dims its cards instead of blanking them, and the white
// flash comes at most once a bar; raise those numbers only after checking the film against a flash-safety tool.
import { AbsoluteFill, Audio, Img, Sequence, staticFile, useVideoConfig } from 'remotion';
import type { CSSProperties, ReactNode } from 'react';
import o from './opening.json';
import { ALL, C, Film, FPS, frames, INSTALL, Logo, MONO, REPO, SANS, useT, type Take, type View } from './kit';

const B = o.bar, S = B / 16;
const of = (k: string) => o.hits.filter(h => h.k === k).map(h => h.t);
const KICK = of('kick'), WORD = of('word'), CUT = of('cut'), HIT = of('hit'), RUN = of('run'), SLAM = [...of('slam'), ...of('end')];
/** The last mark at or before t, or -1. */
const idx = (a: number[], t: number) => { let i = -1; while (i + 1 < a.length && a[i + 1]! <= t) i++; return i; };
/** 1 on a mark, falling to 0 after it. */
const pulse = (a: number[], t: number, d = 9) => { const i = idx(a, t); return i < 0 ? 0 : Math.exp(-(t - a[i]!) * d); };
export const openingSeconds = o.seconds;
/** The same film upright, for phones: 1080 wide, with room kept free at the top and bottom for the app's own buttons. */
const useTall = () => { const { width, height } = useVideoConfig(); return height > width; };

const Big = ({ children, size, color = C.text, outline, mono, style }: { children: ReactNode; size: number; color?: string; outline?: boolean; mono?: boolean; style?: CSSProperties }) =>
  <div style={{ fontFamily: mono ? MONO : SANS, fontWeight: 900, fontStyle: mono ? 'normal' : 'italic', fontSize: size, lineHeight: 0.92, letterSpacing: mono ? 0 : '-0.03em', whiteSpace: 'nowrap', color: outline ? 'transparent' : color, WebkitTextStroke: outline ? `5px ${color}` : undefined, ...style }}>{children}</div>;
/** Speed lines from the middle; they jump fifteen times a second, as drawn ones do. */
const Lines = ({ t, power }: { t: number; power: number }) => <AbsoluteFill style={{ opacity: power, background: `repeating-conic-gradient(from ${Math.floor(t * 15) * 37}deg, #fff0 0deg 4deg, #ffffff30 4deg 5deg)`, WebkitMaskImage: 'radial-gradient(circle, #0000 30%, #000 78%)' }} />;
const Tag = ({ children, style }: { children: ReactNode; style?: CSSProperties }) => <div style={{ position: 'absolute', background: C.orange, color: '#14101f', padding: '10px 44px 14px', transform: 'skewX(-10deg)', ...style }}><Big size={92} color="#14101f">{children}</Big></div>;

// A, bars 0 to 3. One word for each slice of sound, and nothing in the silences.
const WORDS = ['TERMINAL', 'APPS', 'ARE', 'BACK.', 'AGENTS', 'LIVE', 'THERE.', 'WHAT', 'IF', 'YOUR', 'UNO', 'APP', 'COULD', 'RUN', 'THERE', 'TOO?', 'ONE', 'LINE:', '.UseConsole()'];
const Words = ({ t }: { t: number }) => { const tall = useTall(), i = idx(WORD, t), dt = t - (WORD[i] ?? 0); if (i < 0 || dt > S * 1.7) return null;
  const col = [C.text, C.orange, C.purple][i % 3]!, k = Math.exp(-dt * 14), code = i === WORDS.length - 1;
  return <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
    <div style={{ position: 'absolute', left: -200, right: -200, top: tall ? 820 : 400, height: 280, background: col, opacity: 0.16, transform: `skewY(-6deg) scaleX(${1 - k * 0.3})` }} />
    <div style={{ transform: `scale(${1 + k * 0.3}) skewX(${code ? 0 : -6}deg)` }}><Big size={tall ? Math.min(300, (code ? 1500 : 1350) / WORDS[i]!.length) : code ? 200 : Math.min(330, 2300 / WORDS[i]!.length)} color={code ? C.green : col} mono={code}>{WORDS[i]}</Big></div></AbsoluteFill>; };

// B, bars 4 to 11. Real footage, a new shot every two beats.
const PICTURE: View = [150, 128, 1250];
const SHOTS: [Take, number, View, string][] = [['gallery', 2.6, [0, 0, 1216], 'REAL CONTROLS'], ['code', 3.0, ALL, 'A CODE EDITOR'], ['agent', 7.0, [0, 0, 1400], 'AN AGENT'], ['places', 2.0, PICTURE, 'PAINTINGS'],
  ['gallery', 5.5, [0, 130, 900], 'KEYBOARD'], ['code', 7.5, [300, 80, 1300], 'MOUSE'], ['ssh', 15.0, ALL, 'OVER SSH'], ['paint', 4.0, PICTURE, 'CELLS, NOT PIXELS']];
const Footage = ({ t }: { t: number }) => { const tall = useTall(), n = Math.floor((t - 4 * B) / (B / 2)), [take, a0, v, label] = SHOTS[n % 8]!, again = n >= 8, start = 4 * B + n * B / 2, dt = t - start;
  const a = a0 + (again ? 1.6 : 0), wide: View = again ? [v[0] + v[2] * 0.08, v[1] + 30, v[2] * 0.8] : v;
  // Upright, 612 take pixels fill the frame's height: text is shown from its left edge, a painting from its middle and closer.
  const view: View = !tall ? wide : v === PICTURE ? [v[0] + v[2] / 2 - 197 + (again ? 150 : -100), v[1], 394] : [wide[0], wide[1], 612];
  return <AbsoluteFill style={{ transform: `scale(${1.05 + pulse(KICK, t) * 0.03}) rotate(${n % 2 ? 1 : -1}deg)`, filter: `brightness(${1 + pulse(CUT, t, 18) * 0.35}) saturate(1.25)` }}>
    <Sequence key={n} from={Math.floor(start * FPS)} durationInFrames={frames(B / 2) + 2} layout="none"><Film shots={[{ take, a, b: a + B / 2 + 0.2, view }]} w={tall ? 1080 : 1920} h={tall ? 1920 : 1080} /></Sequence>
    <Lines t={t} power={0.5} />
    <Tag style={{ left: (tall ? 50 : 90) - (1 - Math.min(1, dt * 9)) * 500, bottom: tall ? 500 : 110, zoom: tall ? 0.8 : 1 }}>{label}</Tag>
    <div style={{ position: 'absolute', right: tall ? 60 : 110, top: tall ? 230 : 80, fontFamily: MONO, fontSize: 44, fontWeight: 700, color: C.text, background: '#000a', padding: '4px 18px' }}>{String(n + 1).padStart(2, '0')}/16</div></AbsoluteFill>; };

// C, bars 12 to 15. Eight words, each hit four times by every instrument together; then the run up.
const THINGS = ['BUTTONS', 'SLIDERS', 'TEXT BOXES', 'THE MOUSE', 'VIDEO', 'MAPS', 'ICON FONTS', 'SSH'];
const Break = ({ t }: { t: number }) => { const tall = useTall(), r = idx(RUN, t);
  if (r >= 0) return <AbsoluteFill style={{ background: C.bg, alignItems: 'center', justifyContent: 'center' }}>
    {[...Array(r + 1)].map((_, j) => <div key={j} style={{ position: 'absolute', left: 0, right: 0, bottom: j * (tall ? 240 : 135), height: tall ? 240 : 135, background: j % 2 ? C.purple : C.orange, opacity: 0.25 + j * 0.09 }} />)}
    <div style={{ transform: `scale(${0.7 + r * 0.06}) skewX(-6deg)` }}><Big size={tall ? 190 : 150} style={{ textAlign: 'center' }}>{tall ? <>WINDOWS<br />MACOS<br />LINUX</> : 'WINDOWS · MACOS · LINUX'}</Big></div></AbsoluteFill>;
  const i = idx(HIT, t); if (i < 0) return null; const g = i >> 2, k = i & 3, lit = t - HIT[i]! < S, [back, ink] = g % 2 ? [C.orange, '#14101f'] : [C.purple, C.text];
  return <AbsoluteFill style={{ background: k === 2 ? ink : back, alignItems: 'center', justifyContent: 'center', filter: `brightness(${lit ? 1 : 0.5})` }}>
    <div style={{ transform: `translateX(${[0, -70, 70, 0][k]! * (tall ? 0.5 : 1)}px) scale(${[1, 1, 1, 1.14][k]}) skewX(-8deg)` }}><Big size={tall ? Math.min(280, 1450 / THINGS[g]!.length) : THINGS[g]!.length > 8 ? 230 : 330} color={k === 2 ? back : ink} outline={k === 1}>{THINGS[g]}</Big></div>
    <div style={{ position: 'absolute', left: tall ? 70 : 100, bottom: tall ? 360 : 70, fontFamily: MONO, fontSize: 44, fontWeight: 700, color: k === 2 ? back : ink }}>{'█'.repeat(k + 1)}{'░'.repeat(3 - k)}  {g + 1}/8</div></AbsoluteFill>; };

// D, bars 16 to 23. Uno Chefs, Uno Platform's own sample app, a screen for every bar.
const CHEFS = [['login', 'LOG IN'], ['home', 'HOME'], ['nutrition', 'CHARTS'], ['v1', 'VIDEO'], ['map', 'MAPS'], ['filters', 'FILTERS'], ['books', 'COOKBOOKS'], ['add', 'FORMS']] as const;
const Chefs = ({ t }: { t: number }) => { const tall = useTall(), n = Math.min(7, Math.floor((t - 16 * B) / B)), dt = t - 16 * B - n * B, come = 1 - (1 - Math.min(1, dt * 6)) ** 3, side = n % 2 ? 1 : -1;
  return <AbsoluteFill style={{ background: `radial-gradient(110% 90% at 15% 0%, #2a1f55 0%, ${C.bg} 62%)`, filter: `brightness(${1 + pulse(CUT, t, 18) * 0.2})` }}>
    <Lines t={t} power={0.7} />
    <Img src={staticFile(`chefs/chefs-${CHEFS[n]![0]}.png`)} style={{ position: 'absolute', left: (tall ? 30 : 560) + (1 - come) * side * 1300, top: tall ? 640 : 250, width: tall ? 1020 : 1290, borderRadius: 14, border: `3px solid ${C.line}`, boxShadow: '0 40px 120px #000c', transform: `rotate(${side * -1.5}deg) scale(${1 + pulse(KICK, t) * 0.015 + dt * 0.02})` }} />
    <div style={{ position: 'absolute', left: tall ? 60 : 80, top: tall ? 260 : 50, transform: 'skewX(-6deg)' }}><Big size={tall ? 170 : 130}>UNO CHEFS</Big>
      <div style={{ fontFamily: SANS, fontSize: 34, fontWeight: 700, color: C.grey, marginTop: 10 }}>Uno Platform's sample app · three files changed</div></div>
    <Tag style={{ left: 60, bottom: tall ? 440 : 90 }}>{CHEFS[n]![1]}</Tag></AbsoluteFill>; };

// E, bars 24 to 27. The one line types itself while everything tightens.
const LINE = 'UnoPlatformHostBuilder.Create().UseConsole()';
const Build = ({ t }: { t: number }) => { const tall = useTall(), p = (t - 24 * B) / (4 * B), typed = LINE.slice(0, Math.floor(p * 1.25 * LINE.length)), shake = p * 9;
  return <AbsoluteFill style={{ background: C.bg, alignItems: 'center', justifyContent: 'center', gap: 50, filter: `brightness(${1 + p * p * 0.5})` }}>
    <Lines t={t} power={p} />
    <div style={{ transform: `translate(${Math.sin(t * 90) * shake}px, ${Math.cos(t * 70) * shake}px) scale(${0.8 + p * 0.35})` }}>
      <Big size={tall ? 50 : 64} mono color={C.text} style={{ lineHeight: 1.4 }}>{typed.slice(0, 31)}{tall && typed.length > 31 && <br />}<span style={{ color: C.green }}>{typed.slice(31)}</span><span style={{ color: C.orange }}>█</span></Big></div>
    {p > 0.5 && <div style={{ transform: `scale(${1 + pulse(KICK, t) * 0.08}) skewX(-6deg)` }}><Big size={tall ? 190 : 200} color={C.orange}>ONE LINE.</Big></div>}</AbsoluteFill>; };

// F, bars 28 to the end. The name, and where to get it: one more line on the first beat of each bar.
const Name = ({ t }: { t: number }) => { const tall = useTall(), i = idx(SLAM, t), k = pulse(SLAM, t, 6);
  return <AbsoluteFill style={{ background: `radial-gradient(90% 80% at 50% 40%, #33246a 0%, ${C.bg} 70%)`, alignItems: 'center', justifyContent: 'center', gap: 42 }}>
    <Lines t={t} power={i < 4 ? 0.8 : 0.25} />
    <div style={{ transform: `scale(${1 + k * 0.12})` }}><Logo size={tall ? 96 : 150} /></div>
    <div style={{ opacity: i >= 1 ? 1 : 0, transform: 'skewX(-6deg)', textAlign: 'center' }}><Big size={tall ? 116 : 104} style={{ lineHeight: 1.05 }}>YOUR UNO APP.{tall ? <br /> : ' '}<span style={{ color: C.orange }}>IN A TERMINAL.</span></Big></div>
    <div style={{ opacity: i >= 2 ? 1 : 0, fontFamily: MONO, fontSize: tall ? 36 : 44, color: C.green, background: '#101016', border: `2px solid ${C.line}`, borderRadius: 16, padding: tall ? '20px 22px' : '20px 40px' }}>{INSTALL}</div>
    <div style={{ opacity: i >= 3 ? 1 : 0, fontFamily: SANS, fontSize: 34, fontWeight: 650, color: C.grey, textAlign: 'center', lineHeight: 1.4, padding: '0 60px' }}>{REPO}{tall ? <br /> : ' · '}early preview · open source<br />Not made or endorsed by Uno Platform. Built on their work.</div>
    <AbsoluteFill style={{ background: '#fff', opacity: k * 0.22 }} /></AbsoluteFill>; };

export const Opening = () => { const t = useT(), bar = t / B, tall = useTall();
  return <AbsoluteFill style={{ background: '#000', color: C.text }}><Audio src={staticFile('music-opening.wav')} />
    {bar < 4 ? <Words t={t} /> : bar < 12 ? <Footage t={t} /> : bar < 16 ? <Break t={t} /> : bar < 24 ? <Chefs t={t} /> : bar < 28 ? <Build t={t} /> : <Name t={t} />}
    {((bar >= 4 && bar < 12) || (bar >= 16 && bar < 24)) && <div style={{ position: 'absolute', right: 40, bottom: tall ? 250 : 26, fontFamily: MONO, fontSize: 24, color: '#ffffffb0', background: '#0008', padding: '2px 12px' }}>UNICO · early preview · real terminal output</div>}</AbsoluteFill>; };
