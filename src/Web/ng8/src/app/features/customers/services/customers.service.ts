import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';
import { PagedResult } from '../../../core/models/session-user.model';

@Injectable()
export class CustomersService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}

  list(params: { page?: number; pageSize?: number; q?: string; status?: string }): Observable<PagedResult<any>> {
    return this.api.get<PagedResult<any>>('/customerViews', params);
  }

  create(payload: any): Observable<any> {
    return this.api.post('/customers', payload);
  }

  get(id: string): Observable<any> {
    return this.api.get('/customers/' + id);
  }
}
