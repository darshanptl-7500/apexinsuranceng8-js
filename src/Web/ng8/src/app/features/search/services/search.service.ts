import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';

@Injectable()
export class SearchNgService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  global(q: string): Observable<any> {
    return this.api.get('/browse/search', { q, page: 1, pageSize: 50 });
  }
  saved(): Observable<any> {
    return this.api.get('/browse/search/saved');
  }
}
