import { Component, computed, input } from '@angular/core';
import { isoForCountry } from '../../../core/utils/country-flag.util';

/** Bandera SVG servida desde el propio sitio (flag-icons, 4:3). Sin imagen si el pais no se reconoce. */
@Component({
  selector: 'app-flag',
  standalone: true,
  template: `
    @if (iso(); as code) {
      <img
        class="inline-block rounded-[2px] align-middle"
        [src]="'/flags/4x3/' + code + '.svg'"
        [alt]="country()"
        [attr.width]="size()"
        [attr.height]="height()"
        loading="lazy"
        decoding="async"
      />
    }
  `,
})
export class FlagComponent {
  country = input<string | null | undefined>('');
  size = input<number>(20);

  protected iso = computed(() => isoForCountry(this.country()));
  protected height = computed(() => Math.round((this.size() * 3) / 4));
}
