import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { NEVER } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { Menu } from './menu';
import { WorkspaceService } from '../../workspace/services/workspace-service';
import { WorkspaceModel } from '../../workspace/models/workspace.model';

const WORKSPACE: WorkspaceModel = {
  business: { name: 'Demo Bakery', address: '', email: '', phoneNumber: '' },
  extractionsRemaining: 10,
  extractionsPerDay: 10,
  idleHours: 24,
  turnstileSiteKey: null,
};

describe('Menu', () => {
  let fixture: ComponentFixture<Menu>;
  const reset = vi.fn(() => NEVER);

  async function create(workspace: WorkspaceModel | null): Promise<void> {
    TestBed.configureTestingModule({
      imports: [Menu],
      providers: [
        provideRouter([]),
        { provide: WorkspaceService, useValue: { workspace: signal(workspace), reset } },
      ],
    });
    fixture = TestBed.createComponent(Menu);
    await fixture.whenStable();
  }

  async function click(label: string): Promise<void> {
    const buttons: HTMLButtonElement[] = [...fixture.nativeElement.querySelectorAll('.demo-link')];
    buttons.find((button) => button.textContent?.includes(label))!.click();
    await fixture.whenStable();
  }

  beforeEach(() => reset.mockClear());

  it('resets only after the visitor confirms', async () => {
    await create(WORKSPACE);

    await click('Reset data');
    expect(reset).not.toHaveBeenCalled();

    await click('Yes, reset');
    expect(reset).toHaveBeenCalledOnce();
  });

  it('offers a retry when the server could not be reached', async () => {
    await create(null);

    expect(fixture.nativeElement.textContent).toContain("can't be reached");
    expect(fixture.nativeElement.textContent).toContain('Try again');
  });
});
