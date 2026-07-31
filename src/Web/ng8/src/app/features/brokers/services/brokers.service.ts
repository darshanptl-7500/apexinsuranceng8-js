import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';
import { PagedResult } from '../../../core/models/session-user.model';

@Injectable()
export class BrokersService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  list(params: any): Observable<PagedResult<any>> {
    return this.api.get<PagedResult<any>>('/browse/brokers', params);
  }
  get(id: string): Observable<any> {
    return this.api.get('/brokers/' + id);
  }
}
