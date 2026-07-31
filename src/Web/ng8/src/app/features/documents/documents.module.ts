import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { DocumentsListComponent } from './components/documents-list.component';
import { DocumentUploadComponent } from './components/document-upload.component';
import { DocumentDetailComponent } from './components/document-detail.component';
import { OcrQueueComponent } from './components/ocr-queue.component';
import { DocumentsNgService } from './services/documents.service';

@NgModule({
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  declarations: [DocumentsListComponent, DocumentUploadComponent, DocumentDetailComponent, OcrQueueComponent],
  entryComponents: [DocumentsListComponent, DocumentUploadComponent, DocumentDetailComponent, OcrQueueComponent],
  providers: [DocumentsNgService],
  exports: [DocumentsListComponent, DocumentUploadComponent, DocumentDetailComponent, OcrQueueComponent]
})
export class DocumentsFeatureModule {}
