import { Injectable, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { ApiService } from './api.service';
import { flagForCountryName } from '../utils/country-flag.util';

export interface RankingCategory {
  id: string;
  nombre: string;
  availableYears: number[];
}

/** Evento con resultados en la categoría: una columna de la tabla. */
export interface RankingEvent {
  id: string;
  name: string;
  location: string;
}

export interface RankingScore {
  points: number;
  /** True si estos puntos suman al total. */
  counts: boolean;
}

export interface RankingRow {
  position: number;
  name: string;
  country: string;
  flag: string;
  points: number;
  events: number;
  change: number;
  /** Un puntaje por evento, en el mismo orden que RankingResult.events. */
  scores: RankingScore[];
}

export interface RankingResult {
  categoryId: string;
  categoryName: string;
  year: number;
  cachedAt: Date | null;
  attribution: string;
  events: RankingEvent[];
  rows: RankingRow[];
  totalPages: number;
  currentPage: number;
  totalItems: number;
}

@Injectable({ providedIn: 'root' })
export class RankingService {
  private transloco = inject(TranslocoService);
  private api = inject(ApiService);

  async getCategories(circuitId?: string): Promise<RankingCategory[]> {
    const res = await this.api.get<any>(`/rankings/categories${circuitId ? `?circuitId=${encodeURIComponent(circuitId)}` : ''}`);
    return (res?.data ?? []).map((d: any) => ({
      id: d.id ?? '',
      nombre: d.nombre ?? '',
      availableYears: Array.isArray(d.availableYears) ? d.availableYears : [],
    }));
  }

  async getRanking(
    categoryId: string,
    year?: number,
    page = 1,
    limit = 10,
    circuitId?: string,
  ): Promise<RankingResult> {
    let path = `/rankings?categoryId=${encodeURIComponent(categoryId)}&page=${page}&limit=${limit}`;
    if (year) path += `&year=${year}`;
    if (circuitId) path += `&circuitId=${encodeURIComponent(circuitId)}`;

    const res = await this.api.get<any>(path);

    const events: RankingEvent[] = (res?.rankedEvents ?? []).map((e: any) => ({
      id: e.id ?? '',
      name: e.name ?? '',
      location: e.location ?? '',
    }));

    return {
      categoryId: res?.categoryId ?? categoryId,
      categoryName: res?.categoryName ?? '',
      year: res?.year ?? new Date().getFullYear(),
      cachedAt: res?.cachedAt ? new Date(res.cachedAt) : null,
      attribution: res?.attribution ?? 'Results by SurfScores.com',
      events,
      rows: (res?.data ?? []).map((e: any, i: number): RankingRow => {
        const country = e.country ?? '';
        const byEvent = new Map<string, any>((e.eventPoints ?? []).map((p: any) => [p.eventId, p]));
        return {
          position: e.pos ?? i + 1,
          name: e.name ?? '',
          country,
          flag: flagForCountryName(country),
          points: e.points ?? 0,
          events: e.events ?? 0,
          change: e.variation ?? 0,
          scores: events.map(event => ({
            points: byEvent.get(event.id)?.points ?? 0,
            counts: byEvent.get(event.id)?.counts ?? false,
          })),
        };
      }),
      totalPages: res?.pagination?.totalPages ?? 1,
      currentPage: res?.pagination?.currentPage ?? 1,
      totalItems: res?.pagination?.totalItems ?? 0,
    };
  }

  flagOf(country: string): string {
    return flagForCountryName(country);
  }

  cachedAgo(date: Date | null): string {
    if (!date) return '';
    const mins = Math.floor((Date.now() - date.getTime()) / 60000);
    if (mins < 1) return this.transloco.translate('common.ago.now');
    if (mins < 60) return this.transloco.translate('common.ago.minutes', { n: mins });
    return this.transloco.translate('common.ago.hours', { n: Math.floor(mins / 60) });
  }
}
