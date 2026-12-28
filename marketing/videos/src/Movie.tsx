// The launch film: why, what, the controls, two apps, SSH, how it works, where it comes from.
import { AbsoluteFill, Audio, Sequence, staticFile } from 'remotion';
import opening from './opening.json';
import type { ReactNode } from 'react';
import { ALL, at, Back, C, Code, EndCard, Film, FPS, frames, Line, Logo, MONO, Narrator, Pill, said, seconds, useT, Window, Words, type Name, type Shot, type View } from './kit';

/** A scene lasts as long as its line, or as its footage if that is longer, and a short breath. */
type Scene = { say: Name; shots?: Shot[]; node: (len: number) => ReactNode };
const W = 1560, H = Math.round(W * 1088 / 1920);
const Stage = ({ title, shots, len, children }: { title: string; shots: Shot[]; len: number; children?: ReactNode }) => <Back><div style={{ position: 'absolute', left: (1920 - W) / 2, top: 36 }}><Window title={title} shots={shots} w={W} h={H} fill={len} /></div>{children}</Back>;
const Tags = ({ children }: { children: ReactNode }) => <div style={{ position: 'absolute', right: 70, top: 120, display: 'grid', gap: 18, justifyItems: 'end' }}>{children}</div>;
const PICTURE: View = [150, 128, 1250];   // the painting inside the places take, without the app around it

const controls: Shot[] = [{ take: 'gallery', a: 2.6, b: 9.9 }];
const agent: Shot[] = [{ take: 'agent', a: 1.2, b: 9.0 }];
const editor: Shot[] = [{ take: 'code', a: 2.6, b: 12.4 }];
const ssh: Shot[] = [{ take: 'ssh', a: 1.6, b: 11.2, view: [0, 300, 1300] }, { take: 'ssh', a: 13.4, b: 29.6 }];

const Why = ({ len }: { len: number }) => { const t = useT(); return <AbsoluteFill style={{ background: '#000' }}>
  <Film shots={[{ take: 'places', a: 1.0, b: 8.2, view: PICTURE }]} w={1920} h={1080} fill={len} style={{ opacity: 0.55 }} />
  <AbsoluteFill style={{ justifyContent: 'center', padding: '0 150px', gap: 26, color: C.text, fontFamily: 'Inter, Helvetica, Arial, sans-serif' }}>
    <Line from={0.3} size={110}>Terminal apps are back.</Line><Line from={2.1} size={50} color="#e9e9f5" weight={650}>Coding agents live there now.</Line>
    <Line from={4.9} size={64} color={C.orange}>What if an Uno Platform app could run there too?</Line></AbsoluteFill>
  <div style={{ position: 'absolute', right: 40, top: 28, fontFamily: 'Inter, Helvetica, Arial, sans-serif', fontSize: 22, color: '#d8d8e2', opacity: at(t, 1) }}>Behind: the Izalco volcano, painted by a WinUI app in a terminal.</div></AbsoluteFill>; };

// The times follow the narrator's line m2: the heads as they are named, the terminal one, then the one line of code.
const HEADS: [string, number][] = [['Windows', 3.7], ['WebAssembly', 4.2], ['iOS', 4.8], ['Android', 4.8], ['macOS', 5.2], ['Linux', 5.2]];
const What = () => <Back><AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 32 }}>
  <Logo size={92} /><Line from={0.6} size={46} color={C.grey} weight={650}>One app, a head for every platform</Line>
  <div style={{ display: 'flex', gap: 16, alignItems: 'center' }}>{HEADS.map(([name, from]) => <Pill key={name} size={30} from={from} color={C.blue}>{name}</Pill>)}<Pill size={38} from={6.8}>+ the terminal: Unico</Pill></div>
  <Code title="Program.cs" size={36} style={{ width: 1180 }} times={[8.5, 8.7, 10.3, 8.9, 9.1, 9.3]} lines={['var host = UnoPlatformHostBuilder.Create()', '    .App(() => new App())', '+    .UseConsole()', '    .UseX11().UseMacOS().UseWin32()', '    .Build();', 'host.Run();']} />
  <div style={{ display: 'flex', gap: 22 }}><Pill size={34} from={11.1} color={C.purple}>same app</Pill><Pill size={34} from={11.7} color={C.purple}>same controls</Pill><Pill size={34} from={12.5} color={C.purple}>same code</Pill><Pill size={34} from={13.2}>characters instead of pixels</Pill></div></AbsoluteFill></Back>;

