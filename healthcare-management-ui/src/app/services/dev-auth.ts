import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

/**
 * Describes the JSON returned by our
 * ASP.NET Core development token endpoint.
 */
export interface DevTokenResponse {
  access_token: string;
}

/**
 * Development-only authentication service.
 *
 * Retrieves a synthetic JWT from the ASP.NET Core
 * /dev/token endpoint for integration testing.
 *
 * IMPORTANT:
 * This is not a production authentication service.
 */
@Injectable({
  providedIn: 'root',
})
export class DevAuth {

  // Angular supplies HttpClient through dependency injection.
  private readonly http = inject(HttpClient);

  /**
   * Request a development JWT.
   *
   * Angular requests:
   * GET /api/dev/token
   *
   * The development proxy forwards to:
   * GET http://localhost:5021/dev/token
   *
   * The returned Observable emits an object
   * containing the access_token property.
   */
  getDevelopmentToken(): Observable<DevTokenResponse> {

    return this.http.get<DevTokenResponse>(
      '/api/dev/token'
    );
  }
}
