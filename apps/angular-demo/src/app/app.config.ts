import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZoneChangeDetection,
} from '@angular/core';
import {
  provideHttpClient,
  withFetch,
  withInterceptors,
} from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { environment } from '../environments/environment';
import { appRoutes } from './app.routes';
import { authInterceptors, authProviders } from './auth.providers';
import { blockedUserInterceptor } from './domains/shared/data';
import {
  API_BASE_URL,
  NOTIFICATIONS_API_BASE_URL,
  STATS_API_BASE_URL,
} from './domains/shared/util';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZoneChangeDetection({ eventCoalescing: true }),
    // Route params (`:id`) and query params (`?page=`) are set as inputs of the routed component
    provideRouter(appRoutes, withComponentInputBinding()),
    provideHttpClient(
      withFetch(),
      withInterceptors([...authInterceptors, blockedUserInterceptor])
    ),
    { provide: API_BASE_URL, useValue: environment.apiUrl },
    {
      provide: NOTIFICATIONS_API_BASE_URL,
      useValue: environment.notificationsApiUrl,
    },
    { provide: STATS_API_BASE_URL, useValue: environment.statsApiUrl },
    ...authProviders,
  ],
};
