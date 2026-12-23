import { AfterViewInit, Component, PLATFORM_ID, computed, inject, input, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { RouterLink } from '@angular/router';
import { TranslocoModule } from '@jsverse/transloco';
import { LocaleFormatService } from '../../../../core/i18n/locale-format.service';
import { LocalizePathPipe } from '../../../../shared/pipes/localize-path.pipe';
import { FlagComponent } from '../../../../shared/components/flag/flag.component';
import { StarRatingComponent } from '../../../../shared/components/star-rating/star-rating.component';
import { ScrollRailComponent } from '../../../../shared/components/scroll-rail/scroll-rail.component';
import { routeState } from './route.util';

export interface RouteStop {
  id: string;
  nombre: string;
  ciudad: string;
  pais: string;
  stars: number;
  fechaInicio: string;
  fechaFin: string;
}

/** "Ruta del tour {año}": línea de tiempo de las paradas del circuito actual. */
@Component({
  selector: 'app-home-route',
  standalone: true,
  imports: [RouterLink, TranslocoModule, LocalizePathPipe, FlagComponent, StarRatingComponent, ScrollRailComponent],
  template: `
    <section class="bg-navy-deepest px-4 pb-8 pt-4 sm:px-6 lg:px-8" aria-labelledby="home-route-title">
      <div class="mx-auto max-w-7xl border-t border-white/10 pt-4">
        <div class="mb-3 flex flex-wrap items-baseline gap-x-4 gap-y-1">
          <h2 id="home-route-title" class="font-heading text-xl uppercase tracking-wide md:text-2xl">
            {{ 'public.home.route.title' | transloco }} <span class="text-orange-brand">{{ year() }}</span>
          </h2>
          <a [routerLink]="'/calendario' | localizePath" class="ml-auto text-xs text-cyan-text hover:text-white">
            {{ 'public.home.route.calendar' | transloco }} →
          </a>
        </div>
        <app-scroll-rail gapClass="gap-0" [prevLabel]="'public.home.strip.prev' | transloco" [nextLabel]="'public.home.strip.next' | transloco">
          @for (stop of stops(); track stop.event.id; let last = $last) {
            <a data-testid="route-stop" [routerLink]="'/eventos' | localizePath" [fragment]="'evento-' + stop.event.id"
              [attr.aria-label]="stop.event.nombre + ', ' + format.dateRange(stop.event.fechaInicio, stop.event.fechaFin) + ', ' + stop.event.ciudad"
              class="group block w-[150px] shrink-0 snap-start pr-3 md:w-[172px]">
              <span class="block font-heading text-base font-semibold text-cyan-text">{{ format.dateRange(stop.event.fechaInicio, stop.event.fechaFin) }}</span>
              <span class="relative my-1.5 block h-[18px]">
                @if (!last) {
                  <span class="absolute left-0 -right-3 top-2 h-0.5" [class]="stop.done ? 'bg-gradient-to-r from-cyan-brand to-cyan-brand/60' : 'bg-white/20'"></span>
                }
                <span class="absolute left-0 top-0.5 h-3.5 w-3.5 rounded-full"
                  [class]="stop.highlight ? 'bg-orange-brand shadow-[0_0_0_5px_rgba(249,115,22,0.3)]'
                    : stop.done ? 'bg-cyan-brand shadow-[0_0_0_4px_rgba(0,129,198,0.25)]'
                    : 'border-2 border-white bg-navy-deepest'"></span>
              </span>
              <span class="flex items-center gap-1.5 truncate text-[13px] font-semibold group-hover:text-cyan-text">
                <app-flag [country]="stop.event.pais" [size]="16" />{{ stop.event.ciudad }}
              </span>
              <span class="mt-1 flex items-center gap-1.5 text-[11px] text-text-muted">
                <span class="origin-left scale-75"><app-star-rating [value]="stop.event.stars" /></span>
                @if (stop.tag) {
                  <span class="whitespace-nowrap font-accent text-[10px] font-semibold uppercase tracking-[0.1em] text-orange-brand">{{ ('public.home.route.' + stop.tag) | transloco }}</span>
                }
              </span>
            </a>
          }
        </app-scroll-rail>
      </div>
    </section>
  `,
})
export class HomeRouteComponent implements AfterViewInit {
  events = input<RouteStop[]>([]);
  year = input<number>(new Date().getFullYear());

  protected format = inject(LocaleFormatService);
  private platformId = inject(PLATFORM_ID);
  private rail = viewChild(ScrollRailComponent);

  private state = computed(() => routeState(this.events(), new Date()));

  stops = computed(() => {
    const { initialIndex, highlightIndex, tag } = this.state();
    return this.events().map((event, i) => {
      // Terminadas (o en curso): todo hasta la parada resaltada, salvo antes de la temporada.
      const done = tag !== 'next' && i <= highlightIndex;
      const stopTag = i === highlightIndex ? tag : i === initialIndex && tag !== 'live' ? 'next' : null;
      return { event, done, highlight: i === highlightIndex, tag: stopTag };
    });
  });

  ngAfterViewInit(): void {
    if (!isPlatformBrowser(this.platformId)) return;
    const index = this.state().initialIndex;
    if (index > 0) requestAnimationFrame(() => this.rail()?.scrollToIndex(index));
  }
}