const How = () => { const map: [string, string, string][] = [['Text', 'characters', 'Hello'], ['A fill', 'a background colour', '      '], ['A border', 'box lines', '┌────┐'], ['A picture', 'half blocks', '▀▄▀▄▀▄']];
  return <Back><AbsoluteFill style={{ padding: '90px 130px', gap: 40 }}>
    <div style={{ display: 'flex', gap: 20, alignItems: 'center' }}>{(['Your XAML', 'Uno: layout and composition', 'Unico: cells', 'Any terminal'] as const).map((w, i) => <Pill key={w} size={36} from={0.3 + i * 0.9} color={i === 2 ? C.orange : i === 3 ? C.green : C.blue}>{w}</Pill>)}</div>
    <Line from={3.4} size={44} color={C.grey} weight={650}>Uno separates what to draw from how to draw it. Unico is one more way to draw.</Line>
    <div style={{ display: 'grid', gap: 22, marginTop: 14 }}>{map.map(([a, b, show], i) => <Line key={a} from={6.4 + i * 1.75} size={54}><span style={{ display: 'inline-block', width: 330 }}>{a}</span><span style={{ color: C.grey, fontWeight: 600 }}>becomes </span>{b}
      <span style={{ fontFamily: MONO, marginLeft: 40, padding: '2px 18px', borderRadius: 8, color: i === 3 ? C.orange : C.text, background: i === 1 ? C.purple : '#101016', whiteSpace: 'pre' }}>{show}</span></Line>)}</div>
    <Line from={12.6} size={34} color={C.grey} weight={600}>One cell is 8 by 16 layout units, so the app measures itself in columns and rows.</Line></AbsoluteFill></Back>; };

const Roots = ({ len }: { len: number }) => <AbsoluteFill style={{ background: '#000' }}>
  <Film shots={[{ take: 'paint', a: 1.0, b: 13.0, view: [150, 128, 1250] }]} w={1920} h={1080} fill={len} style={{ opacity: 0.4 }} />
  <AbsoluteFill style={{ justifyContent: 'center', padding: '0 150px', gap: 28, color: C.text, fontFamily: 'Inter, Helvetica, Arial, sans-serif' }}>
    <Line from={0.4} size={54} weight={650} color="#e9e9f5">Miguel de Icaza's gui.cs showed that .NET belongs in the terminal.</Line>
    <Line from={4.7} size={84}>Unico is a holiday experiment in that spirit.</Line>
    <div style={{ display: 'flex', gap: 20, marginTop: 10 }}><Pill size={36} from={7.4} color={C.purple}>early preview</Pill><Pill size={36} from={8.3} color={C.green}>open source</Pill><Pill size={36} from={9.4}>on NuGet today</Pill></div></AbsoluteFill></AbsoluteFill>;

