import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../../../core/services/api-client.service';

@Injectable()
export class DocumentsNgService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService
  ) {}
  list(params: any): Observable<any> { return this.api.get('/browse/documents', params); }
  get(id: string): Observable<any> { return this.api.get('/documents/' + id); }
  ocrQueue(): Observable<any> { return this.api.get('/browse/documents/ocr-queue'); }
  uploadMeta(payload: any): Observable<any> { return this.api.post('/documents', payload); }
}
