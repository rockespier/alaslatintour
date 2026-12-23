import { Component, ElementRef, OnDestroy, effect, input, output, signal, viewChild } from '@angular/core';

export interface CropRect {
  sx: number;
  sy: number;
  sSize: number;
}

const OUTPUT_SIZE = 400;
const VIEW_SIZE = 280;

/**
 * Cuadrado de origen a recortar. A zoom 1 es el lado corto completo, centrado.
 * offsetX/offsetY son el arrastre en pixeles de la vista (positivo = la imagen se movio a la derecha/abajo),
 * por eso la ventana de origen se mueve en sentido contrario. Nunca sale de la imagen.
 */
export function computeCrop(
  imgW: number,
  imgH: number,
  viewSize: number,
  zoom: number,
  offsetX: number,
  offsetY: number,
): CropRect {
  const sSize = Math.round(Math.min(imgW, imgH) / Math.max(1, zoom));
  const scale = sSize / viewSize;
  const clamp = (value: number, max: number) => Math.min(Math.max(value, 0), max);
  const sx = clamp(Math.round((imgW - sSize) / 2 - offsetX * scale), imgW - sSize);
  const sy = clamp(Math.round((imgH - sSize) / 2 - offsetY * scale), imgH - sSize);
  return { sx, sy, sSize };
}

/** Recorte cuadrado de la foto del competidor: vista circular, arrastre y zoom; entrega WebP 400×400. */
@Component({
  selector: 'app-photo-cropper',
  standalone: true,
  template: `
    <div class="flex flex-col items-center gap-3">
      <canvas
        #view
        class="cursor-grab touch-none rounded-full bg-black/40 active:cursor-grabbing"
        [width]="viewSize"
        [height]="viewSize"
        [style.width.px]="viewSize"
        [style.height.px]="viewSize"
        (pointerdown)="onPointerDown($event)"
        (pointermove)="onPointerMove($event)"
        (pointerup)="onPointerUp($event)"
        (pointercancel)="onPointerUp($event)"
      ></canvas>
      <label class="flex w-full max-w-[280px] items-center gap-3 text-xs text-text-muted">
        Zoom
        <input
          type="range"
          min="1"
          max="4"
          step="0.05"
          class="flex-1 accent-cyan-brand"
          [value]="zoom()"
          (input)="setZoom($any($event.target).valueAsNumber)"
        />
      </label>
      <button type="button"
              class="px-5 py-2 rounded-md bg-cyan-brand text-navy-deepest font-accent uppercase text-xs tracking-wider hover:bg-cyan-dark transition disabled:opacity-50" [disabled]="!ready() || busy()" (click)="emitCrop()">
        {{ busy() ? 'Guardando…' : 'Guardar foto' }}
      </button>
    </div>
  `,
})
export class PhotoCropperComponent implements OnDestroy {
  file = input.required<File>();
  busy = input<boolean>(false);
  cropped = output<Blob>();

  protected readonly viewSize = VIEW_SIZE;
  protected zoom = signal(1);
  protected ready = signal(false);

  private canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('view');
  private image: HTMLImageElement | null = null;
  private objectUrl: string | null = null;
  private offsetX = 0;
  private offsetY = 0;
  private drag: { id: number; x: number; y: number } | null = null;

  constructor() {
    effect(() => this.load(this.file()));
  }

  ngOnDestroy(): void {
    this.revoke();
  }

  protected setZoom(value: number): void {
    this.zoom.set(Number.isFinite(value) ? value : 1);
    this.draw();
  }

  protected onPointerDown(event: PointerEvent): void {
    this.drag = { id: event.pointerId, x: event.clientX, y: event.clientY };
    (event.target as HTMLElement).setPointerCapture?.(event.pointerId);
  }

  protected onPointerMove(event: PointerEvent): void {
    if (!this.drag || this.drag.id !== event.pointerId || !this.image) return;
    this.offsetX += event.clientX - this.drag.x;
    this.offsetY += event.clientY - this.drag.y;
    this.drag = { id: event.pointerId, x: event.clientX, y: event.clientY };
    this.clampOffsets();
    this.draw();
  }

  protected onPointerUp(event: PointerEvent): void {
    if (this.drag?.id === event.pointerId) this.drag = null;
  }

  protected emitCrop(): void {
    if (!this.image) return;
    const out = document.createElement('canvas');
    out.width = OUTPUT_SIZE;
    out.height = OUTPUT_SIZE;
    const ctx = out.getContext('2d');
    if (!ctx) return;
    const { sx, sy, sSize } = this.crop();
    ctx.imageSmoothingQuality = 'high';
    ctx.drawImage(this.image, sx, sy, sSize, sSize, 0, 0, OUTPUT_SIZE, OUTPUT_SIZE);
    out.toBlob((webp) => {
      if (webp) {
        this.cropped.emit(webp);
        return;
      }
      // Navegadores sin codificador WebP.
      out.toBlob((jpeg) => jpeg && this.cropped.emit(jpeg), 'image/jpeg', 0.85);
    }, 'image/webp', 0.85);
  }

  private load(file: File): void {
    this.revoke();
    this.ready.set(false);
    this.zoom.set(1);
    this.offsetX = 0;
    this.offsetY = 0;
    this.objectUrl = URL.createObjectURL(file);
    const img = new Image();
    img.onload = () => {
      this.image = img;
      this.ready.set(true);
      this.draw();
    };
    img.src = this.objectUrl;
  }

  private crop(): CropRect {
    const img = this.image!;
    return computeCrop(img.naturalWidth, img.naturalHeight, VIEW_SIZE, this.zoom(), this.offsetX, this.offsetY);
  }

  /** Evita acumular arrastre "fuera de la imagen" que despues no responde al volver. */
  private clampOffsets(): void {
    const img = this.image!;
    const { sx, sy, sSize } = this.crop();
    const scale = sSize / VIEW_SIZE;
    this.offsetX = ((img.naturalWidth - sSize) / 2 - sx) / scale;
    this.offsetY = ((img.naturalHeight - sSize) / 2 - sy) / scale;
  }

  private draw(): void {
    const ctx = this.canvas().nativeElement.getContext('2d');
    if (!ctx || !this.image) return;
    const { sx, sy, sSize } = this.crop();
    ctx.clearRect(0, 0, VIEW_SIZE, VIEW_SIZE);
    ctx.drawImage(this.image, sx, sy, sSize, sSize, 0, 0, VIEW_SIZE, VIEW_SIZE);
  }

  private revoke(): void {
    if (this.objectUrl) URL.revokeObjectURL(this.objectUrl);
    this.objectUrl = null;
    this.image = null;
  }
}
