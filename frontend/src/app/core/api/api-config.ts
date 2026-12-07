import { InjectionToken } from '@angular/core';

/**
 * Base URL of the API (contract §1: /api/v1). The dev API runs on http://localhost:5080 and allows the
 * Angular dev origin through CORS. Override this provider for other environments.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => 'http://localhost:5080/api/v1',
});
