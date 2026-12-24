import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';

import { routes } from './app.routes';
import { workspaceInterceptor } from './workspace/interceptors/workspace-interceptor';
import { WorkspaceService } from './workspace/services/workspace-service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withFetch(), withInterceptors([workspaceInterceptor])),
    // Every page needs the visitor's workspace, so open it once before any of them load data.
    provideAppInitializer(() => inject(WorkspaceService).open()),
  ],
};
