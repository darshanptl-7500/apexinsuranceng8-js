import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';
import { PagedResult } from '../../../core/models/session-user.model';

@Injectable()
export class BillingService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  invoices(params: any): Observable<PagedResult<any>> {
    return this.api.get<PagedResult<any>>('/browse/invoices', params);
  }
  invoice(id: string): Observable<any> {
    return this.api.get('/invoices/' + id);
  }
  payments(params: any): Observable<PagedResult<any>> {
    return this.api.get<PagedResult<any>>('/browse/payments', params);
  }
  aging(): Observable<any> {
    return this.api.get('/billing/aging');
  }
}
