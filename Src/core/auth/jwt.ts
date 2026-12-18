/** Display-only helper. The frontend NEVER trusts these claims for authorization: the backend re-validates every request. */
export function readRoleCode(accessToken: string): string | null {
  try {
    const payload = accessToken.split('.')[1];
    if (!payload) return null;
    const json = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
    const claims = JSON.parse(json) as Record<string, unknown>;
    const role =
      claims['role'] ?? claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
    return typeof role === 'string' ? role : null;
  } catch {
    return null;
  }
}
