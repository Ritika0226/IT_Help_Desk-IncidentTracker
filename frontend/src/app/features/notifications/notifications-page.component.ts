import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { SignalRService } from '../../core/services/signalr.service';

@Component({
  selector: 'app-notifications-page',
  standalone: true,
  imports: [CommonModule, RouterLink, MatCardModule, MatButtonModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <h1>Notifications</h1>
        <button mat-stroked-button color="primary" (click)="signalR.markAllRead()">Mark All Read</button>
      </div>

      @for (n of signalR.notifications(); track n.id) {
        <mat-card class="mb-16" [class.unread-card]="!n.isRead">
          <mat-card-content class="notif-row">
            <div>
              <strong>{{ n.title }}</strong>
              <p>{{ n.message }}</p>
              <small>{{ n.createdAtUtc | date:'medium' }}</small>
            </div>
            <div class="flex-row">
              @if (n.ticketId) {
                <a mat-button color="primary" [routerLink]="['/tickets', n.ticketId]">Open Ticket</a>
              }
              @if (!n.isRead) {
                <button mat-stroked-button (click)="signalR.markRead(n.id)">Mark Read</button>
              }
            </div>
          </mat-card-content>
        </mat-card>
      } @empty {
        <mat-card><mat-card-content>No notifications available.</mat-card-content></mat-card>
      }
    </div>
  `,
  styles: [`
    .unread-card { border-left: 4px solid #2563eb; }
    .notif-row { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
  `]
})
export class NotificationsPageComponent {
  readonly signalR = inject(SignalRService);
}
