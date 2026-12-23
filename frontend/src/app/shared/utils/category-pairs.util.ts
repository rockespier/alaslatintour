import { RankingCategory } from '../../core/services/ranking.service';

export interface CategoryPair {
  /** Nombre sin "Hombres"/"Mujeres", en minúsculas y con espacios colapsados. */
  key: string;
  /** Nombre para mostrar, tal como viene en la primera categoría del par. */
  label: string;
  men?: RankingCategory;
  women?: RankingCategory;
}

const GENDER_WORD = /\b(hombres|mujeres)\b/i;
const FIRST_KEY = 'shortboard open';

function clean(value: string): string {
  return value.replace(/\s+/g, ' ').trim();
}

/**
 * Agrupa las categorías del ranking en pares Hombres/Mujeres por su nombre base.
 * "Shortboard Open" va primero; el resto conserva el orden de entrada (el orden del admin).
 * Una categoría sin palabra de género ocupa el lugar de "men" para mostrarse sola.
 */
export function pairCategories(cats: RankingCategory[]): CategoryPair[] {
  const pairs = new Map<string, CategoryPair>();
  for (const cat of cats) {
    const gender = cat.nombre.match(GENDER_WORD)?.[1]?.toLowerCase();
    const label = clean(cat.nombre.replace(GENDER_WORD, ''));
    const key = label.toLowerCase();
    const pair = pairs.get(key) ?? { key, label };
    if (gender === 'mujeres') pair.women ??= cat;
    else pair.men ??= cat;
    pairs.set(key, pair);
  }
  const list = [...pairs.values()];
  const firstIndex = list.findIndex(p => p.key === FIRST_KEY);
  if (firstIndex > 0) list.unshift(...list.splice(firstIndex, 1));
  return list;
}
