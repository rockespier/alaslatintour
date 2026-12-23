import { pairCategories } from './category-pairs.util';

const cat = (id: string, nombre: string) => ({ id, nombre, availableYears: [2026] });

describe('pairCategories', () => {
  it('pairs men and women by name, puts Shortboard Open first and keeps input order', () => {
    const pairs = pairCategories([
      cat('lm', 'Longboard Hombres'),
      cat('bw', 'BodyBoard Mujeres'),
      cat('sm', 'Shortboard Open Hombres'),
      cat('lw', 'Longboard  Mujeres '),
      cat('sw', 'shortboard open mujeres'),
    ]);

    expect(pairs.map(p => p.key)).toEqual(['shortboard open', 'longboard', 'bodyboard']);
    expect(pairs[0].label).toBe('Shortboard Open');
    expect(pairs[0].men?.id).toBe('sm');
    expect(pairs[0].women?.id).toBe('sw');
    expect(pairs[1].men?.id).toBe('lm');
    expect(pairs[1].women?.id).toBe('lw');
  });

  it('leaves a category without its pair alone', () => {
    const [pair] = pairCategories([cat('bw', 'BodyBoard Mujeres')]);
    expect(pair.label).toBe('BodyBoard');
    expect(pair.men).toBeUndefined();
    expect(pair.women?.id).toBe('bw');
  });

  it('keeps categories without a gender word as their own pair (men slot)', () => {
    const [pair] = pairCategories([cat('x', 'SUP Surf')]);
    expect(pair.label).toBe('SUP Surf');
    expect(pair.men?.id).toBe('x');
  });
});
