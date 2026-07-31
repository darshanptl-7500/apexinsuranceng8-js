import {Inject, Injectable} from '@angular/core';
import { NgAuthService } from '../../../core/services/ng-auth.service';

/** Feature façade — keeps auth components thin and testable. */
@Injectable()
export class AuthFeatureService {
  constructor(
    @Inject(NgAuthService) public auth: NgAuthService
  ) {}
}
