import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterOutlet } from '@angular/router';
import { BrandMark } from '../../shared/components/brand-mark/brand-mark';
import { AuthService } from '../auth/auth.service';

/** Layout for signed-in pages: black toolbar, cyan accent stripe, then the page. */
@Component({
  selector: 'pv-app-shell',
  imports: [RouterOutlet, RouterLink, MatToolbarModule, MatButtonModule, MatIconModule, BrandMark],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header>
      <mat-toolbar class="toolbar">
        <a routerLink="/caseload" class="home" aria-label="Caseload"><pv-brand-mark [inverse]="true" /></a>
        <span class="spacer"></span>
        @if (auth.user(); as user) {
          <span class="user">
            <span class="user-name">{{ user.name }}</span>
            <span class="user-role">{{ user.role }}</span>
          </span>
        }
        <button mat-button class="logout" type="button" (click)="auth.logout()">
          <mat-icon>logout</mat-icon>
          Sign out
        </button>
      </mat-toolbar>
      <div class="accent-stripe" aria-hidden="true"></div>
    </header>
    <main class="content">
      <router-outlet />
    </main>
  `,
  styles: `
    :host {
      display: block;
      min-height: 100%;
    }
    .toolbar {
      /* Material's toolbar tokens; it passes the text colour on to its buttons. */
      --mat-toolbar-container-background-color: var(--pv-color-black);
      --mat-toolbar-container-text-color: var(--pv-color-white);
      --mat-toolbar-standard-height: var(--pv-toolbar-height);
      gap: var(--pv-space-4);
    }
    .home {
      color: inherit;
      text-decoration: none;
    }
    .spacer {
      flex: 1;
    }
    .user {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
      line-height: 1.2;
    }
    .user-name {
      font-size: var(--pv-font-size-md);
      font-weight: var(--pv-font-weight-medium);
    }
    .user-role {
      font-size: var(--pv-font-size-sm);
      color: var(--pv-color-accent); /* cyan on black: high contrast */
    }
    .accent-stripe {
      height: var(--pv-accent-stripe-height);
      background: var(--pv-color-accent);
    }
    .content {
      max-width: var(--pv-content-max-width);
      margin: 0 auto;
      padding: var(--pv-space-5);
    }
  `,
})
export class AppShell {
  protected readonly auth = inject(AuthService);
}
