import { computeCrop } from './photo-cropper.component';

describe('computeCrop', () => {
  it('takes the centered square of the short side at zoom 1', () => {
    expect(computeCrop(4000, 3000, 280, 1, 0, 0)).toEqual({ sx: 500, sy: 0, sSize: 3000 });
  });

  it('halves the source square at zoom 2 and keeps it centered', () => {
    expect(computeCrop(4000, 3000, 280, 2, 0, 0)).toEqual({ sx: 1250, sy: 750, sSize: 1500 });
  });

  it('moves the window opposite to the drag, in source pixels', () => {
    // 140 px de arrastre a la derecha en una vista de 280 px = media ventana (750 px de origen).
    expect(computeCrop(4000, 3000, 280, 2, 140, 0)).toEqual({ sx: 500, sy: 750, sSize: 1500 });
  });

  it('clamps extreme offsets to the image edges', () => {
    const left = computeCrop(4000, 3000, 280, 2, 100000, 100000);
    expect(left).toEqual({ sx: 0, sy: 0, sSize: 1500 });
    const right = computeCrop(4000, 3000, 280, 2, -100000, -100000);
    expect(right.sx + right.sSize).toBe(4000);
    expect(right.sy + right.sSize).toBe(3000);
  });

  it('works for portrait images', () => {
    expect(computeCrop(1000, 2000, 280, 1, 0, 0)).toEqual({ sx: 0, sy: 500, sSize: 1000 });
  });
});
