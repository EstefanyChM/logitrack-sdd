import { HttpClient, HttpParams } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable } from 'rxjs';

export abstract class BaseCrudService<TResponse, TCreate, TUpdate> {
  private readonly http = inject(HttpClient);
  private readonly resourceUrl: string;

  protected constructor(resourceUrl: string) {
    this.resourceUrl = resourceUrl.replace(/\/+$/, '');
  }

  getAll(params?: HttpParams): Observable<TResponse[]> {
    return this.http.get<TResponse[]>(this.resourceUrl, { params });
  }

  getById(id: string): Observable<TResponse> {
    return this.http.get<TResponse>(this.urlForId(id));
  }

  create(data: TCreate): Observable<TResponse> {
    return this.http.post<TResponse>(this.resourceUrl, data);
  }

  update(id: string, data: TUpdate): Observable<TResponse> {
    return this.http.put<TResponse>(this.urlForId(id), data);
  }

  delete(id: string): Observable<unknown> {
    return this.http.delete<unknown>(this.urlForId(id));
  }

  private urlForId(id: string): string {
    return `${this.resourceUrl}/${encodeURIComponent(id)}`;
  }
}
