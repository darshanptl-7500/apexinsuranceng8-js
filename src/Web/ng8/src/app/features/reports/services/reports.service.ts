import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';

@Injectable()
export class ReportsNgService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  catalog(): Observable<any> { return this.api.get('/browse/reports'); }
  scheduled(): Observable<any> { return this.api.get('/browse/reports/scheduled'); }
  viewer(id: string): Observable<any> { return this.api.get('/reports/' + id); }
}
