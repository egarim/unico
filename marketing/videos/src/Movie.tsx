// The launch film: why, what, the controls, two apps, SSH, how it works, where it comes from.
import { AbsoluteFill, Audio, Sequence, staticFile } from 'remotion';
import opening from './opening.json';
import type { ReactNode } from 'react';
import { ALL, at, Back, C, Code, EndCard, Film, FPS, frames, Line, Logo, MONO, Narrator, Paced, Pill, said, seconds, T, useT, Window, Words, type Name, type Shot, type View } from './kit';

/** A scene lasts as long as its line, or as its footage if that is longer, and a short breath. */
type Scene = { say: Name; tuned: number; shots?: Shot[]; node: (len: number) => ReactNode };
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
    <Line from={0.3} size={110}>{T('Terminal apps are back.', 'Las apps de terminal volvieron.')}</Line><Line from={2.1} size={50} color="#e9e9f5" weight={650}>{T('Coding agents live there now.', 'Los agentes de código viven ahí.')}</Line>
    <Line from={4.9} size={64} color={C.orange}>{T('What if an Uno Platform app could run there too?', '¿Y si una app de Uno Platform también pudiera correr ahí?')}</Line></AbsoluteFill>
  <div style={{ position: 'absolute', right: 40, top: 28, fontFamily: 'Inter, Helvetica, Arial, sans-serif', fontSize: 22, color: '#d8d8e2', opacity: at(t, 1) }}>{T('Behind: the Izalco volcano, painted by a WinUI app in a terminal.', 'Al fondo: el volcán de Izalco, pintado por una app WinUI en una terminal.')}</div></AbsoluteFill>; };

// The times follow the narrator's line m2: the heads as they are named, the terminal one, then the one line of code.
const HEADS: [string, number][] = [['Windows', 3.7], ['WebAssembly', 4.2], ['iOS', 4.8], ['Android', 4.8], ['macOS', 5.2], ['Linux', 5.2]];
const What = () => <Back><AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 26, paddingBottom: 120 }}>
  <Logo size={80} /><Line from={0.6} size={46} color={C.grey} weight={650}>{T('One app, a head for every platform', 'Una app, un proyecto principal por plataforma')}</Line>
  <div style={{ display: 'flex', gap: 16, alignItems: 'center' }}>{HEADS.map(([name, from]) => <Pill key={name} size={30} from={from} color={C.blue}>{name}</Pill>)}<Pill size={38} from={6.8}>{T('+ the terminal: Unico', '+ la terminal: Unico')}</Pill></div>
  <Code title="Program.cs" size={36} style={{ width: 1180 }} times={[8.5, 8.7, 10.3, 8.9, 9.1, 9.3]} lines={['var host = UnoPlatformHostBuilder.Create()', '    .App(() => new App())', '+    .UseConsole()', '    .UseX11().UseMacOS().UseWin32()', '    .Build();', 'host.Run();']} />
  <div style={{ display: 'flex', gap: 22 }}><Pill size={34} from={11.1} color={C.purple}>{T('same app', 'la misma app')}</Pill><Pill size={34} from={11.7} color={C.purple}>{T('same controls', 'los mismos controles')}</Pill><Pill size={34} from={12.5} color={C.purple}>{T('same code', 'el mismo código')}</Pill><Pill size={34} from={13.2}>{T('characters instead of pixels', 'caracteres en vez de píxeles')}</Pill></div></AbsoluteFill></Back>;

