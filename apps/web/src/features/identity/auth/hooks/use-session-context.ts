'use client';

import { createContext, createElement, useContext, type ReactNode } from 'react';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasAnyRole, hasPermission } from '@/lib/auth/permission-guard';

export interface SessionContextValue {
  readonly session: AuthenticatedSessionContext | null;
  readonly can: (permission: string) => boolean;
  readonly hasRole: (roles: ReadonlyArray<string>) => boolean;
}

const SessionReactContext = createContext<SessionContextValue>({
  session: null,
  can: () => false,
  hasRole: () => false
});

export function SessionContextProvider({
  session,
  children
}: {
  readonly session: AuthenticatedSessionContext | null;
  readonly children: ReactNode;
}) {
  const value: SessionContextValue = {
    session,
    can: (permission) => hasPermission(session, permission),
    hasRole: (roles) => hasAnyRole(session, roles)
  };

  return createElement(SessionReactContext.Provider, { value }, children);
}

export function useSessionContext(): SessionContextValue {
  return useContext(SessionReactContext);
}
