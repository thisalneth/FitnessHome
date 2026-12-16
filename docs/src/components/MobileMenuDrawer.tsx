'use client';

import {
  useCallback,
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
  useSyncExternalStore,
} from 'react';
import gsap from 'gsap';
import { useGSAP } from '@gsap/react';
import { MOBILE_NAV_ID } from './MobileMenuToggle';
import {
  closeMobileMenu,
  getMobileMenuServerSnapshot,
  getMobileMenuSnapshot,
  subscribeMobileMenu,
} from '../lib/mobileMenuStore';

gsap.registerPlugin(useGSAP);

export interface MobileNavSubLink {
  label: string;
  description?: string;
  href: string;
}

export interface MobileNavItem {
  label: string;
  href: string;
  matchPrefix?: string;
  subLinks?: readonly MobileNavSubLink[];
}

export interface MobileMenuCta {
  prompt: string;
  label: string;
  href: string;
}

export interface MobileMenuSocialLink {
  label: string;
  href: string;
}

export interface MobileMenuDrawerProps {
  navItems: readonly MobileNavItem[];
  currentPath?: string;
  cta?: MobileMenuCta;
  socialLinks?: readonly MobileMenuSocialLink[];
  controlsId?: string;
}

const FOCUSABLE_SELECTOR = [
  'a[href]',
  'button:not([disabled])',
  'input:not([disabled])',
  'select:not([disabled])',
  'textarea:not([disabled])',
  '[tabindex]:not([tabindex="-1"])',
].join(', ');

function isRouteActive(item: MobileNavItem, currentPath: string): boolean {
  const prefix = item.matchPrefix ?? item.href;
  return currentPath === prefix || currentPath.startsWith(prefix);
}

function getFocusableElements(root: HTMLElement): HTMLElement[] {
  return Array.from(root.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR)).filter(
    (el) => {
      if (el.closest('[hidden]') || el.closest('[inert]')) return false;
      const style = window.getComputedStyle(el);
      if (style.display === 'none' || style.visibility === 'hidden') return false;
      return el.getClientRects().length > 0;
    }
  );
}

function RowArrowIcon() {
  return (
    <svg
      width="12.5"
      height="11"
      viewBox="0 0 13 11"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.5"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M1 5.5H11.5" />
      <path d="M7.5 1.5L11.5 5.5L7.5 9.5" />
    </svg>
  );
}

