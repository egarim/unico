// The short films, upright (1080x1920): one idea each, readable without sound.
import { AbsoluteFill, Audio, Sequence, staticFile } from 'remotion';
import opening from './opening.json';
import type { ReactNode } from 'react';
import { Back, C, Code, EndCard, Film, frames, Line, Logo, Narrator, Paced, Pill, said, seconds, T, Words, type Name, type Shot, type View } from './kit';

// A 1000x900 box shows a 1200-wide part of the take, so the text stays readable on a phone.
// The box shows 1080 of the take's 1088 rows at that width, so a 1200-wide view cannot move down; a narrower one can.
const BW = 1000, BH = 900, LEFT: View = [0, 0, 1200], MID: View = [330, 0, 1200], LOW: View = [0, 300, 870];
type Short = { say: Name; tuned: number; title: ReactNode; shots: Shot[]; tags: [number, string][]; top?: ReactNode };
export const shorts = {
  ssh: { say: 's-ssh', tuned: 14.7, title: T(<>You can <span style={{ color: C.orange }}>SSH</span> into your Uno app.</>, <>Entra por <span style={{ color: C.orange }}>SSH</span> a tu app de Uno.</>), tags: T([[0.5, 'an Uno Platform app'], [3, 'a Linux server, no screen'], [8, 'a real SSH session'], [13, 'mouse and keyboard']], [[0.5, 'una app de Uno Platform'], [3, 'un servidor Linux sin pantalla'], [8, 'una sesión SSH real'], [13, 'mouse y teclado']]),
    shots: [{ take: 'ssh', a: 1.6, b: 9.0, view: [0, 300, 1100] }, { take: 'ssh', a: 13.6, b: 22.4, view: LEFT }, { take: 'ssh', a: 22.4, b: 27.4, view: LEFT, to: MID, move: [0.2, 1.4] }] },
  code: { say: 's-code', tuned: 13.8, title: T(<>A code editor, in a <span style={{ color: C.orange }}>terminal</span>.</>, <>Un editor de código, en una <span style={{ color: C.orange }}>terminal</span>.</>), tags: T([[4.5, 'an Uno Platform app'], [6.5, 'ordinary WinUI code'], [10.5, 'drawn with characters']], [[4.5, 'una app de Uno Platform'], [6.5, 'código WinUI normal'], [10.5, 'dibujado con caracteres']]),
    shots: [{ take: 'code', a: 2.6, b: 7.4, view: LEFT }, { take: 'code', a: 7.4, b: 12.4, view: LEFT, to: MID, move: [0.2, 1.4] }, { take: 'code', a: 2.6, b: 7.8, view: MID }] },
  line: { say: 's-line', tuned: 17.7, title: T(<>One line. <span style={{ color: C.orange }}>UseConsole()</span></>, <>Una línea. <span style={{ color: C.orange }}>UseConsole()</span></>), tags: T([[6.5, 'add the package'], [9, 'one line'], [12, 'stock WinUI controls'], [16, 'no rewrite']], [[6.5, 'agrega el paquete'], [9, 'una línea'], [12, 'controles estándar de WinUI'], [16, 'sin reescribir']]),
    shots: [{ take: 'gallery', a: 2.6, b: 9.9, view: [0, 0, 1000] }, { take: 'gallery', a: 2.6, b: 9.9, view: [0, 380, 1000] }, { take: 'gallery', a: 4.0, b: 9.0, view: [200, 150, 1000] }],
    top: <Code title="Program.cs" size={30} style={{ width: BW }} times={[7.0, 7.2, 9.6, 7.4]} lines={['UnoPlatformHostBuilder.Create()', '    .App(() => new App())', '+    .UseConsole()', '    .Build().Run();']} /> },
  agent: { say: 's-agent', tuned: 15.6, title: T(<>Agents live in the terminal. Now <span style={{ color: C.orange }}>your Uno app</span> can too.</>, <>Los agentes viven en la terminal. Ahora <span style={{ color: C.orange }}>tu app de Uno</span> también.</>), tags: T([[9.5, 'a normal Uno app'], [11.5, 'drawn with characters'], [13, 'same XAML, same controls']], [[9.5, 'una app de Uno normal'], [11.5, 'dibujada con caracteres'], [13, 'el mismo XAML, los mismos controles']]),
    shots: [{ take: 'agent', a: 1.2, b: 5.0, view: LEFT }, { take: 'agent', a: 5.0, b: 12.0, view: LEFT, to: LOW, move: [1.5, 3.5] }, { take: 'agent', a: 12.0, b: 18.0, view: LEFT }] },
  paint: { say: 's-paint', tuned: 13.4, title: T(<>El Salvador, painted by a <span style={{ color: C.orange }}>XAML app</span> in a terminal.</>, <>El Salvador, pintado por una <span style={{ color: C.orange }}>app XAML</span> en una terminal.</>), tags: [[0.6, 'Izalco'], [6.2, 'Coatepeque'], [12.2, 'Suchitoto'], [18.2, 'El Tunco']],
    shots: [{ take: 'places', a: 3.0, b: 9.0, view: [300, 128, 1200] }, { take: 'places', a: 13.0, b: 19.0, view: [300, 128, 1200] }, { take: 'places', a: 22.0, b: 28.0, view: [330, 128, 1200] }, { take: 'places', a: 33.0, b: 39.0, view: [360, 128, 1200] }] },
} satisfies Record<string, Short>;
export type ShortName = keyof typeof shorts;
const END = 3.2, INTRO = 2 * opening.bar;   // the intro is bars 2 and 3 of the opening's music: slices, the drum, a roll
const body = (s: Short) => Math.ceil(Math.max(said(s.say) + 1, seconds(s.shots)) / opening.bar) * opening.bar;   // whole bars, so the ending comes in on the beat
export const shortSeconds = (name: ShortName) => INTRO + body(shorts[name]) + END;

