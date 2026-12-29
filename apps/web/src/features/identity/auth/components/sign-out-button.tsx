'use client';

import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Icon } from '@/components/ui/icon';
import { ApiClientError } from '@/lib/api/browser-client';
import { signOutCurrentSession } from '../api/auth.client';

export interface SignOutButtonProps {
  readonly onSignedOut?: () => void;
  readonly className?: string;
}

export function SignOutButton({ onSignedOut, className }: SignOutButtonProps = {}) {
  const [isSigningOut, setIsSigningOut] = useState(false);
  const [failed, setFailed] = useState(false);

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
    setFailed(false);
    try {
      await signOutCurrentSession();
      navigateToLogin();
    } catch (err) {
      if (err instanceof ApiClientError && err.translated.status === 401) {
        navigateToLogin();
        return;
      }
      setFailed(true);
      setIsSigningOut(false);
    }
  };

  return (
    <>
      <Button type="button" className={className} onClick={handleSignOut} disabled={isSigningOut}>
        <Icon name="signOut" size={16} />
        {isSigningOut ? 'Signing Out...' : 'Sign Out'}
      </Button>
      {failed && (
        <p role="alert" className="mt-2 text-xs text-status-danger">
          You are still signed in. Check your connection and try again.
        </p>
      )}
    </>
  );
}