function ChevronIcon({ rotated }: { rotated: boolean }) {
  return (
    <svg
      width="16"
      height="16"
      viewBox="0 0 16 16"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.5"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      className={`size-4 shrink-0 motion-safe:transition-transform motion-safe:duration-200 ${
        rotated ? 'text-accent rotate-90' : ''
      }`}
    >
      <path d="M6 3.5L10.5 8L6 12.5" />
    </svg>
  );
}

function ExternalDiagonalArrow() {
  return (
    <svg
      width="6"
      height="6"
      viewBox="0 0 6 6"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.25"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      className="size-[6px] shrink-0"
    >
      <path d="M1 5L5 1" />
      <path d="M1.5 1H5V4.5" />
    </svg>
  );
}

/**
 * Full-viewport frosted overlay navigation drawer with numbered editorial rows,
 * modal focus trapping, background inert locking, and GSAP entrance choreography.
 */
export function MobileMenuDrawer({
  navItems,
  currentPath = '/',
  cta,
  socialLinks = [],
  controlsId = MOBILE_NAV_ID,
}: MobileMenuDrawerProps) {
  const { phase, isOpen, isActive } = useSyncExternalStore(
    subscribeMobileMenu,
    getMobileMenuSnapshot,
    getMobileMenuServerSnapshot
  );

  const containerRef = useRef<HTMLDivElement | null>(null);
  const entranceTimelineRef = useRef<gsap.core.Timeline | null>(null);
  const flipRectsRef = useRef<Map<HTMLElement, number>>(new Map());
  const [expandedKey, setExpandedKey] = useState<string | null>(null);

  const completeEntrance = useCallback(() => {
    const tl = entranceTimelineRef.current;
    if (tl && tl.isActive()) {
      tl.progress(1);
    }
  }, []);

  const captureShiftablePositions = useCallback(() => {
    const container = containerRef.current;
    const map = new Map<HTMLElement, number>();
    if (!container) return map;

    container.querySelectorAll<HTMLElement>('[data-menu-shiftable]').forEach((el) => {
      map.set(el, el.getBoundingClientRect().top);
    });
    return map;
  }, []);

  const handleToggleSubLinks = useCallback(
    (key: string) => {
      const container = containerRef.current;
      const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

      if (expandedKey === key) {
        const subItems = container?.querySelectorAll<HTMLElement>('[data-menu-sub-item]');
        if (!reducedMotion && subItems && subItems.length > 0) {
          gsap.to(subItems, {
            opacity: 0,
            y: -4,
            duration: 0.11,
            ease: 'power2.in',
            onComplete: () => {
              flipRectsRef.current = captureShiftablePositions();
              setExpandedKey(null);
            },
          });
          return;
        }
        flipRectsRef.current = captureShiftablePositions();
        setExpandedKey(null);
        return;
      }

      flipRectsRef.current = captureShiftablePositions();
      setExpandedKey(key);
    },
    [captureShiftablePositions, expandedKey]
  );

  // Reset expanded submenu after full unmount
  useEffect(() => {
    if (phase === 'closed') {
      setExpandedKey(null);
    }
  }, [phase]);

  // Animate sub-link reveal and FLIP shifts when expandedKey changes
  useLayoutEffect(() => {
    const container = containerRef.current;
    if (!container || phase !== 'open') return;

    const prevRects = flipRectsRef.current;
    flipRectsRef.current = new Map();

    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      return;
    }

    if (prevRects.size > 0) {
      prevRects.forEach((prevTop, el) => {
        const nextTop = el.getBoundingClientRect().top;
        const deltaY = prevTop - nextTop;
        if (Math.abs(deltaY) > 0.5) {
          gsap.fromTo(
            el,
            { y: deltaY },
            { y: 0, duration: 0.22, ease: 'power3.out', clearProps: 'transform' }
          );
        }
      });
    }

    if (expandedKey) {
      const subRules = container.querySelectorAll<HTMLElement>('[data-menu-sub-rule]');
      const subItems = container.querySelectorAll<HTMLElement>('[data-menu-sub-item]');

      if (subRules.length > 0) {
        gsap.fromTo(
          subRules,
          { scaleX: 0, transformOrigin: 'left center' },
          {
            scaleX: 1,
            duration: 0.18,
            stagger: 0.028,
            ease: 'power3.out',
            clearProps: 'transform',
          }
        );
      }

      if (subItems.length > 0) {
        gsap.fromTo(
          subItems,
          { opacity: 0, y: 8 },
          {
            opacity: 1,
            y: 0,
            duration: 0.2,
            stagger: 0.028,
            ease: 'power3.out',
            clearProps: 'transform,opacity',
          }
        );
      }
    }
  }, [expandedKey, phase]);

  // Apply modal dialog attributes on the header wrapper, lock page scroll, and set background inert
  useEffect(() => {
    if (!isActive) return;

    const overlayEl = containerRef.current;
    const navEl = overlayEl?.closest<HTMLElement>('.fh-nav');
    if (!navEl) return;

    const prevRole = navEl.getAttribute('role');
    const prevAriaModal = navEl.getAttribute('aria-modal');
    const prevAriaLabel = navEl.getAttribute('aria-label');

    navEl.setAttribute('role', 'dialog');
    navEl.setAttribute('aria-modal', 'true');
    navEl.setAttribute('aria-label', 'Site menu');
    navEl.setAttribute('data-menu-active', 'true');

    const inertTargets: HTMLElement[] = [];
    let current: HTMLElement | null = navEl;
    while (current && current.parentElement && current !== document.body) {
      const parent = current.parentElement;
      for (const sibling of Array.from(parent.children)) {
        if (
          sibling !== current &&
          sibling instanceof HTMLElement &&
          sibling.tagName !== 'SCRIPT' &&
          sibling.tagName !== 'STYLE' &&
          !sibling.inert
        ) {
          sibling.inert = true;
          inertTargets.push(sibling);
        }
      }
      current = parent;
    }

    const html = document.documentElement;
    const body = document.body;
    const gutterWidth = Math.max(0, window.innerWidth - html.clientWidth);
    const prevOverflow = html.style.overflow;
    const prevOverscroll = html.style.overscrollBehavior;
    const prevScrollbarGutter = html.style.scrollbarGutter;
    const prevBodyPaddingRight = body.style.paddingRight;

    html.style.overflow = 'hidden';
    html.style.overscrollBehavior = 'none';
    html.style.scrollbarGutter = 'auto';

    if (gutterWidth > 0) {
      const computedPaddingRight = parseFloat(window.getComputedStyle(body).paddingRight) || 0;
      body.style.paddingRight = `${computedPaddingRight + gutterWidth}px`;
    }

    navEl.dispatchEvent(new CustomEvent('fh:menu-state-change'));

    return () => {
      if (prevRole === null) navEl.removeAttribute('role');
      else navEl.setAttribute('role', prevRole);

      if (prevAriaModal === null) navEl.removeAttribute('aria-modal');
      else navEl.setAttribute('aria-modal', prevAriaModal);

      if (prevAriaLabel === null) navEl.removeAttribute('aria-label');
      else navEl.setAttribute('aria-label', prevAriaLabel);

      navEl.removeAttribute('data-menu-active');
      navEl.removeAttribute('data-menu-open');

      for (const el of inertTargets) {
        el.inert = false;
      }

      html.style.overflow = prevOverflow;
      html.style.overscrollBehavior = prevOverscroll;
      html.style.scrollbarGutter = prevScrollbarGutter;
      body.style.paddingRight = prevBodyPaddingRight;

      navEl.dispatchEvent(new CustomEvent('fh:menu-state-change'));
    };
  }, [isActive]);

  // Synchronize open state onto the header bar so CSS backdrop hiding and 6px nudge run immediately
  useEffect(() => {
    if (!isActive) return;
    const navEl = containerRef.current?.closest<HTMLElement>('.fh-nav');
    if (!navEl) return;

    navEl.setAttribute('data-menu-open', isOpen ? 'true' : 'false');
    navEl.dispatchEvent(new CustomEvent('fh:menu-state-change'));
  }, [isActive, isOpen]);

  // Focus trap, Escape dismissal, route lifecycle, and desktop breakpoint auto-close
  useEffect(() => {
    if (!isOpen) return;
    const navEl = containerRef.current?.closest<HTMLElement>('.fh-nav');

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        closeMobileMenu({ restoreFocus: true });
        return;
      }

      if (event.key !== 'Tab' || !navEl) return;

      const focusables = getFocusableElements(navEl);
      if (focusables.length === 0) return;

      const first = focusables[0];
      const last = focusables[focusables.length - 1];
      const active = document.activeElement as HTMLElement | null;

      if (!active || !navEl.contains(active)) {
        event.preventDefault();
        (event.shiftKey ? last : first).focus();
        return;
      }

      if (event.shiftKey && active === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && active === last) {
        event.preventDefault();
        first.focus();
      }
    };

    const handleImmediateClose = () => {
      closeMobileMenu({ immediate: true, restoreFocus: false });
    };

    const desktopMedia = window.matchMedia('(min-width: 64rem)');
    const handleBreakpointChange = (event: MediaQueryListEvent) => {
      if (event.matches) {
        handleImmediateClose();
      }
    };

    document.addEventListener('keydown', handleKeyDown);
    window.addEventListener('popstate', handleImmediateClose);
    window.addEventListener('pagehide', handleImmediateClose);
    desktopMedia.addEventListener('change', handleBreakpointChange);

    return () => {
      document.removeEventListener('keydown', handleKeyDown);
      window.removeEventListener('popstate', handleImmediateClose);
      window.removeEventListener('pagehide', handleImmediateClose);
      desktopMedia.removeEventListener('change', handleBreakpointChange);
    };
  }, [isOpen]);

  // GSAP entrance choreography scoped to containerRef
  useGSAP(
    () => {
      if (phase !== 'open') return;
      const container = containerRef.current;
      if (!container) return;

      const media = gsap.matchMedia();

      media.add('(prefers-reduced-motion: no-preference)', () => {
        const tl = gsap.timeline({
          defaults: { ease: 'power3.out', clearProps: 'transform,opacity' },
        });
        entranceTimelineRef.current = tl;

        const backdrop = container.querySelectorAll<HTMLElement>('[data-menu-backdrop]');
        const content = container.querySelectorAll<HTMLElement>('[data-menu-content]');
        const fadeUps = container.querySelectorAll<HTMLElement>('[data-menu-fade-up]');
        const rules = container.querySelectorAll<HTMLElement>('[data-menu-rule]');
        const arrows = container.querySelectorAll<HTMLElement>('[data-menu-arrow]');
        const ctaEls = container.querySelectorAll<HTMLElement>('[data-menu-cta]');
        const socials = container.querySelectorAll<HTMLElement>('[data-menu-social]');

        if (backdrop.length > 0) {
          tl.from(backdrop, { opacity: 0, duration: 0.24 }, 0);
        }
        if (content.length > 0) {
          tl.from(content, { y: -10, duration: 0.28 }, 0);
        }
        if (fadeUps.length > 0) {
          tl.from(fadeUps, { y: 12, opacity: 0, duration: 0.24, stagger: 0.05 }, 0.045);
        }
        if (rules.length > 0) {
          tl.from(
            rules,
            {
              scaleX: 0,
              transformOrigin: 'left center',
              duration: 0.22,
              stagger: 0.052,
            },
            0.072
          );
        }
        if (arrows.length > 0) {
          tl.from(arrows, { x: -4, opacity: 0, duration: 0.22, stagger: 0.05 }, 0.095);
        }
        if (ctaEls.length > 0) {
          tl.from(ctaEls, { y: 10, scale: 0.975, opacity: 0, duration: 0.24 }, 0.345);
        }
        if (socials.length > 0) {
          tl.from(socials, { y: 6, opacity: 0, duration: 0.18, stagger: 0.018 }, 0.38);
        }

        return () => {
          if (entranceTimelineRef.current === tl) {
            entranceTimelineRef.current = null;
          }
        };
      });

      return () => {
        media.revert();
      };
    },
    { scope: containerRef, dependencies: [phase] }
  );

  const handleLinkClick = useCallback(
    (event: React.MouseEvent<HTMLAnchorElement>) => {
      const anchor = event.currentTarget;
      const target = anchor.getAttribute('target');
      if (target === '_blank') return;

      try {
        const url = new URL(anchor.href, window.location.href);
        if (url.origin !== window.location.origin) return;

        if (url.pathname === window.location.pathname && url.hash) {
          closeMobileMenu({ restoreFocus: false });
        } else {
          closeMobileMenu({ immediate: true, restoreFocus: false });
        }
      } catch {
        closeMobileMenu({ immediate: true, restoreFocus: false });
      }
    },
    []
  );

  if (!isActive) {
    return <div id={controlsId} hidden />;
  }

  const isClosing = phase === 'closing';

  return (
    <div
      ref={containerRef}
      id={controlsId}
      inert={isClosing}
      onFocusCapture={completeEntrance}
      onClickCapture={completeEntrance}
      className="pointer-events-auto absolute inset-x-0 top-0 z-[1] h-dvh lg:hidden"
    >
      <div
        data-menu-backdrop=""
        aria-hidden="true"
        className={`absolute inset-0 bg-[#171717] backdrop-blur-[9px] backdrop-brightness-90 supports-backdrop-filter:bg-[#171717]/[0.84] motion-safe:transition-opacity motion-safe:duration-[180ms] motion-safe:ease-in ${
          isClosing ? 'opacity-0' : 'opacity-100'
        }`}
      />

      <div
        data-menu-scroll=""
        className={`absolute inset-x-0 top-[72px] bottom-0 touch-pan-y overflow-y-auto overscroll-y-contain [scrollbar-width:none] [&::-webkit-scrollbar]:hidden motion-safe:transition-[translate,transform,opacity] motion-safe:duration-[180ms] motion-safe:ease-in ${
          isClosing ? '-translate-y-1 opacity-0' : 'translate-y-0 opacity-100'
        }`}
      >
        <div
          data-menu-content=""
          className="mx-auto flex min-h-full max-w-[1280px] flex-col px-6 pt-10"
          style={{ paddingBottom: 'calc(24px + env(safe-area-inset-bottom, 0px))' }}
        >
          <nav aria-label="Mobile navigation">
            <div
              data-menu-fade-up=""
              className="pb-3 font-mono text-[11px] leading-4 tracking-[1.7px] text-neutral-400 uppercase"
            >
              MENU
            </div>
            <div data-menu-rule="" aria-hidden="true" className="h-px w-full bg-neutral-700" />

            <ul className="m-0 list-none p-0">
              {navItems.map((item, index) => {
                const indexText = String(index + 1).padStart(2, '0');
                const active = isRouteActive(item, currentPath);
                const hasSubLinks = Boolean(item.subLinks && item.subLinks.length > 0);
                const subOpen = expandedKey === item.label;
                const subPanelId = `${controlsId}-sub-${index}`;

                return (
                  <li key={item.href} data-menu-shiftable="">
                    {hasSubLinks ? (
                      <>
                        <button
                          type="button"
                          aria-expanded={subOpen}
                          aria-controls={subPanelId}
                          onClick={() => handleToggleSubLinks(item.label)}
                          className={`group flex min-h-[64px] w-full cursor-pointer items-center justify-between gap-4 border-0 bg-transparent p-0 text-left transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent ${
                            active
                              ? 'text-accent'
                              : 'text-neutral-100 hover:text-accent focus-visible:text-accent'
                          }`}
                        >
                          <span data-menu-fade-up="" className="flex items-baseline gap-[18px]">
                            <span className="font-mono text-[11px] tracking-[0.25px] text-neutral-400">
                              {indexText}
                            </span>
                            <span className="text-[24px] leading-8 font-medium tracking-[-0.55px]">
                              {item.label}
                            </span>
                          </span>
                          <span
                            data-menu-arrow=""
                            className="grid size-4 shrink-0 place-items-center text-neutral-400 transition-colors group-hover:text-accent group-focus-visible:text-accent"
                          >
                            <ChevronIcon rotated={subOpen} />
                          </span>
                        </button>

                        {subOpen && item.subLinks && (
                          <div id={subPanelId} className="pb-3 pl-8">
                            {item.subLinks.map((sub, subIdx) => (
                              <div key={sub.href}>
                                {subIdx > 0 && (
                                  <div
                                    data-menu-sub-rule=""
                                    aria-hidden="true"
                                    className="h-px w-full bg-neutral-100/10"
                                  />
                                )}
                                <a
                                  data-menu-sub-item=""
                                  href={sub.href}
                                  onClick={handleLinkClick}
                                  className="group flex min-h-12 items-center justify-between gap-3 py-2 text-neutral-200 no-underline transition-colors hover:text-accent focus-visible:text-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                                >
                                  <span className="flex flex-col gap-0.5">
                                    <span className="text-[15px] leading-5 font-medium">
                                      {sub.label}
                                    </span>
                                    {sub.description && (
                                      <span className="text-[13px] leading-4 text-neutral-400">
                                        {sub.description}
                                      </span>
                                    )}
                                  </span>
                                  <span
                                    aria-hidden="true"
                                    className="grid size-4 shrink-0 place-items-center text-neutral-400 transition-colors group-hover:text-accent group-focus-visible:text-accent"
                                  >
                                    <RowArrowIcon />
                                  </span>
                                </a>
                              </div>
                            ))}
                          </div>
                        )}
                      </>
                    ) : (
                      <a
                        href={item.href}
                        onClick={handleLinkClick}
                        aria-current={active ? 'page' : undefined}
                        className={`group flex min-h-[64px] w-full items-center justify-between gap-4 no-underline transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent ${
                          active
                            ? 'text-accent'
                            : 'text-neutral-100 hover:text-accent focus-visible:text-accent'
                        }`}
                      >
                        <span data-menu-fade-up="" className="flex items-baseline gap-[18px]">
                          <span className="font-mono text-[11px] tracking-[0.25px] text-neutral-400">
                            {indexText}
                          </span>
                          <span className="text-[24px] leading-8 font-medium tracking-[-0.55px]">
                            {item.label}
                          </span>
                        </span>
                        <span
                          data-menu-arrow=""
                          aria-hidden="true"
                          className={`grid size-4 shrink-0 place-items-center transition-colors ${
                            active
                              ? 'text-accent'
                              : 'text-neutral-400 group-hover:text-accent group-focus-visible:text-accent'
                          }`}
                        >
                          <RowArrowIcon />
                        </span>
                      </a>
                    )}
                    <div
                      data-menu-rule=""
                      aria-hidden="true"
                      className="h-px w-full bg-neutral-700"
                    />
                  </li>
                );
              })}
            </ul>
          </nav>

          {cta && (
            <div data-menu-shiftable="" className="grid gap-2.5 pt-8">
              <p
                data-menu-fade-up=""
                className="m-0 text-[14px] font-medium text-neutral-400"
              >
                {cta.prompt}
              </p>
              <a
                data-menu-cta=""
                href={cta.href}
                onClick={handleLinkClick}
                className="group relative flex min-h-[52px] w-full items-center justify-center rounded-sm bg-accent px-12 text-center text-base font-medium text-brand-black no-underline transition-all hover:brightness-95 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
              >
                <span>{cta.label}</span>
                <span
                  aria-hidden="true"
                  className="absolute right-[18px] grid size-4 place-items-center transition-transform duration-150 group-hover:translate-x-0.5"
                >
                  <RowArrowIcon />
                </span>
              </a>
            </div>
          )}

          {socialLinks.length > 0 && (
            <div
              data-menu-shiftable=""
              className="mt-auto flex flex-wrap items-center gap-x-2 pt-6"
            >
              {socialLinks.map((social) => (
                <a
                  key={social.href}
                  data-menu-social=""
                  href={social.href}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="inline-flex min-h-11 min-w-11 items-center gap-1.5 px-1 text-[14px] font-medium text-neutral-300 no-underline transition-colors hover:text-accent focus-visible:text-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                  <span>{social.label}</span>
                  <ExternalDiagonalArrow />
                  <span className="sr-only"> (opens in a new tab)</span>
                </a>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

export default MobileMenuDrawer;
