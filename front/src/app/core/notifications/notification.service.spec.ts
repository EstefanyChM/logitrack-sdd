import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { NotificationService } from './notification.service';

describe('NotificationService', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('adds notifications of all supported types to the read-only state', () => {
    const service = TestBed.inject(NotificationService);

    service.add('success', 'Saved');
    service.add('error', 'Failed');
    service.add('info', 'Working');

    expect(service.notifications()).toMatchObject([
      { type: 'success', message: 'Saved' },
      { type: 'error', message: 'Failed' },
      { type: 'info', message: 'Working' },
    ]);
  });

  it('dismisses a notification by its identifier', () => {
    const service = TestBed.inject(NotificationService);
    const retainedId = service.add('success', 'Saved');
    const dismissedId = service.add('info', 'Working');

    service.dismiss(dismissedId);

    expect(service.notifications().map((notification) => notification.id)).toEqual([retainedId]);
  });

  it('clears all notifications', () => {
    const service = TestBed.inject(NotificationService);
    service.add('success', 'Saved');
    service.add('error', 'Failed');

    service.clear();

    expect(service.notifications()).toEqual([]);
  });
});
