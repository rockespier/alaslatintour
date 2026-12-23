import { Component, computed, inject, input } from '@angular/core';
import { TranslocoModule } from '@jsverse/transloco';
import { LocaleFormatService } from '../../../core/i18n/locale-format.service';
import { RankingEvent, RankingRow } from '../../../core/services/ranking.service';
import { CompetitorAvatarComponent } from '../../../shared/components/competitor-avatar/competitor-avatar.component';
import { FlagComponent } from '../../../shared/components/flag/flag.component';

interface EventColumn extends RankingEvent {
  city: string;
  country: string;
}

/** "Ana María de la Cruz" → nombre "Ana María", apellido "de la Cruz" (mismo criterio que el mockup D). */
export function splitName(name: string): { first: string; last: string } {
  const words = name.trim().split(/\s+/).filter(Boolean);
  if (words.length <= 1) return { first: '', last: words[0] ?? '' };
  if (words.length === 2) return { first: words[0], last: words[1] };
  return { first: words.slice(0, -2).join(' '), last: words.slice(-2).join(' ') };
}

/** Tabla del ranking: puesto, movimiento y surfista fijos al desplazar; una columna por fecha. */
@Component({
  selector: 'app-ranking-table',
  standalone: true,
  imports: [TranslocoModule, CompetitorAvatarComponent, FlagComponent],
  styles: `
    :host { display: block; }
    .sticky-1 { position: sticky; left: 0; z-index: 2; width: 52px; min-width: 52px; }
    .sticky-2 { position: sticky; left: 52px; z-index: 2; width: 44px; min-width: 44px; }
    .sticky-3 { position: sticky; left: 96px; z-index: 2; box-shadow: 6px 0 10px -6px rgba(0, 0, 0, 0.6); }
    th.sticky-1, th.sticky-2, th.sticky-3 { z-index: 3; }
    td { background: var(--color-navy-dark); }
    tr:hover td { background: #003f80; }
    td.total { background: #00336b; }
    tr:hover td.total { background: #004080; }
    .is-leader .pos, .is-leader .last-name { color: #f5c542; }
    .dropped { color: #5d7a96; text-decoration-color: rgba(239, 68, 68, 0.75); }
    @media (max-width: 700px) {
      .sticky-1 { width: 40px; min-width: 40px; padding-left: 4px; padding-right: 4px; }
      .sticky-2 { left: 40px; width: 36px; min-width: 36px; padding-left: 2px; padding-right: 2px; }
      .sticky-3 { left: 76px; }
    }
  `,
  template: `
    <div class="overflow-x-auto">
      <table class="w-full min-w-[900px] md:min-w-[1080px] border-separate border-spacing-0 text-[13px] md:text-sm">
        <thead class="font-accent uppercase tracking-[0.1em] text-[11px] text-[#9fb7cc]">
          <tr>
            <th scope="col" class="sticky-1 bg-[#002a63] px-2 py-2.5 text-center border-b border-navy-mid">{{ 'public.home.ranking.pos' | transloco }}</th>
            <th scope="col" class="sticky-2 bg-[#002a63] px-2 py-2.5 text-center border-b border-navy-mid">
              <span [attr.aria-label]="'public.ranking.changeLabel' | transloco">±</span>
            </th>
            <th scope="col" class="sticky-3 bg-[#002a63] px-2 py-2.5 text-left border-b border-navy-mid">{{ 'public.home.ranking.surfer' | transloco }}</th>
            @for (event of columns(); track event.id) {
              <th scope="col" class="bg-[#002a63] px-2 py-2.5 text-center border-b border-navy-mid whitespace-nowrap">
                <span class="flex flex-col items-center gap-1 leading-tight" [title]="event.name + ' · ' + event.location">
                  <app-flag [country]="event.country" [size]="16" />
                  <span>{{ event.city }}</span>
                </span>
              </th>
            }
            <th scope="col" class="bg-[#002a63] px-2 py-2.5 text-center border-b border-navy-mid">{{ 'public.home.ranking.points' | transloco }}</th>
          </tr>
        </thead>
        <tbody>
          @for (row of rows(); track row.position + row.name) {
            <tr [class.is-leader]="row.position === 1">
              <td class="pos sticky-1 px-2 py-2.5 text-center font-heading text-lg md:text-[22px] font-bold border-b border-navy-mid/55">{{ row.position }}</td>
              <td class="change sticky-2 px-2 py-2.5 text-center text-xs font-semibold border-b border-navy-mid/55">
                @if (row.change > 0) {
                  <span class="text-[#22c55e]" [attr.aria-label]="'public.ranking.up' | transloco: { n: row.change }">▲{{ row.change }}</span>
                } @else if (row.change < 0) {
                  <span class="text-[#ef4444]" [attr.aria-label]="'public.ranking.down' | transloco: { n: -row.change }">▼{{ -row.change }}</span>
                } @else {
                  <span class="text-[#6f8aa3]" [attr.aria-label]="'public.ranking.noChange' | transloco">–</span>
                }
              </td>
              <td class="sticky-3 px-2 py-2.5 text-left min-w-[190px] md:min-w-[250px] border-b border-navy-mid/55">
                <div class="flex items-center gap-2 md:gap-3">
                  <app-competitor-avatar [name]="row.name" [photoUrl]="row.photoUrl" [size]="avatarSize" [highlight]="row.position === 1" />
                  <div>
                    <p class="font-heading uppercase leading-tight tracking-[0.02em] text-sm md:text-base">
                      @if (split(row.name).first; as first) {
                        <span class="first-name block font-body normal-case tracking-normal text-xs font-medium text-[#cbd5e1]">{{ first }}</span>
                      }
                      <span class="last-name">{{ split(row.name).last }}</span>
                    </p>
                    <p class="mt-0.5 flex items-center gap-1.5 text-xs text-text-muted">
                      <app-flag [country]="row.country" [size]="16" />
                      {{ row.country }}
                    </p>
                  </div>
                </div>
              </td>
              @for (score of row.scores; track $index) {
                @if (score.played) {
                  <td class="score px-2 py-2.5 text-center tabular-nums min-w-[64px] border-b border-navy-mid/55"
                      [class.text-[#dbe7f2]]="score.counts"
                      [class.line-through]="!score.counts"
                      [class.opacity-60]="!score.counts"
                      [class.dropped]="!score.counts"
                      [attr.title]="score.counts ? null : ('public.ranking.legendDropped' | transloco)">
                    {{ format.number(score.points) }}
                  </td>
                } @else {
                  <td class="score px-2 py-2.5 text-center text-[#41607f] min-w-[64px] border-b border-navy-mid/55">–</td>
                }
              }
              <td class="total px-2 py-2.5 text-center font-heading text-lg font-bold tabular-nums w-[90px] border-b border-navy-mid/55">
                {{ format.number(row.points) }}
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class RankingTableComponent {
  readonly format = inject(LocaleFormatService);

  events = input.required<RankingEvent[]>();
  rows = input.required<RankingRow[]>();

  protected readonly avatarSize = 48;
  protected readonly split = splitName;

  protected columns = computed<EventColumn[]>(() =>
    this.events().map(event => {
      const [city, ...rest] = event.location.split(',').map(part => part.trim());
      return { ...event, city: city || event.name, country: rest.at(-1) ?? '' };
    }),
  );
}
