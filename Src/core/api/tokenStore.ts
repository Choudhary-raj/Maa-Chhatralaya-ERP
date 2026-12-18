/**
 * In-memory session credentials. Deliberately NOT written to localStorage, sessionStorage,
 * cookies or the URL: script-readable persistent storage would let any XSS steal a long-lived
 * refresh token. Trade-off: a page reload requires signing in again.
 */
export interface TokenPair {
  accessToken: string;
  refreshToken: string;
}

export class TokenStore {
  private pair: TokenPair | null = null;

  get accessToken(): string | null {
    return this.pair?.accessToken ?? null;
  }
  get refreshToken(): string | null {
    return this.pair?.refreshToken ?? null;
  }
  set(pair: TokenPair): void {
    this.pair = { ...pair };
  }
  clear(): void {
    this.pair = null;
  }
}
