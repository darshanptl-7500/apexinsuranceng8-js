import {Inject, Component, OnInit} from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { DocumentsNgService } from '../services/documents.service';
import { UiRouterBridge } from '../../../core/services/ui-router-bridge.service';

@Component({
  selector: 'acip-document-upload',
  templateUrl: './document-upload.component.html'
})
export class DocumentUploadComponent implements OnInit {
  form: FormGroup;
  isSubmitting = false;
  error: string = null;
  constructor(
    @Inject(FormBuilder) private fb: FormBuilder,
    @Inject(DocumentsNgService) private svc: DocumentsNgService,
    @Inject(UiRouterBridge) private router: UiRouterBridge
  ) {}
  ngOnInit(): void {
    this.form = this.fb.group({
      name: ['', Validators.required],
      category: ['General'],
      notes: ['']
    });
  }
  submit(): void {
    if (this.form.invalid) { return; }
    this.isSubmitting = true;
    this.svc.uploadMeta(this.form.value).subscribe(
      () => { this.isSubmitting = false; this.router.go('app.documents.library'); },
      err => { this.error = (err && err.message) || 'Upload failed.'; this.isSubmitting = false; }
    );
  }
  cancel(): void { this.router.go('app.documents.library'); }
}
