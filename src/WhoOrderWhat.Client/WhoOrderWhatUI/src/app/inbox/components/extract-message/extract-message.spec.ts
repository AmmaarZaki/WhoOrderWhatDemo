import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { ExtractMessage } from './extract-message';
import { OrdersService } from '../../../orders/services/orders-service';
import { TurnstileService } from '../../../workspace/services/turnstile-service';
import { WorkspaceService } from '../../../workspace/services/workspace-service';

const ORDER = { customerName: null, products: [], solutions: [], note: null };

describe('ExtractMessage', () => {
  let fixture: ComponentFixture<ExtractMessage>;
  const extractOrders = vi.fn();
  const getToken = vi.fn(async () => 'token');

  async function create(extractionsRemaining: number, turnstileSiteKey: string | null): Promise<void> {
    TestBed.configureTestingModule({
      imports: [ExtractMessage],
      providers: [
        { provide: OrdersService, useValue: { extractOrders } },
        { provide: TurnstileService, useValue: { getToken } },
        {
          provide: WorkspaceService,
          useValue: {
            workspace: signal({ extractionsRemaining, extractionsPerDay: 10, turnstileSiteKey }),
            refresh: () => undefined,
          },
        },
      ],
    });
    fixture = TestBed.createComponent(ExtractMessage);
    await fixture.whenStable();
  }

  const query = <T extends HTMLElement>(selector: string): T => fixture.nativeElement.querySelector(selector);

  async function extractFirstExample(): Promise<void> {
    query('.example').click();
    await fixture.whenStable();
    query('form').dispatchEvent(new Event('submit'));
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  beforeEach(() => {
    getToken.mockClear();
    extractOrders.mockReset().mockReturnValue(of(ORDER));
  });

  it('sends a bot-check token when the check is on', async () => {
    await create(10, 'site-key');
    await extractFirstExample();

    expect(extractOrders).toHaveBeenCalledWith({ conversationText: expect.stringContaining('sara tan') }, 'token');
  });

  it('skips the bot check when it is off', async () => {
    await create(10, null);
    await extractFirstExample();

    expect(getToken).not.toHaveBeenCalled();
    expect(extractOrders).toHaveBeenCalledWith(expect.anything(), null);
  });

  it("shows the server's reason when a limit is reached", async () => {
    extractOrders.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 429, error: { detail: 'Come back tomorrow.' } })),
    );
    await create(10, null);
    await extractFirstExample();

    expect(query('.error-text').textContent).toContain('Come back tomorrow.');
  });

  it('disables Extract once none are left', async () => {
    await create(0, null);
    query('.example').click();
    await fixture.whenStable();

    expect(query<HTMLButtonElement>('button[type="submit"]').disabled).toBe(true);
  });
});
