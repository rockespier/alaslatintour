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
      { points: 200, counts: false },
      { points: 0, counts: false },
      { points: 500, counts: true },
    ]);
  });

  it('shows no event columns for rankings saved before the per-event detail', async () => {
    const { events, rows } = await serviceReturning({ data: [{ name: 'Ana', points: 900 }] }).getRanking('cat');

    expect(events).toEqual([]);
    expect(rows[0].scores).toEqual([]);
    expect(rows[0].points).toBe(900);
  });
});
