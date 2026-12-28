// Shared parts: the look, real footage in a terminal window, the narrator and their words, code panels, the end card.
import { createContext, useContext, type CSSProperties, type ReactNode } from 'react';
import { AbsoluteFill, Audio, Easing, Freeze, interpolate, OffthreadVideo, Sequence, spring, staticFile, useCurrentFrame, useVideoConfig } from 'remotion';
import timeline from './timeline.json';

export const FPS = 30;
/** The films exist in English and Spanish (FILM_LANG=es ./render.sh). T picks the words. */
const ES = (timeline.lang as string) === 'es';
export const T = <A, B>(en: A, es: B): A | B => ES ? es : en;
export const C = { bg: '#0b0b11', panel: '#15151c', line: '#2c2c3c', text: '#f1f1f7', grey: '#9a9ab0', purple: '#966eff', orange: '#e87d3e', green: '#a5e3a8', red: '#ff8d86', blue: '#8fb7ff' };
export const SANS = 'Inter, "Helvetica Neue", Helvetica, Arial, sans-serif', MONO = 'Menlo, "DejaVu Sans Mono", monospace';
export const INSTALL = 'dotnet add package Unico --prerelease', REPO = 'github.com/egarim/unico';
const clamp = { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' } as const;
export const ease = (f: number, a: number, b: number) => interpolate(f, [a, b], [0, 1], { ...clamp, easing: Easing.inOut(Easing.cubic) });
export const usePop = (delay = 0) => { const f = useCurrentFrame(); const { fps } = useVideoConfig(); return spring({ frame: f - delay, fps, config: { damping: 16, stiffness: 160 } }); };
export const useT = () => useCurrentFrame() / FPS;
/** 0 to 1 over `len` seconds, starting at second `a`. */
export const at = (t: number, a: number, len = 0.5) => ease(t, a, a + len);
export const frames = (s: number) => Math.round(s * FPS);
export const Back = ({ children }: { children?: ReactNode }) => <AbsoluteFill style={{ background: `radial-gradient(110% 90% at 15% 0%, #2a1f55 0%, ${C.bg} 62%)`, color: C.text, fontFamily: SANS }}>{children}</AbsoluteFill>;

/** The takes are 1920x1088. A view is the left, top and width of the part to show; the height follows the box. */
export type View = [x: number, y: number, w: number];
export const ALL: View = [0, 0, 1920];
export type Take = keyof typeof timeline.takes;
/** Seconds a to b of a take, at its real speed. `to` moves the view during `move` seconds (from the start of the shot). */
export type Shot = { take: Take; a: number; b: number; view?: View; to?: View; move?: [number, number] };
export const seconds = (shots: Shot[]) => shots.reduce((s, x) => s + x.b - x.a, 0);

const Piece = ({ shot, w }: { shot: Shot; w: number }) => {
  const f = useCurrentFrame(); const from = shot.view ?? ALL, end = shot.to ?? from, [m0, m1] = shot.move ?? [0.3, 1.5]; const k = shot.to ? ease(f, m0 * FPS, m1 * FPS) : 0;
  const [x, y, vw] = from.map((v, i) => v + (end[i]! - v) * k) as View; const s = w / vw;
  return <OffthreadVideo muted src={staticFile(`${shot.take}/film.mp4`)} startFrom={frames(shot.a)} style={{ position: 'absolute', width: 1920 * s, height: 1088 * s, left: -x * s, top: -y * s, maxWidth: 'none' }} />;
};

/** The shots one after another in a box. With `fill`, the last picture stands still until that many seconds. */
export const Film = ({ shots, w, h, fill = 0, style }: { shots: Shot[]; w: number; h: number; fill?: number; style?: CSSProperties }) => {
  let t = 0; const rest = Math.max(0, fill - seconds(shots));
  return <div style={{ position: 'relative', width: w, height: h, overflow: 'hidden', background: '#101016', ...style }}>
    {shots.map((s, i) => { const from = frames(t); t += s.b - s.a; const len = frames(t) - from, more = i === shots.length - 1 ? frames(rest) : 0;
      return <Sequence key={i} from={from} durationInFrames={len + more} layout="none">{more ? <Freeze frame={len - 1} active={f => f > len - 1}><Piece shot={s} w={w} /></Freeze> : <Piece shot={s} w={w} />}</Sequence>; })}
  </div>;
};

/** Footage inside a terminal window: three dots and a title, as people know it. */
export const Window = ({ title, shots, w, h, fill, style }: { title: string; shots: Shot[]; w: number; h: number; fill?: number; style?: CSSProperties }) => { const bar = Math.round(w * 0.026);
  return <div style={{ width: w, borderRadius: bar * 0.45, overflow: 'hidden', border: `2px solid ${C.line}`, boxShadow: '0 30px 90px #000a', background: '#101016', ...style }}>
    <div style={{ height: bar, background: '#1d1d28', display: 'flex', alignItems: 'center', gap: bar * 0.22, padding: `0 ${bar * 0.4}px` }}>
      {['#ff5f57', '#febc2e', '#28c840'].map(c => <div key={c} style={{ width: bar * 0.34, height: bar * 0.34, borderRadius: '50%', background: c }} />)}
      <div style={{ flex: 1, textAlign: 'center', fontFamily: MONO, fontSize: bar * 0.46, color: C.grey, marginRight: bar * 1.5 }}>{title}</div></div>
    <Film shots={shots} w={w} h={h} fill={fill} /></div>; };

export type Name = keyof typeof timeline.narration;
export const said = (n: Name) => timeline.narration[n].len;
/** On-screen times in a scene were set by hand against a recording `tuned` seconds long. Inside <Paced>, they stretch to
 * the recording the film has now: another language, or the same line recorded again. */
const Pace = createContext(1);
export const Paced = ({ say, tuned, children }: { say: Name; tuned: number; children: ReactNode }) => <Pace.Provider value={said(say) / tuned}>{children}</Pace.Provider>;
export const Narrator = ({ say }: { say: Name }) => <Audio src={staticFile(`narration/${say}.wav`)} />;

/** The narrator's words, a sentence at a time, each for its share of the line's length. */
export const Words = ({ say, size, style }: { say: Name; size: number; style?: CSSProperties }) => {
  const t = useT(), { text, len } = timeline.narration[say]; const parts = text.split(/(?<=[.?!])\s+/); const all = parts.reduce((s, p) => s + p.length, 0);
  let start = 0; const now = parts.find(p => { const mine = p.length / all * len; const hit = t >= start && t < start + mine; if (!hit) start += mine; return hit; });
  if (!now) return null;
  return <div style={{ fontFamily: SANS, fontSize: size, lineHeight: 1.28, fontWeight: 650, color: C.text, background: '#14141ded', border: `2px solid ${C.line}`, borderRadius: size * 0.5, padding: `${size * 0.4}px ${size * 0.75}px`, textAlign: 'center', textWrap: 'balance', ...style }}>{now.trim()}</div>; };

export const Pill = ({ children, size, color = C.orange, from = 0, style }: { children: ReactNode; size: number; color?: string; from?: number; style?: CSSProperties }) => {
  const p = usePop(frames(from * useContext(Pace))); return <div style={{ display: 'inline-block', fontSize: size, fontWeight: 750, lineHeight: 1.25, color: '#14101f', background: color, borderRadius: size * 0.5, padding: `${size * 0.3}px ${size * 0.65}px`, transform: `scale(${0.85 + 0.15 * p})`, opacity: Math.min(1, Math.max(0, p)), textWrap: 'balance', ...style }}>{children}</div>; };

/** A line of text that rises in at second `from`. */
export const Line = ({ from, children, color, size = 46, weight = 800 }: { from: number; children: ReactNode; color?: string; size?: number; weight?: number }) => { const k = at(useT(), from * useContext(Pace));
  return <div style={{ fontSize: size, fontWeight: weight, lineHeight: 1.16, color, opacity: k, transform: `translateY(${(1 - k) * 16}px)`, textWrap: 'balance' }}>{children}</div>; };

/** Real code. A leading "+ " colours the line green; "~" marks a line to point at. Lines come in one after another. */
export const Code = ({ title, lines, size, style, times }: { title: string; lines: string[]; size: number; style?: CSSProperties; times?: number[] }) => { const t = useT(), pace = useContext(Pace);
  return <div style={{ background: '#101016', border: `2px solid ${C.line}`, borderRadius: 18, overflow: 'hidden', boxSizing: 'border-box', ...style }}>
    <div style={{ padding: `${size * 0.5}px ${size}px`, background: '#1d1d28', color: C.grey, fontFamily: MONO, fontSize: size * 0.8 }}>{title}</div>
    <div style={{ padding: `${size * 0.7}px 0`, fontFamily: MONO, fontSize: size, lineHeight: 1.5, whiteSpace: 'pre' }}>{lines.map((l, i) => { const m = l[0] === '+' ? C.green : l[0] === '~' ? C.orange : l[0] === '$' ? C.blue : C.text;
      return <div key={i} style={{ padding: `0 ${size}px`, minHeight: '1.5em', color: m, background: '+~'.includes(l[0] ?? ' ') && l ? `${m}22` : undefined, opacity: at(t, (times?.[i] ?? 0.2 + i * 0.12) * pace, 0.25) }}>{'+~'.includes(l[0] ?? ' ') ? ' ' + l.slice(1) : l}</div>; })}</div></div>; };

/** The name, made of the same block letters the apps use for titles. */
export const Logo = ({ size }: { size: number }) => { const rows = ['█ █ █▄ █ █ █▀▀ █▀█', '█▄█ █ ▀█ █ █▄▄ █▄█']; const cols = ['#966eff', '#a070ef', '#b074d4', '#c678b0', '#d87a86', '#e87d3e'];
  return <div style={{ fontFamily: MONO, fontSize: size, lineHeight: 1, letterSpacing: 0, whiteSpace: 'pre' }}>{rows.map((r, i) => <div key={i}>{[...r].map((ch, j) => <span key={j} style={{ color: cols[Math.floor(j / r.length * cols.length)] }}>{ch}</span>)}</div>)}</div>; };

export const EndCard = ({ tall }: { tall?: boolean }) => { const p = usePop(), q = usePop(14), r = usePop(26);
  return <Back><AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', textAlign: 'center', gap: tall ? 46 : 40, padding: tall ? 60 : 120 }}>
    <div style={{ transform: `scale(${0.9 + 0.1 * p})`, opacity: Math.min(1, p) }}><Logo size={tall ? 92 : 120} /></div>
    <div style={{ fontSize: tall ? 54 : 58, fontWeight: 800, opacity: Math.min(1, q), textWrap: 'balance' }}>{T('Uno + console.', 'Uno + consola.')} <span style={{ color: C.orange }}>{T('Your Uno app, in a terminal.', 'Tu app de Uno, en una terminal.')}</span></div>
    <div style={{ fontFamily: MONO, fontSize: tall ? 34 : 40, color: C.green, background: '#101016', border: `2px solid ${C.line}`, borderRadius: 16, padding: tall ? '22px 28px' : '22px 40px', opacity: Math.min(1, r) }}>{INSTALL}</div>
    <div style={{ fontSize: tall ? 36 : 36, color: C.grey, fontWeight: 600, opacity: Math.min(1, r) }}>{REPO} · {T('an early preview, open source', 'versión preliminar, código abierto')}</div>
  </AbsoluteFill></Back>; };
