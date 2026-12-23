import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { ApiService } from '../../../../core/services/api.service';
import { LocaleFormatService } from '../../../../core/i18n/locale-format.service';
import { RankingService } from '../../../../core/services/ranking.service';
import { HomeStripComponent } from './home-strip.component';

async function render(enabled: boolean): Promise<HTMLElement> {
  const api = {
    get: (path: string) => Promise.resolve(
      path.startsWith('/public/home-config')
        ? { leadersAndRouteEnabled: enabled }
        : { data: [{ id: 'e1', nombre: 'Punta Rocas', ciudad: 'Lima', pais: 'Perú', stars: 4, estado: 'Completado', fechaInicio: '2026-03-10T00:00:00Z', fechaFin: '2026-03-12T00:00:00Z' }] }),
  };
  const ranking = {
    getLeaders: () => Promise.resolve({
      circuitId: 'c1', year: 2026, circuitCompleted: false,
      leaders: [{ categoryId: 'm', categoryName: 'Shortboard Open Hombres', name: 'Ana Pérez', country: 'Perú', points: 1, competitorId: null, photoUrl: null }],
    }),
  };
  TestBed.configureTestingModule({
    imports: [HomeStripComponent, TranslocoTestingModule.forRoot({ langs: { es: {} } })],
    providers: [
      provideRouter([]),
      { provide: ApiService, useValue: api },
      { provide: RankingService, useValue: ranking },
      { provide: LocaleFormatService, useValue: { number: (n: number) => String(n), dateRange: () => '10–12 mar' } },
    ],
  });
  const fixture = TestBed.createComponent(HomeStripComponent);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('HomeStripComponent', () => {
  it('renders leaders and tour route when the admin toggle is on', async () => {
    const el = await render(true);
    expect(el.querySelector('app-home-leaders')).not.toBeNull();
    expect(el.querySelector('app-home-route')).not.toBeNull();
  });

  it('renders neither section when the admin toggle is off', async () => {
    const el = await render(false);
    expect(el.querySelector('app-home-leaders')).toBeNull();
    expect(el.querySelector('app-home-route')).toBeNull();
  });
});
