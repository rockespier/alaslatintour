import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { LocaleFormatService } from '../../../core/i18n/locale-format.service';
import { RankingEvent, RankingRow } from '../../../core/services/ranking.service';
import { RankingTableComponent } from './ranking-table.component';

const events: RankingEvent[] = [
  { id: 'a', name: 'Punta Rocas', location: 'Lima, PER' },
  { id: 'b', name: 'Montañita', location: 'Montañita, ECU' },
];

function row(position: number, change: number, overrides: Partial<RankingRow> = {}): RankingRow {
  return {
    position,
    name: `Surfer Number${position}`,
    country: 'Perú',
    flag: '',
    points: 1000 - position,
    events: 2,
    change,
    competitorId: null,
    photoUrl: null,
    scores: [
      { points: 500, counts: true, played: true },
      { points: 300, counts: false, played: true },
    ],
    ...overrides,
  };
}

describe('RankingTableComponent', () => {
  let fixture: ComponentFixture<RankingTableComponent>;

  function render(rows: RankingRow[]): HTMLElement {
    TestBed.configureTestingModule({
      imports: [RankingTableComponent, TranslocoTestingModule.forRoot({ langs: { es: {} } })],
      providers: [{ provide: LocaleFormatService, useValue: { number: (n: number) => String(n) } }],
    });
    fixture = TestBed.createComponent(RankingTableComponent);
    fixture.componentRef.setInput('events', events);
    fixture.componentRef.setInput('rows', rows);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('highlights the leader avatar and name', () => {
    const el = render([row(1, 0), row(2, 0)]);
    const first = el.querySelectorAll('tbody tr')[0];
    expect(first.classList).toContain('is-leader');
    expect(first.querySelector('app-competitor-avatar span')?.className).toContain('ring-2');
    const second = el.querySelectorAll('tbody tr')[1];
    expect(second.querySelector('app-competitor-avatar span')?.className).not.toContain('ring-2');
  });

  it('strikes through dropped scores', () => {
    const cells = render([row(1, 0)]).querySelectorAll('tbody tr td.score');
    expect(cells[0].classList).not.toContain('line-through');
    expect(cells[1].classList).toContain('line-through');
  });

  it('shows a dash for events the surfer missed', () => {
    const cells = render([
      row(1, 0, { scores: [{ points: 0, counts: false, played: false }, { points: 300, counts: true, played: true }] }),
    ]).querySelectorAll('tbody tr td.score');
    expect(cells[0].textContent?.trim()).toBe('–');
  });

  it('shows movement up, down and none', () => {
    const changes = Array.from(render([row(1, 3), row(2, -2), row(3, 0)]).querySelectorAll('tbody tr td.change'))
      .map(td => td.textContent?.replace(/\s+/g, ''));
    expect(changes).toEqual(['▲3', '▼2', '–']);
  });

  it('splits the name with the surname in its own line', () => {
    const el = render([row(1, 0, { name: 'Alex Suárez' })]);
    expect(el.querySelector('tbody .first-name')?.textContent?.trim()).toBe('Alex');
    expect(el.querySelector('tbody .last-name')?.textContent?.trim()).toBe('Suárez');
  });
});
