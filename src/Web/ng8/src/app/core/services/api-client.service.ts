import {Inject, Injectable} from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ACIP_API } from '../constants';

export interface ApiError {
  status: number;
  message: string;
  code: string;
}

/**
 * Angular 8 HttpClient wrapper used by migrated feature modules.
 * Preserves the same error shape as AngularJS ApiService.normalizeError.
 */
@Injectable({ providedIn: 'root' })
export class ApiClientService {
  constructor(
    @Inject(HttpClient) private http: HttpClient
  ) {}

  get<T>(path: string, params?: { [key: string]: any }): Observable<T> {
    return this.http.get<T>(this.url(path), { params: this.toParams(params) }).pipe(
      catchError(err => throwError(this.normalize(err)))
    );
  }

  post<T>(path: string, body?: any): Observable<T> {
    return this.http.post<T>(this.url(path), body).pipe(
      catchError(err => throwError(this.normalize(err)))
    );
  }

  put<T>(path: string, body?: any): Observable<T> {
    return this.http.put<T>(this.url(path), body).pipe(
      catchError(err => throwError(this.normalize(err)))
    );
  }

  patch<T>(path: string, body?: any): Observable<T> {
    return this.http.patch<T>(this.url(path), body).pipe(
      catchError(err => throwError(this.normalize(err)))
    );
  }

  delete<T>(path: string): Observable<T> {
    return this.http.delete<T>(this.url(path)).pipe(
      catchError(err => throwError(this.normalize(err)))
    );
  }

  private url(path: string): string {
    if (!path) { return ACIP_API.BASE_URL; }
    if (path.indexOf('http') === 0) { return path; }
    if (path.indexOf('/api') === 0) { return path; }
    return ACIP_API.BASE_URL + (path.charAt(0) === '/' ? path : '/' + path);
  }

  private toParams(params?: { [key: string]: any }): HttpParams | undefined {
    if (!params) { return undefined; }
    let hp = new HttpParams();
    Object.keys(params).forEach(key => {
      const val = params[key];
      if (val !== null && val !== undefined && val !== '') {
        hp = hp.set(key, String(val));
      }
    });
    return hp;
  }

  private normalize(error: any): ApiError {
    if (error && error.error && error.error.message) {
      return {
        status: error.status || 0,
        message: error.error.message,
        code: error.error.code || 'UNKNOWN'
      };
    }
    if (error && error.message && error.status !== undefined) {
      return error as ApiError;
    }
    return {
      status: (error && error.status) || 0,
      message: 'An unexpected error occurred.',
      code: 'UNKNOWN'
    };
  }
}
