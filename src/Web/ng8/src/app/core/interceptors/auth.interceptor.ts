import { Injectable, Inject } from '@angular/core';
import {
  HttpEvent,
  HttpHandler,
  HttpInterceptor,
  HttpRequest
} from '@angular/common/http';
import { Observable } from 'rxjs';
import { NgSessionService } from '../services/ng-session.service';
import { ACIP_API } from '../constants';

/**
 * Angular HttpClient interceptor — mirrors AngularJS httpInterceptor Bearer injection.
 */
@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(@Inject(NgSessionService) private session: NgSessionService) {}

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    let url = req.url;
    if (url.indexOf('/api') === 0) {
      url = ACIP_API.BASE_URL.replace(/\/api$/, '') + url;
    }

    const token = this.session.getToken();
    let headers = req.headers;
    if (token && !headers.has('Authorization')) {
      headers = headers.set('Authorization', 'Bearer ' + token);
    }

    return next.handle(req.clone({ url, headers }));
  }
}
