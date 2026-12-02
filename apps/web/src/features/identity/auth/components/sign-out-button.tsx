'use client';

import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { signOutCurrentSession } from '../api/auth.client';

export interface SignOutButtonProps {
  readonly onSignedOut?: () => void;
}

export function SignOutButton({ onSignedOut }: SignOutButtonProps = {}) {
  const [isSigningOut, setIsSigningOut] = useState(false);

  const navigateToLogin = () => {
    if (onSignedOut) {
      onSignedOut();
      return;
    }
    window.location.assign('/login');
  };

  const handleSignOut = async () => {
    if (isSigningOut) return;
    setIsSigningOut(true);
    try {
      await signOutCurrentSession();
      navigateToLogin();
    } catch (err) {
      if (err instanceof ApiClientError && err.translated.status === 401) {
        navigateToLogin();
        return;
      }
      setIsSigningOut(false);
    }
  };

  return (
    <Button type="button" onClick={handleSignOut} disabled={isSigningOut}>
      {isSigningOut ? 'Signing Out...' : 'Sign Out'}
    </Button>
  );
}
