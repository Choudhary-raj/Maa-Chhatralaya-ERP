import type { ReactNode } from 'react';
import { useAuth } from '../auth/AuthContext';
import { useAppSession } from '../context/AppSessionContext';
import { hasPermission } from '../permissions/evaluateAccess';
import type { PermissionKey } from '../../types/roles';

interface PermissionGateProps {
  /** Sandbox checkbox permission (prototype mock staff model). */
  permission?: PermissionKey;
  /**
   * Real backend permission code (e.g. "attendance.mark"), from the signed-in user's effective
   * permissions. When set it takes precedence over `permission`. This only hides UI; the backend
   * still authorizes every request and remains the authority.
   */
  code?: string;
  branchId?: string;
  buildingId?: string;
  floorId?: string;
  fallback?: ReactNode;
  children: ReactNode;
}

/** Real gate: needs only the signed-in session, not the sandbox simulation. */
function BackendPermissionGate({ code, fallback, children }: { code: string; fallback: ReactNode; children: ReactNode }) {
  const auth = useAuth();
  return auth.status === 'authenticated' && auth.hasPermission(code) ? <>{children}</> : <>{fallback}</>;
}

/** Prototype gate against the mock staff model (sandbox only). */
function SandboxPermissionGate({
  permission,
  branchId,
  buildingId,
  floorId,
  fallback,
  children,
}: Omit<PermissionGateProps, 'code' | 'permission'> & { permission: PermissionKey; fallback: ReactNode }) {
  const { activeUser } = useAppSession();
  const verdict = hasPermission(activeUser, permission, { branchId, buildingId, floorId });
  return verdict.allowed ? <>{children}</> : <>{fallback}</>;
}

/** Conditionally renders children only if the permission check passes. */
export function PermissionGate({ permission, code, fallback = null, children, ...scope }: PermissionGateProps) {
  if (code !== undefined) {
    return (
      <BackendPermissionGate code={code} fallback={fallback}>
        {children}
      </BackendPermissionGate>
    );
  }
  if (permission === undefined) {
    return <>{fallback}</>; // fail closed: a gate with no requirement shows nothing
  }
  return (
    <SandboxPermissionGate permission={permission} fallback={fallback} {...scope}>
      {children}
    </SandboxPermissionGate>
  );
}
