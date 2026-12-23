import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { ApiService } from './api.service';
import { RankingService } from './ranking.service';

describe('RankingService', () => {
  function serviceReturning(response: unknown): RankingService {
    TestBed.configureTestingModule({
      providers: [
        { provide: ApiService, useValue: { get: () => Promise.resolve(response) } },
        { provide: TranslocoService, useValue: {} },
      ],
    });
    return TestBed.inject(RankingService);
  }

  it('aligns scores with the event columns and fills missed events with 0', async () => {
    const service = serviceReturning({
      rankedEvents: [{ id: 'a', name: 'A' }, { id: 'b', name: 'B' }, { id: 'c', name: 'C' }],
      data: [{ name: 'Ana', eventPoints: [{ eventId: 'c', points: 500, counts: true }, { eventId: 'a', points: 200, counts: false }] }],
    });

    const { rows } = await service.getRanking('cat');

    expect(rows[0].scores).toEqual([
      { points: 200, counts: false, played: true },
      { points: 0, counts: false, played: false },
      { points: 500, counts: true, played: true },
    ]);
  });

  it('shows no event columns for rankings saved before the per-event detail', async () => {
    const { events, rows } = await serviceReturning({ data: [{ name: 'Ana', points: 900 }] }).getRanking('cat');

    expect(events).toEqual([]);
    expect(rows[0].scores).toEqual([]);
    expect(rows[0].points).toBe(900);
  });

  it('maps competitor id and photo, and the last ranked event', async () => {
    const result = await serviceReturning({
      rankedEvents: [{ id: 'a', name: 'Punta Rocas', location: 'Lima, PER' }, { id: 'b', name: 'Montañita', location: 'Montañita, ECU' }],
      data: [{ name: 'Ana', competitorId: 'c1', photoUrl: 'https://cdn.test/ana.webp' }],
    }).getRanking('cat');

    expect(result.rows[0].competitorId).toBe('c1');
    expect(result.rows[0].photoUrl).toBe('https://cdn.test/ana.webp');
    expect(result.lastEvent?.name).toBe('Montañita');
  });

  it('uses null photo and id for entries saved before the competitor link', async () => {
    const result = await serviceReturning({ data: [{ name: 'Ana' }] }).getRanking('cat');

    expect(result.rows[0].competitorId).toBeNull();
    expect(result.rows[0].photoUrl).toBeNull();
    expect(result.lastEvent).toBeNull();
  });
});
