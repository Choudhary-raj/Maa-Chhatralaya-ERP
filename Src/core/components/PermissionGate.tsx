import type { ReactNode } from 'react';
import { useAppSession } from '../context/AppSessionContext';
import { hasPermission } from '../permissions/evaluateAccess';
import type { PermissionKey } from '../../types/roles';

interface PermissionGateProps {
  permission: PermissionKey;
  branchId?: string;
  buildingId?: string;
  floorId?: string;
  fallback?: ReactNode;
  children: ReactNode;
}

/** Conditionally renders children only if active user passes permission + scope checks. */
export function PermissionGate({
  permission,
  branchId,
  buildingId,
  floorId,
  fallback = null,
  children,
}: PermissionGateProps) {
  const { activeUser } = useAppSession();
  const verdict = hasPermission(activeUser, permission, { branchId, buildingId, floorId });

  if (!verdict.allowed) {
    return <>{fallback}</>;
  }
  return <>{children}</>;
}
