import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <div class="wrap">
      <mat-card class="card">
        <mat-card-header>
          <mat-card-title>Smoothy</mat-card-title>
          <mat-card-subtitle>התחברות לניהול העסק</mat-card-subtitle>
        </mat-card-header>

        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="submit()">
            @if (error()) {
              <div class="error">{{ error() }}</div>
            }

            <mat-form-field appearance="outline">
              <mat-label>אימייל</mat-label>
              <input matInput type="email" formControlName="email" autocomplete="email" />
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>סיסמה</mat-label>
              <input matInput type="password" formControlName="password" autocomplete="current-password" />
            </mat-form-field>

            <button mat-flat-button type="submit" [disabled]="submitting()">
              {{ submitting() ? 'מתחברת...' : 'התחברות' }}
            </button>
          </form>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: `
    .wrap { display: grid; place-items: center; min-height: 100vh; padding: 16px; }
    .card { width: 100%; max-width: 400px; padding: 16px; }
    form { display: grid; gap: 8px; margin-top: 24px; }
    .error { background: #fdecea; color: #b3261e; padding: 12px; border-radius: 8px; }
  `,
})
export class LoginPage {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected readonly error = signal<string | null>(null);
  protected readonly submitting = signal(false);

  constructor() {
    // כבר מחוברת? אין סיבה להישאר במסך ההתחברות
    if (this.auth.isLoggedIn()) void this.router.navigateByUrl('/services');
  }

  protected async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.error.set(null);
    this.submitting.set(true);
    try {
      const { email, password } = this.form.getRawValue();
      await this.auth.login(email, password);
      await this.router.navigateByUrl('/services');
    } catch (err) {
      this.error.set(
        err instanceof HttpErrorResponse && err.status === 401
          ? 'אימייל או סיסמה שגויים'
          : 'משהו השתבש, נסי שוב',
      );
    } finally {
      this.submitting.set(false);
    }
  }
}