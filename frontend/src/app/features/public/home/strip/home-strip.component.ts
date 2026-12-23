import { Component, OnInit, PLATFORM_ID, TransferState, inject, makeStateKey, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ApiService } from '../../../../core/services/api.service';
import { RankingLeaders, RankingService } from '../../../../core/services/ranking.service';
import { HomeLeadersComponent } from '../leaders/home-leaders.component';
import { HomeRouteComponent, RouteStop } from '../route/home-route.component';

interface StripData {
  enabled: boolean;
  leaders: RankingLeaders | null;
  stops: RouteStop[];
}

/**
 * Secciones "Líderes" y "Ruta del tour" debajo del hero. Se muestran solo si el admin las tiene
 * activas (GET /public/home-config). Los datos se resuelven en SSR y viajan reducidos al navegador.
 */
@Component({
  selector: 'app-home-strip',
  standalone: true,
  imports: [HomeLeadersComponent, HomeRouteComponent],
  template: `
    @if (data(); as d) {
      @if (d.enabled) {
        @if (d.leaders && d.leaders.leaders.length > 0) {
          <app-home-leaders [leaders]="d.leaders.leaders" [year]="d.leaders.year" [completed]="d.leaders.circuitCompleted" />
        }
        @if (d.stops.length > 0) {
          <app-home-route [events]="d.stops" [year]="d.leaders?.year ?? currentYear" />
        }
      }
    } @else {
      <div class="min-h-[300px] bg-navy-deepest px-4 py-8 sm:px-6 lg:px-8" aria-hidden="true">
        <div class="mx-auto flex max-w-7xl gap-2.5 overflow-hidden">
          @for (i of [1, 2, 3, 4]; track i) {
            <div class="h-[150px] w-[262px] shrink-0 animate-pulse rounded-2xl bg-white/5 motion-reduce:animate-none"></div>
          }
        </div>
      </div>
    }
  `,
})
export class HomeStripComponent implements OnInit {
  private api = inject(ApiService);
  private ranking = inject(RankingService);
  private platformId = inject(PLATFORM_ID);
  private transferState = inject(TransferState);

  readonly currentYear = new Date().getFullYear();
  data = signal<StripData | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.data.set(await this.transferred('home-strip', () => this.load()));
    } catch {
      this.data.set({ enabled: false, leaders: null, stops: [] });
    }
  }

  private async load(): Promise<StripData> {
    const config = await this.api.get<any>('/public/home-config').catch(() => null);
    const enabled = config?.leadersAndRouteEnabled !== false;
    if (!enabled) return { enabled, leaders: null, stops: [] };

    const leaders = await this.ranking.getLeaders().catch(() => null);
    const stops = leaders?.circuitId ? await this.loadStops(leaders.circuitId) : [];
    return { enabled, leaders, stops };
  }

  private async loadStops(circuitId: string): Promise<RouteStop[]> {
    const res = await this.api.get<any>(`/events?circuitId=${encodeURIComponent(circuitId)}&limit=100&page=1`, { transferCache: false })
      .catch(() => null);
    return ((res?.data ?? []) as any[])
      .filter(e => e.estado !== 'Cancelado' && e.estado !== 'Borrador')
      .map(e => ({
        id: e.id, nombre: e.nombre ?? '', ciudad: e.ciudad ?? '', pais: e.pais ?? '',
        stars: e.stars ?? 0, fechaInicio: e.fechaInicio, fechaFin: e.fechaFin ?? e.fechaInicio,
      }))
      .sort((a, b) => a.fechaInicio.localeCompare(b.fechaInicio));
  }

  private async transferred<T>(key: string, load: () => Promise<T>): Promise<T> {
    const stateKey = makeStateKey<T>(key);
    if (this.transferState.hasKey(stateKey)) {
      const value = this.transferState.get(stateKey, null as T);
      this.transferState.remove(stateKey);
      return value;
    }
    const value = await load();
    if (!isPlatformBrowser(this.platformId)) this.transferState.set(stateKey, value);
    return value;
  }
}
