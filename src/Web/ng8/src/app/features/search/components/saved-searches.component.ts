import {Inject, Component, OnInit} from '@angular/core';
import { SearchNgService } from '../services/search.service';

@Component({
  selector: 'acip-saved-searches',
  template: `
    <div>
      <div class="page-header"><h1>Saved Searches <span class="label label-info">Angular 8</span></h1></div>
      <div class="alert alert-danger" *ngIf="error">{{ error }}</div>
      <div *ngIf="isLoading" class="text-center" style="padding:40px;"><i class="glyphicon glyphicon-refresh acip-spin"></i></div>
      <ul class="list-group" *ngIf="!isLoading">
        <li class="list-group-item" *ngFor="let s of items">
          <strong>{{ s.name }}</strong>
          <span class="text-muted"> — {{ s.query || s.q }}</span>
        </li>
      </ul>
      <p class="text-muted" *ngIf="!isLoading && !items.length">No saved searches.</p>
    </div>`
})
export class SavedSearchesComponent implements OnInit {
  items: any[] = [];
  isLoading = true;
  error: string = null;
  constructor(
    @Inject(SearchNgService) private search: SearchNgService
  ) {}
  ngOnInit(): void {
    this.search.saved().subscribe(
      data => { this.items = (data && data.items) || data || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Unable to load saved searches.'; this.isLoading = false; }
    );
  }
}
