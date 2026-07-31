import {Inject, Component, OnInit} from '@angular/core';
import { DocumentsNgService } from '../services/documents.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-documents-list',
  templateUrl: './documents-list.component.html'
})
export class DocumentsListComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  searchText = '';
  total = 0;
  constructor(
    @Inject(DocumentsNgService) private svc: DocumentsNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void { this.refresh(); }
  refresh(): void {
    this.isLoading = true;
    const params: any = { page: 1, pageSize: 50 };
    if (this.searchText) { params.q = this.searchText; }
    this.svc.list(params).subscribe(
      data => {
        this.items = (data && data.items) || [];
        this.total = (data && data.total) || this.items.length;
        this.isLoading = false;
      },
      err => { this.error = (err && err.message) || 'Unable to load documents.'; this.isLoading = false; }
    );
  }
  applyFilters(): void { this.refresh(); }
  open(row: any): void {
    const id = row && (row.id || row.Id);
    if (id) { this.router.go('app.documents.viewer', { documentId: id }); }
  }
  upload(): void { this.router.go('app.documents.upload'); }
}
