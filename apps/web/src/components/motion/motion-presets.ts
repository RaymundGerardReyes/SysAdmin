import type { Transition, Variants } from 'motion/react';

export const EQ_EASE: [number, number, number, number] = [0.2, 0, 0, 1];

export const EQ_TRANSITION_FAST: Transition = {
  duration: 0.16,
  ease: EQ_EASE
};

export const EQ_TRANSITION_BASE: Transition = {
  duration: 0.22,
  ease: EQ_EASE
};

export const EQ_SPRING_INDICATOR: Transition = {
  type: 'spring',
  stiffness: 420,
  damping: 36,
  mass: 0.8
};

export const fadeUpVariants: Variants = {
  hidden: { opacity: 0, y: 8 },
  visible: {
    opacity: 1,
    y: 0,
    transition: EQ_TRANSITION_BASE
  }
};

export const staggerContainerVariants: Variants = {
  hidden: { opacity: 0 },
  visible: {
    opacity: 1,
    transition: {
      staggerChildren: 0.04,
      delayChildren: 0.02
    }
  }
};

export const staggerItemVariants: Variants = {
  hidden: { opacity: 0, y: 8 },
  visible: {
    opacity: 1,
    y: 0,
    transition: EQ_TRANSITION_BASE
  }
};
