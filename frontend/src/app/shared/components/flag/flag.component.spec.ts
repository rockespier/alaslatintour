import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FlagComponent } from './flag.component';

describe('FlagComponent', () => {
  let fixture: ComponentFixture<FlagComponent>;

  function render(country: string, size?: number): HTMLElement {
    fixture = TestBed.createComponent(FlagComponent);
    fixture.componentRef.setInput('country', country);
    if (size) fixture.componentRef.setInput('size', size);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('renders a self-hosted svg for a known country', () => {
    const img = render('Perú', 20).querySelector('img')!;
    expect(img.getAttribute('src')).toBe('/flags/4x3/pe.svg');
    expect(img.getAttribute('alt')).toBe('Perú');
    expect(img.getAttribute('height')).toBe('15');
    expect(img.getAttribute('width')).toBe('20');
  });

  it('renders no image for an unknown country', () => {
    expect(render('COS').querySelector('img')).toBeNull();
    expect(render('').querySelector('img')).toBeNull();
  });
});
