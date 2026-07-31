import {Inject, Component} from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { SearchNgService } from '../services/search.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-global-search',
  templateUrl: './global-search.component.html'
})
export class GlobalSearchComponent {
  form: FormGroup;
  results: any[] = [];
  isLoading = false;
  error: string = null;
  searched = false;

  constructor(
    @Inject(FormBuilder) fb: FormBuilder,
    @Inject(SearchNgService) private search: SearchNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {
    this.form = fb.group({ q: [''] });
  }

  submit(): void {
    const q = (this.form.value.q || '').trim();
    if (!q) { return; }
    this.isLoading = true;
    this.searched = true;
    this.search.global(q).subscribe(
      data => { this.results = (data && data.items) || []; this.isLoading = false; },
      err => { this.error = (err && err.message) || 'Search failed.'; this.isLoading = false; }
    );
  }

  open(row: any): void {
    const type = (row.entityType || row.type || 'customer').toLowerCase();
    const id = row.id || row.Id;
    if (id) {
      this.router.go('app.workbench.record', { type, id, tab: 'overview' });
    }
  }
}
