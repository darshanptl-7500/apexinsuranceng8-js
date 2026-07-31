import {Inject, Component, OnInit} from '@angular/core';
import { DocumentsNgService } from '../services/documents.service';

@Component({
  selector: 'acip-ocr-queue',
  template: `
    <div>
      <div class="page-header"><h1>OCR Queue <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <table class="table table-striped" *ngIf="!isLoading && items.length">
        <thead><tr><th>Document</th><th>Status</th><th>Queued</th></tr></thead>
        <tbody>
          <tr *ngFor="let r of items">
            <td>{{ r.name || r.fileName }}</td>
            <td>{{ r.status }}</td>
            <td>{{ r.queuedAt || r.createdAt }}</td>
          </tr>
        </tbody>
      </table>
      <p class="text-muted" *ngIf="!isLoading && !items.length">OCR queue empty.</p>
    </div>`
})
export class OcrQueueComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(DocumentsNgService) private svc: DocumentsNgService
  ) {}
  ngOnInit(): void {
    this.svc.ocrQueue().subscribe(
      data => { this.items = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load OCR queue.'; this.isLoading = false; }
    );
  }
}
