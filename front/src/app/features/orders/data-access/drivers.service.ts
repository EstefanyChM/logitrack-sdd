import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/config/api.config';
import type { Driver } from '../models/driver.model';

@Injectable({ providedIn: 'root' })
export class DriversService {
  private readonly http = inject(HttpClient);
  private readonly driversUrl = `${inject(API_BASE_URL)}/drivers`;

  getAll(active?: boolean): Observable<Driver[]> {
    let params = new HttpParams();

    if (active !== undefined) {
      params = params.set('active', String(active));
    }

    return this.http.get<Driver[]>(this.driversUrl, { params });
  }
}
