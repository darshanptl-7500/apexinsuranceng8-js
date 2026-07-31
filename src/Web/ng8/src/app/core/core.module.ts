import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClientModule, HTTP_INTERCEPTORS } from '@angular/common/http';
import { AuthInterceptor } from './interceptors/auth.interceptor';
import { ApiClientService } from './services/api-client.service';
import { NgAuthService } from './services/ng-auth.service';
import { NgSessionService } from './services/ng-session.service';
import { UiRouterBridge } from './services/ui-router-bridge.service';

@NgModule({
  imports: [CommonModule, HttpClientModule],
  providers: [
    ApiClientService,
    NgAuthService,
    NgSessionService,
    UiRouterBridge,
    { provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true }
  ]
})
export class CoreModule {}