const How = () => { const map: [string, string, string][] = T([['Text', 'characters', 'Hello'], ['A fill', 'a background colour', '      '], ['A border', 'box lines', '┌────┐'], ['A picture', 'half blocks', '▀▄▀▄▀▄']],
    [['El texto', 'caracteres', 'Hola'], ['Un relleno', 'un color de fondo', '      '], ['Un borde', 'líneas de caja', '┌────┐'], ['Una imagen', 'medios bloques', '▀▄▀▄▀▄']]);
  return <Back><AbsoluteFill style={{ padding: '90px 130px', gap: 40 }}>
    <div style={{ display: 'flex', gap: 20, alignItems: 'center' }}>{T(['Your XAML', 'Uno: layout and composition', 'Unico: cells', 'Any terminal'], ['Tu XAML', 'Uno: diseño y composición', 'Unico: celdas', 'Cualquier terminal']).map((w, i) => <Pill key={w} size={36} from={0.3 + i * 0.9} color={i === 2 ? C.orange : i === 3 ? C.green : C.blue}>{w}</Pill>)}</div>
    <Line from={3.4} size={44} color={C.grey} weight={650}>{T('Uno separates what to draw from how to draw it. Unico is one more way to draw.', 'Uno separa qué dibujar de cómo dibujarlo. Unico es una forma más de dibujar.')}</Line>
    <div style={{ display: 'grid', gap: 22, marginTop: 14 }}>{map.map(([a, b, show], i) => <Line key={a} from={6.4 + i * 1.75} size={54}><span style={{ display: 'inline-block', width: T(330, 400) }}>{a}</span><span style={{ color: C.grey, fontWeight: 600 }}>{T('becomes ', 'se vuelve ')}</span>{b}
      <span style={{ fontFamily: MONO, marginLeft: 40, padding: '2px 18px', borderRadius: 8, color: i === 3 ? C.orange : C.text, background: i === 1 ? C.purple : '#101016', whiteSpace: 'pre' }}>{show}</span></Line>)}</div>
    <Line from={12.6} size={34} color={C.grey} weight={600}>{T('One cell is 8 by 16 layout units, so the app measures itself in columns and rows.', 'Una celda mide 8 por 16 unidades de diseño, así la app se mide en columnas y filas.')}</Line></AbsoluteFill></Back>; };

const Roots = ({ len }: { len: number }) => <AbsoluteFill style={{ background: '#000' }}>
  <Film shots={[{ take: 'paint', a: 1.0, b: 13.0, view: [150, 128, 1250] }]} w={1920} h={1080} fill={len} style={{ opacity: 0.4 }} />
  <AbsoluteFill style={{ justifyContent: 'center', padding: '0 150px', gap: 28, color: C.text, fontFamily: 'Inter, Helvetica, Arial, sans-serif' }}>
    <Line from={0.4} size={54} weight={650} color="#e9e9f5">{T("Miguel de Icaza's gui.cs showed that .NET belongs in the terminal.", 'gui.cs, de Miguel de Icaza, demostró que .NET pertenece a la terminal.')}</Line>
    <Line from={4.7} size={84}>{T('Unico is a holiday experiment in that spirit.', 'Unico es un experimento de vacaciones con ese espíritu.')}</Line>
    <div style={{ display: 'flex', gap: 20, marginTop: 10 }}><Pill size={36} from={7.4} color={C.purple}>{T('early preview', 'versión preliminar')}</Pill><Pill size={36} from={8.3} color={C.green}>{T('open source', 'código abierto')}</Pill><Pill size={36} from={9.4}>{T('on NuGet today', 'ya en NuGet')}</Pill></div></AbsoluteFill></AbsoluteFill>;

