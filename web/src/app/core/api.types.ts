// טיפוסים שמשקפים את ה-DTOs של ה-API (ה-JSON חוזר ב-camelCase).
// אם משנים DTO בשרת, צריך לעדכן גם כאן.

export interface AuthResponse {
  token: string;
  businessId: string;
  fullName: string;
  email: string;
}

export interface MeResponse {
  id: string;
  fullName: string;
  email: string;
  businessId: string;
  role: string;
}

// ServiceLocationType בשרת: 1 = בסלון, 2 = בבית הלקוחה, 3 = שניהם
export type LocationType = 1 | 2 | 3;

export interface ServiceDto {
  id: string;
  name: string;
  description: string | null;
  category: string | null;
  durationMinutes: number;
  price: number;
  locationType: LocationType;
  travelBufferMinutes: number | null;
  isActive: boolean;
}