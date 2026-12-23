import { Component, computed, inject, signal, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { TranslocoModule, provideTranslocoScope } from '@jsverse/transloco';
import { LocaleFormatService } from '../../../core/i18n/locale-format.service';
import { SeoService } from '../../../core/i18n/seo.service';
import { RankingService, RankingCategory, RankingEvent, RankingRow } from '../../../core/services/ranking.service';
import { SurfscoresCreditComponent } from '../../../shared/components/surfscores-credit/surfscores-credit.component';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { PaginationComponent } from '../../../shared/components/pagination/pagination.component';
import { ApiService } from '../../../core/services/api.service';
import { pickCurrentCircuit } from '../../../core/utils/current-circuit.util';
import { CategoryPair, pairCategories } from '../../../shared/utils/category-pairs.util';
import { FlagComponent } from '../../../shared/components/flag/flag.component';
import { RankingTableComponent } from './ranking-table.component';

type Branch = 'men' | 'women';

interface Circuit { id: string; nombre: string; temporada?: number; estado?: string; }

@Component({
  selector: 'app-ranking',
  standalone: true,
  imports: [SurfscoresCreditComponent, LoadingSpinnerComponent, PaginationComponent, TranslocoModule, FlagComponent, RankingTableComponent],
  providers: [provideTranslocoScope('public')],
  template: `
    <!-- Hero -->
    <section class="bg-gradient-to-b from-navy-dark to-navy-deepest pt-12 pb-8 px-4 sm:px-6 lg:px-8 border-b border-navy-mid">
      <div class="max-w-7xl mx-auto">
        <p class="font-accent uppercase tracking-[0.25em] text-cyan-text text-xs mb-2">
          {{ 'public.ranking.kicker' | transloco: { year: currentYear } }}
        </p>
        @if (lastEvent(); as last) {
          <h1 class="font-heading text-3xl md:text-[44px] leading-tight mb-2">{{ 'public.ranking.after' | transloco: { event: last.name } }}</h1>
          <p class="text-[#cbd5e1] text-sm flex items-center gap-2">
            <app-flag [country]="lastEventCountry()" [size]="16" />
            {{ last.location }}
          </p>
        } @else {
          <h1 class="font-heading text-5xl md:text-6xl mb-2">{{ 'public.ranking.title' | transloco: { year: currentYear } }}</h1>
          <p class="text-text-muted text-sm max-w-xl">
            {{ 'public.ranking.intro' | transloco }}
          </p>
        }
        @if (pairs().length > 0) {
          <div class="flex gap-1 mt-6 -mb-8 overflow-x-auto [scrollbar-width:none]" role="tablist">
            @for (pair of pairs(); track pair.key) {
              <button role="tab" type="button" (click)="selectPair(pair)"
                      [attr.aria-selected]="selectedPairKey() === pair.key"
                      class="px-4 py-3 border-b-[3px] font-accent font-semibold uppercase tracking-[0.08em] text-[15px] whitespace-nowrap transition"
                      [class]="selectedPairKey() === pair.key ? 'text-white border-orange-brand' : 'text-[#cbd5e1] border-transparent hover:text-white'">
                {{ pair.label }}
              </button>
            }
          </div>
        }
      </div>
    </section>

    <section class="py-10 px-4 sm:px-6 lg:px-8 bg-navy-deepest min-h-[60vh]">
      <div class="max-w-7xl mx-auto">

        <!-- Category tabs -->
        @if (circuits().length > 0) {
          <div class="flex items-center gap-3 mb-6">
            <label class="font-accent uppercase text-xs text-text-muted tracking-wider" for="ranking-circuit">{{ 'public.ranking.circuit' | transloco }}</label>
            <select id="ranking-circuit" [value]="selectedCircuitId()" (change)="selectCircuit($any($event.target).value)" class="bg-navy-mid/40 border border-navy-mid rounded-md px-3 py-2 text-sm text-text-light">
              @for (circuit of circuits(); track circuit.id) { <option [value]="circuit.id">{{ circuit.nombre }}</option> }
            </select>
          </div>
        }
        @if (selectedPair(); as pair) {
          <div class="inline-flex bg-navy-dark border border-navy-mid rounded-full p-[3px] mb-6" role="group"
               [attr.aria-label]="'public.ranking.branch' | transloco">
            @if (pair.men) {
              <button type="button" (click)="selectBranch('men')" [attr.aria-pressed]="branch() === 'men'"
                      class="px-[18px] py-[7px] rounded-full text-[13px] font-semibold transition"
                      [class]="branch() === 'men' ? 'bg-cyan-brand text-white' : 'text-[#cbd5e1]'">
                {{ (pair.women ? 'public.ranking.men' : 'public.ranking.all') | transloco }}
              </button>
            }
            @if (pair.women) {
              <button type="button" (click)="selectBranch('women')" [attr.aria-pressed]="branch() === 'women'"
                      class="px-[18px] py-[7px] rounded-full text-[13px] font-semibold transition"
                      [class]="branch() === 'women' ? 'bg-cyan-brand text-white' : 'text-[#cbd5e1]'">
                {{ 'public.ranking.women' | transloco }}
              </button>
            }
          </div>
        }

        <!-- Year selector (only if multiple years) -->
        @if (availableYears().length > 1) {
          <div class="flex items-center gap-3 mb-6">
            <span class="font-accent uppercase text-xs text-text-muted tracking-wider">{{ 'public.ranking.season' | transloco }}</span>
            <div class="flex gap-2">
              @for (y of availableYears(); track y) {
                <button
                  (click)="selectYear(y)"
                  [class]="selectedYear() === y
                    ? 'px-3 py-1 rounded font-accent text-xs bg-orange-brand text-white'
                    : 'px-3 py-1 rounded font-accent text-xs border border-navy-mid text-text-muted hover:border-orange-brand/50 transition'">
                  {{ y }}
                </button>
              }
            </div>
          </div>
        }

        <!-- Ranking card -->
        <div class="bg-navy-dark border border-navy-mid rounded-2xl overflow-hidden shadow-2xl shadow-cyan-brand/5">

          <header class="p-5 md:p-6 border-b border-navy-mid flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
            <div class="flex items-center gap-3">
              <span class="live-dot"></span>
              <div>
                <p class="font-accent uppercase text-success-brand tracking-[0.2em] text-xs">
                  @if (cachedAgo()) { {{ cachedAgo() }} } @else { {{ 'public.ranking.live' | transloco }} }
                </p>
                <p class="font-heading text-xl">{{ selectedCatName() }}</p>
              </div>
            </div>
            <p class="text-xs text-text-muted">
              {{ 'public.ranking.competitors' | transloco: { count: totalItems() } }}
            </p>
          </header>

          @if (loading()) {
            <div class="p-8">
              <app-loading-spinner [label]="'public.ranking.loading' | transloco" />
            </div>
          } @else if (error()) {
            <div class="p-10 text-center">
              <p class="text-error-brand mb-3">{{ 'public.ranking.error' | transloco }}</p>
              <button (click)="reload()"
                class="px-5 py-2 border border-cyan-brand text-cyan-text font-accent uppercase text-xs tracking-wider rounded hover:bg-cyan-brand hover:text-navy-deepest transition">
                {{ 'public.ranking.retry' | transloco }}
              </button>
            </div>
          } @else if (rows().length === 0) {
            <p class="text-text-muted text-sm py-12 text-center">{{ 'public.ranking.empty' | transloco }}</p>
          } @else {
            <app-ranking-table [events]="events()" [rows]="rows()" />

            <div class="px-4 py-4 border-t border-navy-mid text-xs text-[#9fb7cc]">
              <p class="sr-only">{{ 'public.ranking.legendTitle' | transloco }}</p>
              <div class="flex flex-wrap gap-x-5 gap-y-1 mb-2">
                <span><span class="text-[#22c55e]">▲2</span> / <span class="text-[#ef4444]">▼1</span> {{ 'public.ranking.legendMovement' | transloco }}</span>
                <span><span class="line-through text-[#5d7a96] decoration-[rgba(239,68,68,0.75)]">1.220</span> {{ 'public.ranking.legendDropped' | transloco }}</span>
                <span>– {{ 'public.ranking.legendMissed' | transloco }}</span>
                <span><span class="text-[#f5c542]">●</span> {{ 'public.ranking.legendLeader' | transloco }}</span>
              </div>
              @if (events().length > 0) {
                <p class="mb-1">{{ 'public.ranking.legendEvents' | transloco }}</p>
                <ol class="grid gap-x-6 gap-y-1 sm:grid-cols-2 lg:grid-cols-3">
                  @for (event of events(); track event.id) {
                    <li><span class="text-text-light font-medium">{{ event.location.split(',')[0] }}</span>: {{ event.name }}</li>
                  }
                </ol>
              }
            </div>

            <!-- Pagination -->
            @if (totalPages() > 1) {
              <div class="px-4 py-4 border-t border-navy-mid flex justify-center">
                <app-pagination
                  [currentPage]="currentPage()"
                  [totalPages]="totalPages()"
                  [totalItems]="totalItems()"
                  (pageChange)="goToPage($event)" />
              </div>
            }
          }

          <footer class="p-5 border-t border-navy-mid bg-navy-deepest/40 flex justify-center">
            <app-surfscores-credit />
          </footer>
        </div>

      </div>
    </section>
  `,
})
export class RankingComponent implements OnInit {
  private rankingService = inject(RankingService);
  private api = inject(ApiService);
  private seo = inject(SeoService);
  readonly format = inject(LocaleFormatService);

  readonly currentYear = new Date().getFullYear();

  private route = inject(ActivatedRoute);

  categories = signal<RankingCategory[]>([]);
  pairs = computed<CategoryPair[]>(() => pairCategories(this.categories()));
  selectedPairKey = signal('');
  selectedPair = computed(() => this.pairs().find(p => p.key === this.selectedPairKey()) ?? null);
  branch = signal<Branch>('men');
  lastEvent = signal<RankingEvent | null>(null);
  lastEventCountry = computed(() => this.lastEvent()?.location.split(',').at(-1)?.trim() ?? '');
  selectedCatId = signal('');
  selectedCatName = signal('');
  availableYears = signal<number[]>([]);
  selectedYear = signal(this.currentYear);

  events = signal<RankingEvent[]>([]);
  rows = signal<RankingRow[]>([]);
  loading = signal(true);
  error = signal(false);
  cachedAgo = signal('');
  currentPage = signal(1);
  totalPages = signal(1);
  totalItems = signal(0);
  circuits = signal<Circuit[]>([]);
  selectedCircuitId = signal('');

  ngOnInit(): void {
    this.seo.setPageMeta({ scope: 'public', descriptionKey: 'ranking.meta.description' });
    this.init();
  }

  private async init(): Promise<void> {
    try {
      const circuitsResponse = await this.api.get<any>('/circuits?limit=100');
      const circuits: Circuit[] = circuitsResponse?.data ?? [];
      this.circuits.set(circuits);
      const currentCircuit = pickCurrentCircuit(circuits);
      this.selectedCircuitId.set(currentCircuit?.id ?? circuits[0]?.id ?? '');
      const cats = await this.rankingService.getCategories(this.selectedCircuitId() || undefined);
      this.categories.set(cats);
      const requested = this.route.snapshot.queryParamMap.get('category');
      const initial = cats.find(c => c.id === requested) ?? this.firstCategory();
      if (initial) {
        await this.selectCategory(initial);
      } else {
        this.loading.set(false);
      }
    } catch {
      this.error.set(true);
      this.loading.set(false);
    }
  }

  async selectPair(pair: CategoryPair): Promise<void> {
    const branch: Branch = (this.branch() === 'women' && pair.women) || !pair.men ? 'women' : 'men';
    const cat = branch === 'women' ? pair.women : pair.men;
    if (cat) await this.selectCategory(cat);
  }

  async selectBranch(branch: Branch): Promise<void> {
    const cat = branch === 'women' ? this.selectedPair()?.women : this.selectedPair()?.men;
    if (cat) await this.selectCategory(cat);
  }

  /** La primera pestaña (Shortboard Open si existe), rama Hombres si la tiene. */
  private firstCategory(): RankingCategory | undefined {
    const first = this.pairs()[0];
    return first?.men ?? first?.women;
  }

  async selectCategory(cat: RankingCategory): Promise<void> {
    if (cat.id === this.selectedCatId()) return;
    const pair = this.pairs().find(p => p.men?.id === cat.id || p.women?.id === cat.id);
    this.selectedPairKey.set(pair?.key ?? '');
    this.branch.set(pair?.women?.id === cat.id ? 'women' : 'men');
    this.selectedCatId.set(cat.id);
    this.selectedCatName.set(cat.nombre);
    const years = cat.availableYears ?? [];
    const defaultYear = years.at(-1) ?? this.currentYear;
    this.availableYears.set(years);
    this.selectedYear.set(defaultYear);
    await this.fetchRanking(cat.id, defaultYear, 1);
  }

  async selectCircuit(circuitId: string): Promise<void> {
    if (circuitId === this.selectedCircuitId()) return;
    this.selectedCircuitId.set(circuitId);
    this.loading.set(true);
    const categories = await this.rankingService.getCategories(circuitId);
    this.categories.set(categories);
    this.selectedCatId.set('');
    const first = this.firstCategory();
    if (first) {
      await this.selectCategory(first);
    } else {
      this.rows.set([]);
      this.loading.set(false);
    }
  }

  async selectYear(year: number): Promise<void> {
    if (year === this.selectedYear()) return;
    this.selectedYear.set(year);
    await this.fetchRanking(this.selectedCatId(), year, 1);
  }

  async goToPage(page: number): Promise<void> {
    await this.fetchRanking(this.selectedCatId(), this.selectedYear(), page);
  }

  reload(): void {
    this.error.set(false);
    this.fetchRanking(this.selectedCatId(), this.selectedYear(), this.currentPage());
  }

  private async fetchRanking(catId: string, year: number, page: number): Promise<void> {
    this.loading.set(true);
    this.error.set(false);
    try {
      const result = await this.rankingService.getRanking(catId, year, page, 20, this.selectedCircuitId() || undefined);
      this.events.set(result.events);
      this.lastEvent.set(result.lastEvent);
      this.rows.set(result.rows);
      this.currentPage.set(result.currentPage);
      this.totalPages.set(result.totalPages);
      this.totalItems.set(result.totalItems);
      this.cachedAgo.set(this.rankingService.cachedAgo(result.cachedAt));
    } catch {
      this.error.set(true);
      this.rows.set([]);
    } finally {
      this.loading.set(false);
    }
  }
}
