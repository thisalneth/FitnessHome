'use client';

import type { RefObject } from 'react';

export const MOBILE_NAV_ID = 'header-mobile-navigation';

export interface MobileMenuToggleProps {
  /** Ref forwarded to the native toggle button element for focus restoration. */
  buttonRef: RefObject<HTMLButtonElement | null>;
  /** Whether the controlled mobile navigation panel is currently open. */
  isOpen: boolean;
  /** Callback invoked when the visitor activates the toggle button. */
  onToggle: () => void;
  /** Optional ID of the controlled navigation drawer. Defaults to MOBILE_NAV_ID. */
  controlsId?: string;
}

/**
 * Asymmetric 3-bar hamburger button that morphs into a centered X using
 * pure Tailwind CSS v4 transform utilities gated on reduced motion.
 */
export function MobileMenuToggle({
  buttonRef,
  isOpen,
  onToggle,
  controlsId = MOBILE_NAV_ID,
}: MobileMenuToggleProps) {
  return (
    <button
      ref={buttonRef}
      type="button"
      onClick={onToggle}
      aria-label={isOpen ? 'Close menu' : 'Open menu'}
      aria-expanded={isOpen}
      aria-controls={controlsId}
      className="group/menu grid size-11 shrink-0 cursor-pointer place-items-center rounded-sm border-0 bg-transparent p-0 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent lg:hidden"
    >
      <span aria-hidden="true" className="relative block h-[30px] w-[38px]">
        <span className="bg-accent absolute top-[7px] left-[13px] block h-0.5 w-[18px] rounded-full group-aria-expanded/menu:-translate-x-[5px] group-aria-expanded/menu:translate-y-[7px] group-aria-expanded/menu:scale-x-[1.22] group-aria-expanded/menu:-rotate-45 motion-safe:transition-[translate,rotate,scale] motion-safe:duration-[220ms] motion-safe:ease-out" />
        <span className="bg-accent absolute top-[14px] left-[7px] block h-0.5 w-[24px] rounded-full group-aria-expanded/menu:scale-x-50 group-aria-expanded/menu:opacity-0 motion-safe:transition-[scale,opacity] motion-safe:duration-150" />
        <span className="bg-accent absolute top-[21px] left-[7px] block h-0.5 w-[18px] rounded-full group-aria-expanded/menu:translate-x-px group-aria-expanded/menu:-translate-y-[7px] group-aria-expanded/menu:scale-x-[1.22] group-aria-expanded/menu:rotate-45 motion-safe:transition-[translate,rotate,scale] motion-safe:duration-[220ms] motion-safe:ease-out" />
      </span>
    </button>
  );
}

export default MobileMenuToggle;
