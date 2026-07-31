import {Inject, Component, OnInit} from '@angular/core';
import { DocumentsNgService } from '../services/documents.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-document-detail',
  template: `
    <div>
      <div class="page-header"><h1>Document Viewer <span class="label label-info">Angular 8</span></h1>
        <button class="btn btn-default" (click)="back()">Back</button></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <div class="panel panel-default" *ngIf="doc && !isLoading">
        <div class="panel-body"><pre style="background:#f5f5f5;padding:12px;">{{ doc | json }}</pre></div>
      </div>
    </div>`
})
export class DocumentDetailComponent implements OnInit {
  doc: any = null;
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(DocumentsNgService) private svc: DocumentsNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void {
    const id = this.router.params().documentId;
    this.svc.get(id).subscribe(
      data => { this.doc = data; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load document.'; this.isLoading = false; }
    );
  }
  back(): void { this.router.go('app.documents.library'); }
}
