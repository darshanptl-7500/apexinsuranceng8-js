import {Inject, Component, OnInit} from '@angular/core';
import { IntegrationsNgService } from '../services/integrations.service';

@Component({
  selector: 'acip-integration-health',
  template: `
    <div>
      <div class="page-header clearfix">
        <h1>Integration Health <span class="label label-info">Angular 8</span></h1>
        <button class="btn btn-default pull-right" (click)="refresh()" [disabled]="isLoading">Refresh</button>
      </div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <div class="panel panel-default" *ngIf="health && !isLoading">
        <div class="panel-body"><pre style="background:#f5f5f5;padding:12px;">{{ health | json }}</pre></div>
      </div>
    </div>`
})
export class IntegrationHealthComponent implements OnInit {
  health: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(IntegrationsNgService) private svc: IntegrationsNgService
  ) {}
  ngOnInit(): void { this.refresh(); }
  refresh(): void {
    this.isLoading = true;
    this.svc.health().subscribe(
      data => { this.health = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Health check failed.'; this.isLoading = false; }
    );
  }
}