const scenes: Scene[] = [
  { say: 'm1', node: len => <Why len={len} /> },
  { say: 'm2', node: () => <What /> },
  { say: 'm3', shots: controls, node: len => <Stage title="Unico.Gallery" shots={controls} len={len}><Tags><Pill size={32} from={0.6} color={C.purple}>stock WinUI controls</Pill><Pill size={32} from={5.4}>keyboard and mouse</Pill></Tags></Stage> },
  { say: 'm4', shots: agent, node: len => <Stage title="Unico.Agent" shots={agent} len={len} /> },
  { say: 'm5', shots: editor, node: len => <Stage title="Unico.Code" shots={editor} len={len}><Tags><Pill size={32} from={4.6} color={C.purple}>about 300 lines of WinUI code</Pill></Tags></Stage> },
  { say: 'm6', shots: ssh, node: len => <Stage title="ssh demo@server" shots={ssh} len={len}><Tags><Pill size={32} from={1.0} color={C.red}>no screen, no display</Pill><Pill size={32} from={11.5} color={C.green}>a real SSH session</Pill><Pill size={34} from={19.5}>SSH into your Uno app</Pill></Tags></Stage> },
  { say: 'm7', node: () => <How /> },
  { say: 'm8', node: len => <Roots len={len} /> },
];
// Scenes change on the song's grid where it is heard: the first one lasts whole bars, and the end card starts on a bar line.
const bars = (s: number) => Math.ceil(s / opening.bar - 0.001) * opening.bar;
const lengths = scenes.map(s => Math.max(said(s.say), s.shots ? seconds(s.shots) : 0) + 0.9);
lengths[0] = bars(lengths[0]!); lengths[lengths.length - 1]! += bars(lengths.reduce((a, b) => a + b, 0)) - lengths.reduce((a, b) => a + b, 0);
const END = 5;
export const movieSeconds = lengths.reduce((a, b) => a + b, 0) + END;
/** For script.mjs: when each line is said. */
export const movieScript = scenes.map((s, i) => ({ say: s.say, at: lengths.slice(0, i).reduce((a, b) => a + b, 0) }));

// The voice is about 15 dB above the soft version at these volumes (measured with ffmpeg volumedetect); keep it near that.
/** One song all through: its opening, then the same chords played softly under the voice, then its build and its ending.
 * The three files share one grid, so each is played from the place the film has reached. Between scenes the groove comes through for a moment. */
const Sound = () => { const bar = opening.bar, soft = 4 * bar, last = movieSeconds - END, sec = (f: number) => f / FPS;
  const cuts = lengths.slice(0, -1).map((_, i) => lengths.slice(0, i + 1).reduce((a, b) => a + b, 0));
  return <><Sequence durationInFrames={frames(soft)}><Audio src={staticFile('music-opening.wav')} volume={0.16} /></Sequence>
    <Sequence from={frames(soft)} durationInFrames={frames(last - soft)}>
      <Audio src={staticFile('music-under.wav')} startFrom={frames(soft)} volume={f => 0.2 * (1 - at(sec(f), last - soft - 2 * bar, 2 * bar))} />
      <Audio src={staticFile('music-groove.wav')} startFrom={frames(soft)} volume={f => 0.2 * Math.max(0, ...cuts.map(c => 1 - Math.abs(soft + sec(f) - c) / 0.8))} /></Sequence>
    <Sequence from={frames(last - 2 * bar)} durationInFrames={frames(2 * bar)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(26 * bar)} volume={f => 0.1 + 0.4 * at(sec(f), 2 * bar - 0.6, 0.6)} /></Sequence>
    <Sequence from={frames(last)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(31 * bar)} volume={0.7} /></Sequence></>; };
export const Movie = () => { let t = 0;
  return <AbsoluteFill style={{ background: C.bg }}><Sound />
    {scenes.map((s, i) => { const from = t, len = lengths[i]!; t += len; return <Sequence key={s.say} from={frames(from)} durationInFrames={frames(len)}>
      {s.node(len)}<Sequence from={frames(0.35)} layout="none"><Narrator say={s.say} /></Sequence>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', padding: '0 220px 34px' }}><Sequence from={frames(0.35)} layout="none"><Words say={s.say} size={36} /></Sequence></AbsoluteFill></Sequence>; })}
    <Sequence from={frames(t)}><EndCard /></Sequence></AbsoluteFill>; };
export { ALL };
