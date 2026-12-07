import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { safeReturnUrl } from './core/auth/auth.guards';

describe('App', () => {
  it('renders the router outlet', async () => {
    await TestBed.configureTestingModule({ imports: [App], providers: [provideRouter([])] }).compileComponents();
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('router-outlet')).not.toBeNull();
  });
});

describe('safeReturnUrl', () => {
  it('keeps in-app paths', () => {
    expect(safeReturnUrl('/claims/123?tab=notes')).toBe('/claims/123?tab=notes');
  });

  it.each([null, undefined, '', 'https://evil.example', '//evil.example', '/login?x=1'])('falls back to /caseload for %s', (value) => {
    expect(safeReturnUrl(value)).toBe('/caseload');
  });
});
