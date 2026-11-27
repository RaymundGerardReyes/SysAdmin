'use client';

import { useCallback, useState } from 'react';
import { getEmployee360Profile, type Employee360ProfileDto } from '../api/employees.client';

export function useEmployee360(initialProfile: Employee360ProfileDto) {
  const [profile, setProfile] = useState<Employee360ProfileDto>(initialProfile);

  const refreshProfile = useCallback(async () => {
    const fresh = await getEmployee360Profile(profile.id);
    setProfile(fresh);
  }, [profile.id]);

  return { profile, setProfile, refreshProfile };
}
