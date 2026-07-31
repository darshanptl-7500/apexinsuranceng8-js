import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';

@Injectable()
export class IntegrationsNgService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  health(): Observable<any> { return this.api.get('/health'); }
}
