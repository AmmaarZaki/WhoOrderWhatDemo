import { DOCUMENT, Injectable, inject } from '@angular/core';

interface TurnstileApi {
  render(container: HTMLElement, options: Record<string, unknown>): string;
  remove(widgetId: string): void;
}

const SCRIPT_URL = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
const TIMEOUT_MS = 60_000;

/** Gets a one-time Cloudflare Turnstile token. Most visitors never see the check. */
@Injectable({
  providedIn: 'root',
})
export class TurnstileService {
  private readonly document = inject(DOCUMENT);
  private script: Promise<TurnstileApi> | null = null;

  /** Resolves with a token; rejects when the check fails. The check shows in `container` if needed. */
  public async getToken(siteKey: string, container: HTMLElement): Promise<string> {
    const turnstile = await this.load();
    let widgetId: string | undefined;
    let timer: ReturnType<typeof setTimeout> | undefined;

    try {
      return await new Promise<string>((resolve, reject) => {
        timer = setTimeout(() => reject(new Error('Turnstile timed out')), TIMEOUT_MS);
        widgetId = turnstile.render(container, {
          sitekey: siteKey,
          appearance: 'interaction-only',
          callback: resolve,
          'error-callback': (code: string) => reject(new Error(`Turnstile error ${code}`)),
        });
      });
    } finally {
      clearTimeout(timer);
      if (widgetId !== undefined) {
        turnstile.remove(widgetId);
      }
    }
  }

  private load(): Promise<TurnstileApi> {
    this.script ??= new Promise<TurnstileApi>((resolve, reject) => {
      const script = this.document.createElement('script');
      script.src = SCRIPT_URL;
      script.async = true;
      script.onload = () => resolve((globalThis as unknown as { turnstile: TurnstileApi }).turnstile);
      script.onerror = () => {
        this.script = null; // Allow another try, e.g. after a network drop.
        reject(new Error('Turnstile could not be loaded'));
      };
      this.document.head.appendChild(script);
    });
    return this.script;
  }
}