export const Upright = ({ name }: { name: ShortName }) => { const s: Short = shorts[name], len = body(s); const tall = name === 'paint' ? 586 : T(BH, 800);   // Spanish titles and captions take a line more   // the painting is wider than it is tall
  return <Back>
    <Sequence durationInFrames={frames(INTRO)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(INTRO)} volume={0.5} />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 90, padding: '0 50px', textAlign: 'center' }}><Logo size={84} /><Line from={0.05} size={118}>{s.title}</Line></AbsoluteFill></Sequence>
    <Sequence from={frames(INTRO)} durationInFrames={frames(len)}><Audio src={staticFile('music-under.wav')} startFrom={frames(2 * INTRO)} volume={0.1} />
      <Paced say={s.say} tuned={s.tuned}><AbsoluteFill style={{ padding: '120px 40px 0', alignItems: 'center', gap: 44 }}>
        <div style={{ width: BW, textAlign: 'center' }}><Line from={0.1} size={78}>{s.title}</Line>
          {/* what the viewer needs to know before anything else, for someone who has heard of neither */}
          <div style={{ height: 18 }} /><Line from={0.6} size={34} color={C.grey} weight={600}>{T('Unico runs an Uno Platform app (C#, WinUI) in a terminal', 'Unico corre una app de Uno Platform (C#, WinUI) en una terminal')}</Line></div>
        {s.top}
        <div style={{ borderRadius: 22, overflow: 'hidden', border: `3px solid ${C.line}`, boxShadow: '0 30px 80px #000a' }}><Film shots={s.shots} w={BW} h={s.top ? T(700, 620) : tall} fill={len} /></div>
        <div style={{ width: BW, display: 'flex', flexWrap: 'wrap', gap: 16, justifyContent: 'center' }}>{s.tags.map(([from, text], i) => <Pill key={text} size={38} from={from} color={i % 2 ? C.orange : C.purple}>{text}</Pill>)}</div>
      </AbsoluteFill></Paced>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', padding: '0 60px 190px' }}><Sequence from={frames(0.3)} layout="none"><Words say={s.say} size={42} /></Sequence></AbsoluteFill>
      <Sequence from={frames(0.3)} layout="none"><Narrator say={s.say} /></Sequence>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', paddingBottom: 70, opacity: 0.9 }}><Logo size={34} /></AbsoluteFill>
    </Sequence>
    <Sequence from={frames(INTRO + len)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(31 * opening.bar)} volume={0.7} /><EndCard tall /></Sequence></Back>; };
