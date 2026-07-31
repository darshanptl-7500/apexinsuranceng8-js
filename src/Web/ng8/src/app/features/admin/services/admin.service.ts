import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';
import { PagedResult } from '../../../core/models/session-user.model';

@Injectable()
export class AdminNgService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  users(params: any): Observable<PagedResult<any>> {
    return this.api.get<PagedResult<any>>('/browse/users', params);
  }
  user(id: string): Observable<any> {
    return this.api.get('/users/' + id);
  }
  permissions(): Observable<any> {
    return this.api.get('/admin/permissions');
  }
  systemConfig(): Observable<any> {
    return this.api.get('/admin/system');
  }
}
