import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTableModule } from '@angular/material/table';
import { ServiceDto } from '../core/api.types';

@Component({
  selector: 'app-services-page',
  imports: [MatTableModule, MatProgressSpinnerModule],
  template: `
    <h2>שירותים</h2>

    <!-- מצבי Loading / Error / Empty לכל מסך, כמו שהמפרט דורש (סעיף 22) -->
    @if (services.isLoading()) {
      <mat-spinner diameter="40" />
    } @else if (services.error()) {
      <div class="msg error">לא הצלחנו לטעון את השירותים. נסי לרענן.</div>
    } @else if (!services.value()?.length) {
      <div class="msg">עוד אין שירותים. הוספת שירות ראשון תהיה זמינה בקרוב.</div>
    } @else {
      <table mat-table [dataSource]="services.value() ?? []" class="mat-elevation-z2">
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef>שם</th>
          <td mat-cell *matCellDef="let s">{{ s.name }}</td>
        </ng-container>

        <ng-container matColumnDef="duration">
          <th mat-header-cell *matHeaderCellDef>משך</th>
          <td mat-cell *matCellDef="let s">{{ formatDuration(s.durationMinutes) }}</td>
        </ng-container>

        <ng-container matColumnDef="price">
          <th mat-header-cell *matHeaderCellDef>מחיר</th>
          <td mat-cell *matCellDef="let s">{{ formatPrice(s.price) }}</td>
        </ng-container>

        <ng-container matColumnDef="location">
          <th mat-header-cell *matHeaderCellDef>מיקום</th>
          <td mat-cell *matCellDef="let s">{{ locationLabels[s.locationType] }}</td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    }
  `,
  styles: `
    table { width: 100%; }
    .msg { background: #eef2f7; padding: 16px; border-radius: 8px; }
    .msg.error { background: #fdecea; color: #b3261e; }
  `,
})
export class ServicesPage {
  // httpResource: קורא ל-API ומחזיר Signals של מצב הטעינה, השגיאה והנתונים.
  // הקריאה עוברת דרך ה-interceptor, ולכן ה-Token נוסף אוטומטית
  protected readonly services = httpResource<ServiceDto[]>(() => '/api/services');

  protected readonly columns = ['name', 'duration', 'price', 'location'];
  protected readonly locationLabels: Record<number, string> = {
    1: 'בסלון',
    2: 'בבית הלקוחה',
    3: 'שניהם',
  };

  private readonly priceFormat = new Intl.NumberFormat('he-IL', {
    style: 'currency',
    currency: 'ILS',
    maximumFractionDigits: 0,
  });

  protected formatPrice(price: number): string {
    return this.priceFormat.format(price);
  }

  protected formatDuration(minutes: number): string {
    const hours = minutes / 60;
    return Number.isInteger(hours) ? `${hours} שעות` : `${minutes} דק׳`;
  }
}