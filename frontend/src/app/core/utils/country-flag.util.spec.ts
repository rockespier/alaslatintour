import { isoForCountry } from './country-flag.util';

describe('isoForCountry', () => {
  it('resolves Spanish names with or without accents', () => {
    expect(isoForCountry('Perú')).toBe('pe');
    expect(isoForCountry('Peru')).toBe('pe');
    expect(isoForCountry('Mexico')).toBe('mx');
    expect(isoForCountry('Panama')).toBe('pa');
    expect(isoForCountry('Estados Unidos')).toBe('us');
    expect(isoForCountry('Puerto Rico')).toBe('pr');
    expect(isoForCountry('España')).toBe('es');
    expect(isoForCountry('Inglaterra')).toBe('gb-eng');
  });

  it('resolves IOC and ISO codes', () => {
    expect(isoForCountry('PER')).toBe('pe');
    expect(isoForCountry('CHI')).toBe('cl');
    expect(isoForCountry('br')).toBe('br');
  });

  it('accepts the ISO alpha-3 code CRI used in event data for Costa Rica', () => {
    expect(isoForCountry('CRI')).toBe('cr');
  });

  it('returns null for empty or unknown values', () => {
    expect(isoForCountry('')).toBeNull();
    expect(isoForCountry(null)).toBeNull();
    expect(isoForCountry('Narnia')).toBeNull();
    expect(isoForCountry('COS')).toBeNull();
  });
});
