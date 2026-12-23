import { AfterViewInit, Component, ElementRef, PLATFORM_ID, inject, input, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

/** Carril horizontal con scroll-snap y flechas ‹ › en escritorio (se ocultan en los extremos). */
@Component({
  selector: 'app-scroll-rail',
  standalone: true,
  template: `
    <div class="relative flex items-center">
      <button type="button" (click)="page(-1)" [attr.aria-label]="prevLabel()"
        class="rail-arrow absolute -left-2 z-10 hidden h-9 w-9 items-center justify-center rounded-full border border-white/20 bg-navy-darkest/90 text-lg hover:border-cyan-brand md:flex"
        [class.!hidden]="!canPrev()">‹</button>
      <div #scroller (scroll)="update()"
        class="rail-scroller flex min-w-0 flex-1 snap-x snap-mandatory overflow-x-auto scroll-smooth p-0.5 [scrollbar-width:none] motion-reduce:scroll-auto [&::-webkit-scrollbar]:hidden"
        [class]="gapClass()">
        <ng-content />
      </div>
      <button type="button" (click)="page(1)" [attr.aria-label]="nextLabel()"
        class="rail-arrow absolute -right-2 z-10 hidden h-9 w-9 items-center justify-center rounded-full border border-white/20 bg-navy-darkest/90 text-lg hover:border-cyan-brand md:flex"
        [class.!hidden]="!canNext()">›</button>
    </div>
  `,
})
export class ScrollRailComponent implements AfterViewInit {
  prevLabel = input('');
  nextLabel = input('');
  gapClass = input('gap-2.5');

  private scroller = viewChild.required<ElementRef<HTMLElement>>('scroller');
  private platformId = inject(PLATFORM_ID);
  canPrev = signal(false);
  canNext = signal(false);

  ngAfterViewInit(): void {
    if (isPlatformBrowser(this.platformId)) queueMicrotask(() => this.update());
  }

  update(): void {
    const el = this.scroller().nativeElement;
    this.canPrev.set(el.scrollLeft > 4);
    this.canNext.set(el.scrollLeft + el.clientWidth < el.scrollWidth - 4);
  }

  page(direction: 1 | -1): void {
    const el = this.scroller().nativeElement;
    el.scrollBy({ left: direction * el.clientWidth * 0.8 });
  }

  /** Lleva el elemento `index` al borde izquierdo sin animación (posición inicial). */
  scrollToIndex(index: number): void {
    const el = this.scroller().nativeElement;
    const item = el.children.item(index) as HTMLElement | null;
    if (!item) return;
    const previous = el.style.scrollBehavior;
    el.style.scrollBehavior = 'auto';
    el.scrollLeft = item.offsetLeft - el.offsetLeft;
    el.style.scrollBehavior = previous;
    this.update();
  }
}
