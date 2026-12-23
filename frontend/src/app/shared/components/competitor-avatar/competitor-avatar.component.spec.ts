import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CompetitorAvatarComponent } from './competitor-avatar.component';

describe('CompetitorAvatarComponent', () => {
  let fixture: ComponentFixture<CompetitorAvatarComponent>;

  function render(name: string, photoUrl?: string | null): HTMLElement {
    fixture = TestBed.createComponent(CompetitorAvatarComponent);
    fixture.componentRef.setInput('name', name);
    if (photoUrl !== undefined) fixture.componentRef.setInput('photoUrl', photoUrl);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows initials when there is no photo', () => {
    const el = render('Alex Suárez', null);
    expect(el.querySelector('img')).toBeNull();
    expect(el.querySelector('.avatar-initials')?.textContent?.trim()).toBe('AS');
  });

  it('shows the photo when there is a url', () => {
    const img = render('Alex Suárez', 'https://cdn.test/a.webp').querySelector('img')!;
    expect(img.getAttribute('src')).toBe('https://cdn.test/a.webp');
    expect(img.getAttribute('alt')).toBe('Alex Suárez');
  });

  it('falls back to initials when the photo fails to load', () => {
    const el = render('Alex Suárez', 'https://cdn.test/broken.webp');
    el.querySelector('img')!.dispatchEvent(new Event('error'));
    fixture.detectChanges();
    expect(el.querySelector('img')).toBeNull();
    expect(el.querySelector('.avatar-initials')?.textContent?.trim()).toBe('AS');
  });

  it('uses the first letters of the first and last word', () => {
    expect(render('maria de la cruz').querySelector('.avatar-initials')?.textContent?.trim()).toBe('MC');
    expect(render('Kai').querySelector('.avatar-initials')?.textContent?.trim()).toBe('K');
  });
});
