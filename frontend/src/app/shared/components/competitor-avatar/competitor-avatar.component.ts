import { Component, computed, effect, input, signal } from '@angular/core';

/** Foto redonda del competidor; si no hay foto o no carga, sus iniciales. */
@Component({
  selector: 'app-competitor-avatar',
  standalone: true,
  host: { class: 'inline-flex shrink-0' },
  template: `
    <span
      class="relative inline-flex items-center justify-center overflow-hidden rounded-full bg-white/10"
      [class.ring-2]="highlight()"
      [class.ring-[#FBBF24]]="highlight()"
      [style.width.px]="size()"
      [style.height.px]="size()"
    >
      @if (showPhoto()) {
        <img
          class="h-full w-full object-cover"
          [src]="photoUrl()"
          [alt]="name()"
          [attr.width]="size()"
          [attr.height]="size()"
          loading="lazy"
          decoding="async"
          (error)="failed.set(true)"
        />
      } @else {
        <span
          class="avatar-initials font-accent font-bold uppercase text-white/80"
          [style.font-size.px]="size() * 0.38"
          aria-hidden="true"
        >{{ initials() }}</span>
      }
    </span>
  `,
})
export class CompetitorAvatarComponent {
  name = input.required<string>();
  photoUrl = input<string | null | undefined>(null);
  size = input<number>(48);
  highlight = input<boolean>(false);

  protected failed = signal(false);
  protected showPhoto = computed(() => !!this.photoUrl() && !this.failed());
  protected initials = computed(() => {
    const words = this.name().trim().split(/\s+/).filter(Boolean);
    if (words.length === 0) return '';
    const first = words[0][0];
    return (words.length > 1 ? first + words[words.length - 1][0] : first).toUpperCase();
  });

  constructor() {
    // Una URL nueva merece otro intento de carga.
    effect(() => {
      this.photoUrl();
      this.failed.set(false);
    }, { allowSignalWrites: true });
  }
}
