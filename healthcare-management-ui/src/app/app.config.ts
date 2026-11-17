import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
// Registers Angular's HTTP client with dependency injection.
import { provideHttpClient } from '@angular/common/http';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
     // Preserve Angular's existing browser error handling.
    provideBrowserGlobalErrorListeners(),

    // Preserve the application's routing configuration.
    provideRouter(routes),
    // Make HttpClient available to Angular services.
    // We will use it to communicate with our ASP.NET Core API.
    provideHttpClient()
  ]
};
