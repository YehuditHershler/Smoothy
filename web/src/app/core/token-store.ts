const TOKEN_KEY = 'smoothy_token';

// הערה: localStorage פשוט ומספיק ל-MVP. בפרודקשן אפשר לעבור ל-Cookie מסוג HttpOnly (בטוח יותר מ-XSS).
export const tokenStore = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (token: string) => localStorage.setItem(TOKEN_KEY, token),
  clear: () => localStorage.removeItem(TOKEN_KEY),
};