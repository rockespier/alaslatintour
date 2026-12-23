import { routeState } from './route.util';

const ev = (start: string, end: string) => ({ fechaInicio: `${start}T00:00:00Z`, fechaFin: `${end}T00:00:00Z` });
const season = [ev('2026-01-10', '2026-01-12'), ev('2026-03-10', '2026-03-12'), ev('2026-05-10', '2026-05-12')];
const day = (iso: string) => new Date(`${iso}T12:00:00`);

describe('routeState', () => {
  it('highlights the event in progress as live', () => {
    expect(routeState(season, day('2026-03-11'))).toEqual({ initialIndex: 1, highlightIndex: 1, tag: 'live' });
  });

  it('starts at the first upcoming event and highlights the last finished one', () => {
    expect(routeState(season, day('2026-04-01'))).toEqual({ initialIndex: 2, highlightIndex: 1, tag: 'last' });
  });

  it('counts the last day of an event as in progress', () => {
    expect(routeState(season, day('2026-03-12'))).toEqual({ initialIndex: 1, highlightIndex: 1, tag: 'live' });
  });

  it('without upcoming events starts and highlights the last one (Review Focus 4)', () => {
    expect(routeState(season, day('2026-12-01'))).toEqual({ initialIndex: 2, highlightIndex: 2, tag: 'last' });
  });

  it('before the season highlights the first event as next', () => {
    expect(routeState(season, day('2026-01-01'))).toEqual({ initialIndex: 0, highlightIndex: 0, tag: 'next' });
  });

  it('handles an empty season', () => {
    expect(routeState([], day('2026-01-01'))).toEqual({ initialIndex: -1, highlightIndex: -1, tag: null });
  });
});
