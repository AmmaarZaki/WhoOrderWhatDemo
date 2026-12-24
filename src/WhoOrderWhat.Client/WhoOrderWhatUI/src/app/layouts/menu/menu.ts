import {Component, computed, inject, signal} from '@angular/core';
import {DOCUMENT} from '@angular/common';
import {MatButtonModule} from '@angular/material/button';
import {MatIconModule} from '@angular/material/icon';
import {MatToolbarModule} from '@angular/material/toolbar';
import {MatSnackBar} from '@angular/material/snack-bar';
import {NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet} from '@angular/router';
import {toSignal} from '@angular/core/rxjs-interop';
import {filter, map} from 'rxjs/operators';
import {environment} from '../../../environments/environment';
import {errorDetail} from '../../shared/http/error-detail';
import {WorkspaceService} from '../../workspace/services/workspace-service';
import {Nav} from '../models/nav.model';

@Component({
  selector: 'app-menu',
  imports: [MatButtonModule, MatIconModule, MatToolbarModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './menu.html',
  styleUrl: './menu.scss',
})
export class Menu {
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  private readonly snackBar = inject(MatSnackBar);
  private readonly workspaceService = inject(WorkspaceService);

  protected readonly gitHubUrl = environment.gitHubUrl;
  protected readonly workspace = this.workspaceService.workspace;

  /** Reset asks once more in place, because it throws the visitor's changes away. */
  protected readonly confirmingReset = signal(false);
  protected readonly isResetting = signal(false);

  protected readonly navigate = signal<Nav[]>([
    {name: 'Inbox', path: '/inbox', icon: 'inbox', description: 'Extract orders'},
    {name: 'Orders', path: '/orders', icon: 'receipt_long', description: 'Your created orders'},
    {name: 'Customers', path: '/customers', icon: 'people', description: 'Your customers'},
    {name: 'Products', path: '/products', icon: 'inventory', description: 'Products that you sell'},
    {name: 'Services', path: '/services', icon: 'home_repair_service', description: 'Services that you offer'},
  ]);

  /** Current route, tracked so the topbar can show the active page name. */
  private readonly activeUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    {initialValue: this.router.url},
  );

  /** Title shown in the topbar, matched from the active route. */
  protected readonly currentTitle = computed(() => {
    const url = this.activeUrl();
    return this.navigate().find((nav) => url.startsWith(nav.path))?.description ?? 'WhoOrderWhat';
  });

  protected resetData(): void {
    this.isResetting.set(true);
    this.workspaceService.reset().subscribe({
      // A reload is the simplest way to drop every cached list and half-filled form at once.
      next: () => this.document.location.reload(),
      error: (error: unknown) => {
        this.isResetting.set(false);
        this.confirmingReset.set(false);
        this.snackBar.open(errorDetail(error, 'Could not reset the data.'), 'Dismiss', {verticalPosition: 'top', duration: 5000});
      },
    });
  }

  protected retry(): void {
    this.document.location.reload();
  }
}
