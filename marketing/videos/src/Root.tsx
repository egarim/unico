import { Composition } from 'remotion';
import { FPS, frames } from './kit';
import { Movie, movieSeconds } from './Movie';
import { Opening, openingSeconds } from './Opening';
import { shorts, shortSeconds, Upright, type ShortName } from './Shorts';
export const Root = () => <>
  <Composition id="movie" component={Movie} width={1920} height={1080} fps={FPS} durationInFrames={frames(movieSeconds)} />
  <Composition id="opening" component={Opening} width={1920} height={1080} fps={FPS} durationInFrames={frames(openingSeconds)} />
  <Composition id="opening-reel" component={Opening} width={1080} height={1920} fps={FPS} durationInFrames={frames(openingSeconds)} />
  {(Object.keys(shorts) as ShortName[]).map(name => <Composition key={name} id={`short-${name}`} component={Upright} width={1080} height={1920} fps={FPS} durationInFrames={frames(shortSeconds(name))} defaultProps={{ name }} />)}
</>;
