'use client';

import type { ReactNode } from 'react';
import { MotionConfig } from 'motion/react';
import { EQ_TRANSITION_BASE } from './motion-presets';

export interface MotionProviderProps {
  readonly children: ReactNode;
}

export function MotionProvider({ children }: MotionProviderProps) {
  return (
    <MotionConfig reducedMotion="user" transition={EQ_TRANSITION_BASE}>
      {children}
    </MotionConfig>
  );
}
