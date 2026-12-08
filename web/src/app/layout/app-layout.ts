import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { AuthService } from '../core/auth.service';

/** מסגרת משותפת לכל המסכים אחרי התחברות: סרגל עליון + אזור תוכן. */
@Component({
  selector: 'app-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatToolbarModule, MatButtonModule],
  template: `
    <mat-toolbar>
      <span class="brand">Smoothy</span>
      <a mat-button routerLink="/services" routerLinkActive="active">שירותים</a>
      <span class="spacer"></span>
      <span class="user">{{ auth.user()?.fullName }}</span>
      <button mat-button type="button" (click)="auth.logout()">התנתקות</button>
    </mat-toolbar>

    <main class="content">
      <router-outlet />
    </main>
  `,
  styles: `
    .brand { font-weight: 700; font-size: 20px; margin-inline-end: 24px; }
    .spacer { flex: 1; }
    .user { margin-inline: 16px; font-size: 14px; }
    .active { font-weight: 700; }
    .content { max-width: 1100px; margin: 0 auto; padding: 32px 16px; }
  `,
})
export class AppLayout {
  protected readonly auth = inject(AuthService);
}