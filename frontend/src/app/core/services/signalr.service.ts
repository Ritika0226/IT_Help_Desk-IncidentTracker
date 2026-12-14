import { Injectable, inject, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { AppNotification } from '../models/models';
import { AuthService } from './auth.service';
import { NotificationApiService } from './api.services';
import { apiUrl } from '../config/api-config';

@Injectable({ providedIn: 'root' })
export class SignalRService {
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationApiService);

  private hubConnection?: signalR.HubConnection;

  readonly notifications = signal<AppNotification[]>([]);
  readonly unreadCount = signal<number>(0);
  readonly ticketChanged = signal(0);

  start(): void {
    if (!this.auth.isAuthenticated() || this.hubConnection) {
      return;
    }

    this.refreshFromApi();

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(apiUrl('/hubs/notifications'), {
        accessTokenFactory: () => this.auth.getToken() ?? ''
      })
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('ReceiveNotification', (notification: AppNotification) => {
      this.notifications.update((list) => [notification, ...list].slice(0, 50));
      this.unreadCount.update((c) => c + 1);
      this.ticketChanged.update((v) => v + 1);
    });

    this.hubConnection.start().catch(() => {
      // Connection retries automatically if transient network error occurs
    });
  }

  stop(): void {
    if (this.hubConnection) {
      this.hubConnection.stop().catch(() => {});
      this.hubConnection = undefined;
    }
    this.notifications.set([]);
    this.unreadCount.set(0);
    this.ticketChanged.set(0);
  }

  refreshFromApi(): void {
    if (!this.auth.isAuthenticated()) return;
    this.notify.list(false).subscribe({
      next: (items) => {
        this.notifications.set(items);
        this.unreadCount.set(items.filter((i) => !i.isRead).length);
      }
    });
  }

  markRead(id: number): void {
    this.notify.markAsRead(id).subscribe({
      next: () => {
        this.notifications.update((items) =>
          items.map((n) => (n.id === id ? { ...n, isRead: true } : n))
        );
        this.unreadCount.set(this.notifications().filter((n) => !n.isRead).length);
      }
    });
  }

  markAllRead(): void {
    this.notify.markAllAsRead().subscribe({
      next: () => {
        this.notifications.update((items) => items.map((n) => ({ ...n, isRead: true })));
        this.unreadCount.set(0);
      }
    });
  }
}
