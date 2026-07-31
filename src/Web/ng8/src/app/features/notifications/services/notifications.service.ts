import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';

@Injectable()
export class NotificationsNgService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  center(): Observable<any> { return this.api.get('/browse/notifications', { page: 1, pageSize: 50 }); }
  templates(): Observable<any> { return this.api.get('/browse/notifications/templates'); }
}
