export interface BusinessModel {
  name: string;
  address: string;
  email: string;
  phoneNumber: string;
}

/** The visitor's private copy of the demo bakery. */
export interface WorkspaceModel {
  business: BusinessModel;
  extractionsRemaining: number;
  extractionsPerDay: number;
  idleHours: number;
  /** Null when the bot check is switched off (local development). */
  turnstileSiteKey: string | null;
}
