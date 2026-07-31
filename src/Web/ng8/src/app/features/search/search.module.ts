import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { GlobalSearchComponent } from './components/global-search.component';
import { SavedSearchesComponent } from './components/saved-searches.component';
import { SearchNgService } from './services/search.service';

@NgModule({
  imports: [CommonModule, ReactiveFormsModule],
  declarations: [GlobalSearchComponent, SavedSearchesComponent],
  entryComponents: [GlobalSearchComponent, SavedSearchesComponent],
  providers: [SearchNgService],
  exports: [GlobalSearchComponent, SavedSearchesComponent]
})
export class SearchFeatureModule {}
