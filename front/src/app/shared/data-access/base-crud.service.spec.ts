import { HttpParams, provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { BaseCrudService } from './base-crud.service';

interface Item {
  id: string;
  name: string;
}

interface CreateItem {
  name: string;
}

interface UpdateItem {
  name: string;
}

class TestCrudService extends BaseCrudService<Item, CreateItem, UpdateItem> {
  constructor() {
    super('/api/v1/items/');
  }
}

const firstItem: Item = { id: 'item-1', name: 'First' };

describe('BaseCrudService', () => {
  afterEach(() => {
    try {
      TestBed.inject(HttpTestingController).verify();
    } finally {
      TestBed.resetTestingModule();
    }
  });

  it('gets all resources and passes HttpParams to the request', () => {
    configureTestBed();
    const params = new HttpParams().set('status', 'Pending').set('sort', 'createdAt');
    let response: Item[] | undefined;

    TestBed.inject(TestCrudService).getAll(params).subscribe((items) => {
      response = items;
    });

    const request = TestBed.inject(HttpTestingController).expectOne(
      (candidate) => candidate.url === '/api/v1/items',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('status')).toBe('Pending');
    expect(request.request.params.get('sort')).toBe('createdAt');
    request.flush([firstItem]);

    expect(response).toEqual([firstItem]);
  });

  it('gets a resource by an encoded identifier', () => {
    configureTestBed();
    let response: Item | undefined;

    TestBed.inject(TestCrudService).getById('item/1').subscribe((item) => {
      response = item;
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/items/item%2F1');
    expect(request.request.method).toBe('GET');
    request.flush(firstItem);

    expect(response).toEqual(firstItem);
  });

  it('posts the supplied create data and returns the typed response', () => {
    configureTestBed();
    const data: CreateItem = { name: 'Created' };
    let response: Item | undefined;

    TestBed.inject(TestCrudService).create(data).subscribe((item) => {
      response = item;
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/items');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(data);
    request.flush(firstItem);

    expect(response).toEqual(firstItem);
  });

  it('puts the supplied update data to the identified resource', () => {
    configureTestBed();
    const data: UpdateItem = { name: 'Updated' };
    let response: Item | undefined;

    TestBed.inject(TestCrudService).update('item-1', data).subscribe((item) => {
      response = item;
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/items/item-1');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(data);
    request.flush({ ...firstItem, ...data });

    expect(response).toEqual({ ...firstItem, ...data });
  });

  it('deletes the identified resource', () => {
    configureTestBed();
    let completed = false;

    TestBed.inject(TestCrudService).delete('item-1').subscribe({
      complete: () => {
        completed = true;
      },
    });

    const request = TestBed.inject(HttpTestingController).expectOne('/api/v1/items/item-1');
    expect(request.request.method).toBe('DELETE');
    request.flush(null);

    expect(completed).toBe(true);
  });

  it('does not cache responses or retain query parameters between calls', () => {
    configureTestBed();
    const service = TestBed.inject(TestCrudService);
    let firstResponse: Item[] | undefined;
    let secondResponse: Item[] | undefined;

    service.getAll(new HttpParams().set('page', '1')).subscribe((items) => {
      firstResponse = items;
    });
    service.getAll(new HttpParams().set('page', '2')).subscribe((items) => {
      secondResponse = items;
    });

    const httpTestingController = TestBed.inject(HttpTestingController);
    const firstRequest = httpTestingController.expectOne('/api/v1/items?page=1');
    const secondRequest = httpTestingController.expectOne('/api/v1/items?page=2');
    expect(firstRequest.request.method).toBe('GET');
    expect(secondRequest.request.method).toBe('GET');
    firstRequest.flush([firstItem]);
    secondRequest.flush([]);

    expect(firstResponse).toEqual([firstItem]);
    expect(secondResponse).toEqual([]);
  });
});

function configureTestBed(): void {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), TestCrudService],
  });
}
