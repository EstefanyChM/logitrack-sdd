import { Injectable, signal } from '@angular/core';

export type NotificationType = 'success' | 'error' | 'info';

export interface UiNotification {
  id: number;
  type: NotificationType;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly notificationState = signal<readonly UiNotification[]>([]);
  private nextId = 0;

  readonly notifications = this.notificationState.asReadonly();

  add(type: NotificationType, message: string): number {
    const notification = { id: ++this.nextId, type, message };
    this.notificationState.update((current) => [...current, notification]);
    return notification.id;
  }

  dismiss(id: number): void {
    this.notificationState.update((current) =>
      current.filter((notification) => notification.id !== id),
    );
  }

  clear(): void {
    this.notificationState.set([]);
  }
}
