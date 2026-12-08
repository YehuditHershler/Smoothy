import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { tokenStore } from './token-store';

/**
 * רץ על כל בקשת HTTP: מוסיף את ה-Token, ואם השרת מחזיר 401
 * (Token פג תוקף או לא תקין) מנתק את המשתמשת ומחזיר למסך ההתחברות.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService); // חייב להיות כאן, בראש הפונקציה (הקשר ה-injection)

  const token = tokenStore.get();
  const authReq = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError((err: unknown) => {
      // 401 על ניסיון ההתחברות עצמו הוא "סיסמה שגויה", לא "Token פג"
      const isLoginAttempt = req.url.endsWith('/auth/login');
      if (err instanceof HttpErrorResponse && err.status === 401 && !isLoginAttempt) {
        auth.logout();
      }
      return throwError(() => err);
    }),
  );
};