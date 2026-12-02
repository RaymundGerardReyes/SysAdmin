'use client';

import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { signOutCurrentSession } from '../api/auth.client';

export function SignOutButton() {
  const [isSigningOut, setIsSigningOut] = useState(false);

  const handleSignOut = async () => {
    if (isSigningOut) return;
    setIsSigningOut(true);
    try {
      await signOutCurrentSession();
      window.location.assign('/login');
    } catch (err) {
      if (err instanceof ApiClientError && err.translated.status === 401) {
        window.location.assign('/login');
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
