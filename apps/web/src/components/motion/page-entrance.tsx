'use client';

import type { ReactNode } from 'react';
import { motion } from 'motion/react';
import { fadeUpVariants, staggerContainerVariants, staggerItemVariants } from './motion-presets';

export interface PageEntranceProps {
  readonly children: ReactNode;
  readonly className?: string;
}

export function PageEntrance({ children, className }: PageEntranceProps) {
  return (
    <motion.div
      variants={fadeUpVariants}
      initial="hidden"
      animate="visible"
      className={className}
    >
      {children}
    </motion.div>
  );
}

export interface StaggerGridProps {
  readonly children: ReactNode;
  readonly className?: string;
  readonly ariaLabel?: string;
}

export function StaggerGrid({ children, className, ariaLabel }: StaggerGridProps) {
  return (
    <motion.section
      aria-label={ariaLabel}
      variants={staggerContainerVariants}
      initial="hidden"
      animate="visible"
      className={className}
    >
      {children}
    </motion.section>
  );
}

export interface StaggerItemProps {
  readonly children: ReactNode;
  readonly className?: string;
}

export function StaggerItem({ children, className }: StaggerItemProps) {
  return (
    <motion.div variants={staggerItemVariants} className={className}>
      {children}
    </motion.div>
  );
}
