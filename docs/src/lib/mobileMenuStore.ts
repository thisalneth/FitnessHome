import type { RefObject } from 'react';

export type MobileMenuPhase = 'closed' | 'open' | 'closing';

export interface MobileMenuSnapshot {
  phase: MobileMenuPhase;
  isOpen: boolean;
  isActive: boolean;
}

export interface CloseMobileMenuOptions {
  /** Move keyboard focus back to the toggle button after closing. Default true. */
  restoreFocus?: boolean;
  /** Skip exit transition and unmount immediately. */
  immediate?: boolean;
}

const EXIT_DURATION_MS = 180;

const SERVER_SNAPSHOT: MobileMenuSnapshot = {
  phase: 'closed',
  isOpen: false,
  isActive: false,
};

let snapshot: MobileMenuSnapshot = SERVER_SNAPSHOT;

let toggleButtonRef: RefObject<HTMLButtonElement | null> | null = null;
let exitTimer: number | null = null;
const listeners = new Set<() => void>();

function emitChange() {
  for (const listener of listeners) {
    listener();
  }
}

function setPhase(nextPhase: MobileMenuPhase) {
  if (snapshot.phase === nextPhase) return;
  snapshot = {
    phase: nextPhase,
    isOpen: nextPhase === 'open',
    isActive: nextPhase !== 'closed',
  };
  emitChange();
}

function clearExitTimer() {
  if (exitTimer !== null) {
    window.clearTimeout(exitTimer);
    exitTimer = null;
  }
}

function prefersReducedMotion(): boolean {
  return (
    typeof window !== 'undefined' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches
  );
}

/** Registers the hamburger toggle ref so close handlers can restore focus accurately. */
export function registerMobileMenuButtonRef(
  ref: RefObject<HTMLButtonElement | null>
) {
  toggleButtonRef = ref;
}

/** Returns a stable reference to the currently registered toggle button element. */
export function getMobileMenuButtonElement(): HTMLButtonElement | null {
  return toggleButtonRef?.current ?? null;
}

/** Opens the mobile menu overlay immediately, canceling any pending exit transition. */
export function openMobileMenu() {
  clearExitTimer();
  setPhase('open');
}

/**
 * Transitions the mobile menu to closing (or directly closed when reduced motion
 * or immediate unmount is requested) and optionally restores button focus.
 */
export function closeMobileMenu(options: CloseMobileMenuOptions = {}) {
  const { restoreFocus = true, immediate = false } = options;
  if (snapshot.phase === 'closed') return;

  clearExitTimer();

  const shouldRestore = restoreFocus && !immediate;
  const focusToggleButton = () => {
    if (!shouldRestore) return;
    requestAnimationFrame(() => {
      toggleButtonRef?.current?.focus();
    });
  };

  if (immediate || prefersReducedMotion()) {
    setPhase('closed');
    focusToggleButton();
    return;
  }

  if (snapshot.phase === 'open') {
    setPhase('closing');
    focusToggleButton();
  }

  exitTimer = window.setTimeout(() => {
    exitTimer = null;
    setPhase('closed');
  }, EXIT_DURATION_MS);
}

/** Toggles between open and closing/closed states. */
export function toggleMobileMenu() {
  if (snapshot.phase === 'open') {
    closeMobileMenu({ restoreFocus: true });
  } else {
    openMobileMenu();
  }
}

export function subscribeMobileMenu(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function getMobileMenuSnapshot(): MobileMenuSnapshot {
  return snapshot;
}

export function getMobileMenuServerSnapshot(): MobileMenuSnapshot {
  return SERVER_SNAPSHOT;
}
