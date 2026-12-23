import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { LocaleFormatService } from '../../../../core/i18n/locale-format.service';
import { RankingLeader } from '../../../../core/services/ranking.service';
import { HomeLeadersComponent } from './home-leaders.component';

const translations = {
  es: { public: { home: { leaders: { title: 'Líderes', championsTitle: 'Campeones', men: 'Hombres', women: 'Mujeres', fullRanking: 'Ranking completo', points: 'pts' } } } },
};

function leader(categoryId: string, categoryName: string, name: string): RankingLeader {
  return { categoryId, categoryName, name, country: 'Perú', points: 9000, competitorId: null, photoUrl: null };
}

function render(leaders: RankingLeader[], completed = false): HTMLElement {
  TestBed.configureTestingModule({
    imports: [HomeLeadersComponent, TranslocoTestingModule.forRoot({ langs: translations, translocoConfig: { defaultLang: 'es', availableLangs: ['es'] }, preloadLangs: true })],
    providers: [provideRouter([]), { provide: LocaleFormatService, useValue: { number: (n: number) => String(n) } }],
  });
  const fixture = TestBed.createComponent(HomeLeadersComponent);
  fixture.componentRef.setInput('leaders', leaders);
  fixture.componentRef.setInput('year', 2026);
  fixture.componentRef.setInput('completed', completed);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('HomeLeadersComponent', () => {
  it('titles the section "Líderes {year}" while the circuit is running', () => {
    const el = render([leader('m', 'Shortboard Open Hombres', 'Ana Pérez')]);
    expect(el.querySelector('h2')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('Líderes 2026');
  });

  it('titles the section "Campeones {year}" once every event is completed', () => {
    const el = render([leader('m', 'Shortboard Open Hombres', 'Ana Pérez')], true);
    expect(el.querySelector('h2')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('Campeones 2026');
  });

  it('groups men and women of a category into one card', () => {
    const el = render([
      leader('m', 'Shortboard Open Hombres', 'Juan Diego Quispe'),
      leader('w', 'Shortboard Open Mujeres', 'Ana Pérez'),
    ]);
    const cards = el.querySelectorAll('[data-testid="leader-card"]');
    expect(cards.length).toBe(1);
    expect(cards[0].querySelectorAll('[data-testid="leader-row"]').length).toBe(2);
    const surname = cards[0].querySelector('[data-testid="leader-row"] b');
    expect(surname?.textContent?.trim()).toBe('Diego Quispe');
    expect(surname?.classList).toContain('uppercase');
  });

  it('a category without its gender pair renders a single row (Review Focus 3)', () => {
    const el = render([leader('w', 'BodyBoard Mujeres', 'Ana Pérez')]);
    const cards = el.querySelectorAll('[data-testid="leader-card"]');
    expect(cards.length).toBe(1);
    expect(cards[0].querySelectorAll('[data-testid="leader-row"]').length).toBe(1);
  });

  it('links each row to the full ranking of its category', () => {
    const el = render([leader('w', 'BodyBoard Mujeres', 'Ana Pérez')]);
    const link = el.querySelector('[data-testid="leader-row"]') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toContain('category=w');
  });
});
