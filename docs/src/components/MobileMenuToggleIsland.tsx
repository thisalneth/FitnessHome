'use client';

import { useEffect, useRef, useSyncExternalStore } from 'react';
import { MOBILE_NAV_ID, MobileMenuToggle } from './MobileMenuToggle';
import {
  getMobileMenuServerSnapshot,
  getMobileMenuSnapshot,
  registerMobileMenuButtonRef,
  subscribeMobileMenu,
  toggleMobileMenu,
} from '../lib/mobileMenuStore';

export interface MobileMenuToggleIslandProps {
  /** ID of the drawer element controlled by this button. */
  controlsId?: string;
}

/**
 * Hydrated header island wrapping MobileMenuToggle and synchronizing open state
 * and focus restoration through the shared mobile menu store.
 */
export function MobileMenuToggleIsland({
  controlsId = MOBILE_NAV_ID,
}: MobileMenuToggleIslandProps) {
  const buttonRef = useRef<HTMLButtonElement | null>(null);
  const { isOpen } = useSyncExternalStore(
    subscribeMobileMenu,
    getMobileMenuSnapshot,
    getMobileMenuServerSnapshot
  );

  useEffect(() => {
    registerMobileMenuButtonRef(buttonRef);
  }, []);

  return (
    <MobileMenuToggle
      buttonRef={buttonRef}
      isOpen={isOpen}
      onToggle={toggleMobileMenu}
      controlsId={controlsId}
    />
  );
}

export default MobileMenuToggleIsland;
