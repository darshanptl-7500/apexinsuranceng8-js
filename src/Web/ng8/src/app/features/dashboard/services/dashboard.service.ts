import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';

export interface DashboardPayload {
  stats?: { [key: string]: any };
  queue?: any[];
  recentActivity?: any[];
  charts?: { [key: string]: any };
}

@Injectable()
export class DashboardService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}

  load(dashboardType: string): Observable<DashboardPayload> {
    return this.api.get<DashboardPayload>('/dashboard/' + dashboardType);
  }
}
