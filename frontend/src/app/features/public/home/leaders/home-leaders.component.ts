import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoModule } from '@jsverse/transloco';
import { LocaleFormatService } from '../../../../core/i18n/locale-format.service';
import { RankingCategory, RankingLeader } from '../../../../core/services/ranking.service';
import { LocalizePathPipe } from '../../../../shared/pipes/localize-path.pipe';
import { pairCategories } from '../../../../shared/utils/category-pairs.util';
import { CompetitorAvatarComponent } from '../../../../shared/components/competitor-avatar/competitor-avatar.component';
import { FlagComponent } from '../../../../shared/components/flag/flag.component';
import { ScrollRailComponent } from '../../../../shared/components/scroll-rail/scroll-rail.component';
import { SurfscoresCreditComponent } from '../../../../shared/components/surfscores-credit/surfscores-credit.component';
import { splitName } from '../../ranking/ranking-table.component';

interface LeaderCard {
  label: string;
  rows: { leader: RankingLeader; branch: 'men' | 'women'; first: string; last: string }[];
}

/** "Líderes {año}" (o "Campeones {año}" al completarse el circuito): una tarjeta por par de categorías. */
@Component({
  selector: 'app-home-leaders',
  standalone: true,
  imports: [RouterLink, TranslocoModule, LocalizePathPipe, CompetitorAvatarComponent, FlagComponent, ScrollRailComponent, SurfscoresCreditComponent],
  template: `
    <section class="bg-navy-deepest px-4 pb-4 pt-8 sm:px-6 lg:px-8" aria-labelledby="home-leaders-title">
      <div class="mx-auto max-w-7xl">
        <div class="mb-3 flex flex-wrap items-baseline gap-x-4 gap-y-1">
          <h2 id="home-leaders-title" class="font-heading text-xl uppercase tracking-wide md:text-2xl">
            {{ (completed() ? 'public.home.leaders.championsTitle' : 'public.home.leaders.title') | transloco }}
            <span class="text-orange-brand">{{ year() }}</span>
          </h2>
          <span class="flex gap-3 text-xs text-text-muted">
            <span><i class="mr-1 inline-block h-[3px] w-2.5 rounded-sm bg-cyan-brand align-middle"></i>{{ 'public.home.leaders.men' | transloco }}</span>
            <span><i class="mr-1 inline-block h-[3px] w-2.5 rounded-sm bg-orange-brand align-middle"></i>{{ 'public.home.leaders.women' | transloco }}</span>
          </span>
          <a [routerLink]="'/ranking' | localizePath" class="ml-auto text-xs text-cyan-text hover:text-white">
            {{ 'public.home.leaders.fullRanking' | transloco }} →
          </a>
        </div>
        <app-scroll-rail [prevLabel]="'public.home.strip.prev' | transloco" [nextLabel]="'public.home.strip.next' | transloco">
          @for (card of cards(); track card.label) {
            <div data-testid="leader-card" class="card-event w-[262px] shrink-0 snap-start rounded-2xl px-2.5 pb-1.5 pt-2.5 md:w-[292px]">
              <h3 class="mx-1 mb-1 font-accent text-[13px] font-semibold uppercase tracking-[0.1em] text-[#cfe6f5]">{{ card.label }}</h3>
              @for (row of card.rows; track row.leader.categoryId) {
                <a data-testid="leader-row"
                  [routerLink]="'/ranking' | localizePath" [queryParams]="{ category: row.leader.categoryId }"
                  [attr.aria-label]="row.leader.name + ', ' + (('public.home.leaders.' + row.branch) | transloco) + ', ' + format.number(row.leader.points) + ' ' + ('public.home.leaders.points' | transloco)"
                  class="flex items-center gap-2.5 rounded-lg p-1.5 hover:bg-white/[0.08] focus-visible:outline focus-visible:outline-2 focus-visible:outline-cyan-text">
                  <span class="shrink-0 rounded-full" [class]="row.branch === 'men' ? 'shadow-[0_0_0_2px_#0081C6]' : 'shadow-[0_0_0_2px_#F97316]'">
                    <app-competitor-avatar [name]="row.leader.name" [photoUrl]="row.leader.photoUrl" [size]="38" />
                  </span>
                  <span class="min-w-0 flex-1">
                    <span class="block truncate font-heading text-sm leading-tight">{{ row.first }} <b class="font-semibold uppercase">{{ row.last }}</b></span>
                    <span class="mt-0.5 flex items-center gap-1.5 text-[11px] text-text-muted">
                      <app-flag [country]="row.leader.country" [size]="16" />{{ row.leader.country }}
                    </span>
                  </span>
                  <span class="text-right font-heading text-[15px] font-semibold leading-none">
                    {{ format.number(row.leader.points) }}
                    <small class="mt-0.5 block font-sans text-[10px] font-medium text-text-muted">{{ 'public.home.leaders.points' | transloco }}</small>
                  </span>
                </a>
              }
            </div>
          }
        </app-scroll-rail>
        <app-surfscores-credit />
      </div>
    </section>
  `,
})
export class HomeLeadersComponent {
  leaders = input<RankingLeader[]>([]);
  year = input<number>(new Date().getFullYear());
  completed = input(false);

  protected format = inject(LocaleFormatService);

  cards = computed<LeaderCard[]>(() => {
    const byId = new Map(this.leaders().map(l => [l.categoryId, l]));
    const categories: RankingCategory[] = this.leaders().map(l => ({ id: l.categoryId, nombre: l.categoryName, availableYears: [] }));
    return pairCategories(categories).map(pair => ({
      label: pair.label,
      rows: ([['men', pair.men], ['women', pair.women]] as const)
        .filter(([, cat]) => !!cat)
        .map(([branch, cat]) => {
          const leader = byId.get(cat!.id)!;
          return { leader, branch, ...splitName(leader.name) };
        }),
    }));
  });
}
