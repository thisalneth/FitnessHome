'use client';

import { useEffect, useRef } from 'react';
import gsap from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { useGSAP } from '@gsap/react';
import { getLandingLoader } from '../lib/landingLoader';

gsap.registerPlugin(useGSAP, ScrollTrigger);

export interface ScrollMouseProps {
  /** Leading label copy shown before the accent word. */
  label?: string;
  /** Lime-green accented trailing word. */
  accent?: string;
  /** Optional class applied to the outer scroll-away wrapper. */
  className?: string;
  /** Enables ScrollTrigger scrub to lift and fade out on scroll. Default true. */
  scrollAway?: boolean;
}

/**
 * Subtle animated scroll-down cue for dark hero sections.
 * Loops an independent mouse-body nudge and scroll-wheel pulse via GSAP,
 * gated on viewport intersection, splash-load completion, and reduced motion.
 */
export function ScrollMouse({
  label = 'Scroll to',
  accent = 'Explore',
  className,
  scrollAway = true,
}: ScrollMouseProps) {
  const outerRef = useRef<HTMLDivElement>(null);
  const cueRef = useRef<HTMLDivElement>(null);
  const mouseRef = useRef<SVGSVGElement>(null);
  const wheelRef = useRef<SVGPathElement>(null);

  useEffect(() => {
    const loader = getLandingLoader();
    loader.reportStage('ui', 1);

    return loader.onComplete(() => {
      ScrollTrigger.refresh();
    });
  }, []);

  useGSAP(
    () => {
      const cueEl = cueRef.current;
      const mouseEl = mouseRef.current;
      const wheelEl = wheelRef.current;
      if (!cueEl || !mouseEl || !wheelEl) return;

      const media = gsap.matchMedia();

      media.add('(prefers-reduced-motion: no-preference)', () => {
        gsap.set(mouseEl, { transformOrigin: 'center center' });

        const cycle = gsap.timeline({
          paused: true,
          delay: 0.8,
          repeat: -1,
          repeatDelay: 0.32,
        });

        cycle
          .to(wheelEl, { y: 4.5, duration: 0.58, ease: 'sine.inOut' }, 0)
          .to(mouseEl, { y: 3, rotation: -7, duration: 0.38, ease: 'sine.inOut' }, 0.12)
          .to(wheelEl, { opacity: 0, duration: 0.33, ease: 'sine.in' }, 0.25)
          .to(mouseEl, { y: 0, rotation: 0, duration: 0.56, ease: 'sine.inOut' }, 0.5)
          .set(wheelEl, { y: 0 }, 0.59)
          .to(wheelEl, { opacity: 1, duration: 0.32, ease: 'sine.out' }, 0.72);

        let isVisible = false;
        let isPageReady = !document.documentElement.hasAttribute('data-page-load');

        const syncPlayback = () => {
          if (isVisible && isPageReady) {
            if (cycle.paused()) {
              cycle.restart(true);
            }
          } else {
            cycle.pause(0);
          }
        };

        const intersectionObserver = new IntersectionObserver(
          (entries) => {
            isVisible = (entries[0]?.intersectionRatio ?? 0) >= 0.5;
            syncPlayback();
          },
          { threshold: 0.5 }
        );
        intersectionObserver.observe(cueEl);

        const mutationObserver = new MutationObserver(() => {
          isPageReady = !document.documentElement.hasAttribute('data-page-load');
          syncPlayback();
        });
        mutationObserver.observe(document.documentElement, {
          attributes: true,
          attributeFilter: ['data-page-load'],
        });

        return () => {
          intersectionObserver.disconnect();
          mutationObserver.disconnect();
          cycle.kill();
        };
      });

      return () => {
        media.revert();
      };
    },
    { scope: cueRef }
  );

  useGSAP(
    () => {
      if (!scrollAway) return;
      const outerEl = outerRef.current;
      if (!outerEl) return;

      const media = gsap.matchMedia();

      media.add(
        {
          reduceMotion: '(prefers-reduced-motion: reduce)',
          fullMotion: '(prefers-reduced-motion: no-preference)',
        },
        (context) => {
          const reduceMotion = context.conditions?.reduceMotion ?? false;

          gsap.to(outerEl, {
            opacity: 0,
            y: reduceMotion ? 0 : -12,
            ease: 'none',
            scrollTrigger: {
              trigger: outerEl,
              start: 'clamp(bottom bottom)',
              end: () => `+=${Math.round(window.innerHeight * 0.24)}`,
              scrub: 0.5,
              invalidateOnRefresh: true,
            },
          });
        }
      );

      return () => {
        media.revert();
      };
    },
    { scope: outerRef, dependencies: [scrollAway] }
  );

  return (
    <div
      ref={outerRef}
      className={className}
      style={{ willChange: 'transform, opacity' }}
    >
      <div
        ref={cueRef}
        style={{
          display: 'inline-flex',
          alignItems: 'center',
          gap: '0.375rem',
          userSelect: 'none',
          WebkitUserSelect: 'none',
        }}
      >
        <span
          aria-hidden="true"
          style={{
            width: '24px',
            height: '24px',
            display: 'grid',
            placeItems: 'center',
            flexShrink: 0,
          }}
        >
          <svg
            ref={mouseRef}
            width="15.5"
            height="21.5"
            viewBox="0 0 15.5 21.5"
            fill="none"
            stroke="#e5e5e5"
            strokeWidth="1.5"
            strokeLinecap="round"
            strokeLinejoin="round"
            style={{ overflow: 'visible', willChange: 'transform' }}
          >
            <path d="M7.75 0.75A7 7 0 0 1 14.75 7.75V13.75A7 7 0 0 1 0.75 13.75V7.75A7 7 0 0 1 7.75 0.75Z" />
            <path
              ref={wheelRef}
              d="M7.75 4.75V8.75"
              style={{ willChange: 'transform, opacity' }}
            />
          </svg>
        </span>
        <span
          style={{
            fontSize: '0.875rem',
            lineHeight: 1.2,
            fontWeight: 600,
            letterSpacing: '0.01em',
            color: '#e5e5e5',
          }}
        >
          {label}{' '}
          <span style={{ color: '#C7F36B' }}>{accent}</span>
        </span>
      </div>
    </div>
  );
}

export default ScrollMouse;
