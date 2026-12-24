import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, firstValueFrom, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { WorkspaceModel } from '../models/workspace.model';

@Injectable({
  providedIn: 'root',
})
export class WorkspaceService {
  private readonly httpClient = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/workspace`;

  private readonly current = signal<WorkspaceModel | null>(null);

  /** Null until the workspace opens, and stays null when the server cannot be reached. */
  readonly workspace = this.current.asReadonly();

  /** Continues this browser's workspace or creates one. Never rejects, so the app still starts. */
  public async open(): Promise<void> {
    try {
      this.current.set(await firstValueFrom(this.httpClient.post<WorkspaceModel>(this.baseUrl, null)));
    } catch (error) {
      console.error(error);
    }
  }

  /** Re-reads how many AI extractions are left today. */
  public refresh(): void {
    this.httpClient.get<WorkspaceModel>(this.baseUrl).subscribe({
      next: (workspace) => this.current.set(workspace),
      error: (error: unknown) => console.error(error),
    });
  }

  public reset(): Observable<void> {
    return this.httpClient.post<void>(`${this.baseUrl}/reset`, null);
  }
}