const scenes: Scene[] = [
  { say: 'm1', tuned: 7.8, node: len => <Why len={len} /> },
  { say: 'm2', tuned: 15.2, node: () => <What /> },
  { say: 'm3', tuned: 8.3, shots: controls, node: len => <Stage title="Unico.Gallery" shots={controls} len={len}><Tags><Pill size={32} from={0.6} color={C.purple}>{T('stock WinUI controls', 'controles estándar de WinUI')}</Pill><Pill size={32} from={5.4}>{T('keyboard and mouse', 'teclado y mouse')}</Pill></Tags></Stage> },
  { say: 'm4', tuned: 5.5, shots: agent, node: len => <Stage title="Unico.Agent" shots={agent} len={len} /> },
  { say: 'm5', tuned: 6.8, shots: editor, node: len => <Stage title="Unico.Code" shots={editor} len={len}><Tags><Pill size={32} from={4.6} color={C.purple}>{T('about 300 lines of WinUI code', 'unas 300 líneas de código WinUI')}</Pill></Tags></Stage> },
  { say: 'm6', tuned: 14.1, shots: ssh, node: len => <Stage title="ssh demo@server" shots={ssh} len={len}><Tags><Pill size={32} from={1.0} color={C.red}>{T('no screen, no display', 'sin pantalla')}</Pill><Pill size={32} from={11.5} color={C.green}>{T('a real SSH session', 'una sesión SSH real')}</Pill><Pill size={34} from={19.5}>{T('SSH into your Uno app', 'Entra por SSH a tu app de Uno')}</Pill></Tags></Stage> },
  { say: 'm7', tuned: 13.5, node: () => <How /> },
  { say: 'm8', tuned: 11.5, node: len => <Roots len={len} /> },
];
// The film opens with two bars of the song alone (bars 2 and 3: slices, the drum, a roll), and the end card starts on a bar line.
const INTRO = 2 * opening.bar, bars = (s: number) => Math.ceil(s / opening.bar - 0.001) * opening.bar;
const lengths = scenes.map(s => Math.max(said(s.say), s.shots ? seconds(s.shots) : 0) + 0.9);
lengths[lengths.length - 1]! += bars(lengths.reduce((a, b) => a + b, INTRO)) - lengths.reduce((a, b) => a + b, INTRO);
const END = 5;
export const movieSeconds = lengths.reduce((a, b) => a + b, INTRO) + END;
/** For script.mjs: when each line is said. */
export const movieScript = scenes.map((s, i) => ({ say: s.say, at: lengths.slice(0, i).reduce((a, b) => a + b, i ? INTRO : 0) }));

/** One song: two bars of it alone, then the same chords held softly and unchanged for as long as someone speaks, then
 * its last bar on the end card. Nothing comes or goes while the voice is on, and the voice is about 21 dB above the
 * soft version at this volume (ffmpeg astats); it was too loud at 15. */
const Sound = () => { const bar = opening.bar, last = movieSeconds - END, sec = (f: number) => f / FPS;
  return <><Sequence durationInFrames={frames(INTRO)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(INTRO)} volume={0.5} /></Sequence>
    <Sequence from={frames(INTRO)} durationInFrames={frames(last - INTRO)}><Audio src={staticFile('music-under.wav')} startFrom={frames(2 * INTRO)} volume={f => 0.1 * (1 - at(sec(f), last - INTRO - 0.8, 0.8))} /></Sequence>
    <Sequence from={frames(last)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(31 * bar)} volume={0.6} /></Sequence></>; };
const Title = () => <AbsoluteFill style={{ background: '#000' }}>
  <Film shots={[{ take: 'places', a: 1.0, b: 1.2, view: PICTURE }]} w={1920} h={1080} fill={INTRO} style={{ opacity: 0.55 }} />
  <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 40, color: C.text, fontFamily: 'Inter, Helvetica, Arial, sans-serif' }}><Logo size={150} /><Line from={0.9} size={56} weight={700}>{T('Your Uno app, in a terminal', 'Tu app de Uno, en una terminal')}</Line></AbsoluteFill></AbsoluteFill>;
export const Movie = () => { let t = INTRO;
  return <AbsoluteFill style={{ background: C.bg }}><Sound /><Sequence durationInFrames={frames(INTRO)}><Title /></Sequence>
    {scenes.map((s, i) => { const from = t, len = lengths[i]!; t += len; return <Sequence key={s.say} from={frames(from)} durationInFrames={frames(len)}>
      <Paced say={s.say} tuned={s.tuned}>{s.node(len)}</Paced><Sequence from={frames(0.35)} layout="none"><Narrator say={s.say} /></Sequence>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', padding: '0 220px 34px' }}><Sequence from={frames(0.35)} layout="none"><Words say={s.say} size={36} /></Sequence></AbsoluteFill></Sequence>; })}
    <Sequence from={frames(t)}><EndCard /></Sequence></AbsoluteFill>; };
export { ALL };
