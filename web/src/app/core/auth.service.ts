import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthResponse, MeResponse } from './api.types';
import { tokenStore } from './token-store';

/**
 * מי המשתמשת המחוברת. ה-user הוא Signal: כל מקום בתבנית שקורא אותו
 * (למשל auth.user()) מתעדכן אוטומטית כשהוא משתנה.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  readonly user = signal<MeResponse | null>(null);
  readonly isLoggedIn = computed(() => this.user() !== null);

  /** נקרא פעם אחת בעליית האפליקציה: אם יש Token שמור, מוודא מול השרת שהוא עדיין תקף. */
  async restoreSession(): Promise<void> {
    if (!tokenStore.get()) return;
    try {
      this.user.set(await firstValueFrom(this.http.get<MeResponse>('/api/auth/me')));
    } catch {
      tokenStore.clear();
    }
  }

  async login(email: string, password: string): Promise<void> {
    const res = await firstValueFrom(
      this.http.post<AuthResponse>('/api/auth/login', { email, password }),
    );
    tokenStore.set(res.token);
    this.user.set(await firstValueFrom(this.http.get<MeResponse>('/api/auth/me')));
  }

  logout(): void {
    tokenStore.clear();
    this.user.set(null);
    void this.router.navigateByUrl('/login');
  }
}