'use client';

import { Fragment, useRef } from 'react';
import gsap from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { useGSAP } from '@gsap/react';
import {
  CLEAR_PROPS,
  MOTION_EASE,
  MOTION_PRESETS,
  MOTION_TRIGGERS,
  bindFocusReveal,
  createBottomEdgeFallback,
  groupTokensByLine,
  waitForSplashComplete,
  type PendingRevealEntry,
} from '../lib/motion';

gsap.registerPlugin(useGSAP, ScrollTrigger);

export interface MaskedWordsProps {
  /** Full plain text to split into per-word clip masks and expose via `.sr-only`. */
  text: string;
  /** Semantic HTML tag to render. Defaults to `'p'`. */
  as?: 'p' | 'span' | 'div' | 'h1' | 'h2' | 'h3';
  /** Optional class names passed to the root element. */
  className?: string;
  /** `'self'` uses ScrollTrigger (`top 85%`, `once: true`); `'above-fold'` waits for splash completion. */
  mode?: 'self' | 'above-fold';
  /** Custom ScrollTrigger start threshold when `mode="self"`. */
  start?: string;
  /** Optional entrance delay in seconds. */
  delay?: number;
  /** Stagger delay between visual lines in seconds. */
  lineStagger?: number;
}

/**
 * Shared editorial body/intro reveal component.
 * Wraps each word in an `overflow: clip` mask, groups tokens dynamically by
 * visual line (`getBoundingClientRect().top` within 4px), slides each line up
 * over `0.62s` (`power3.out`) with a `0.09s` line stagger, and keeps the full
 * plain text in an `.sr-only` span for screen readers.
 */
export function MaskedWords({
  text,
  as: Tag = 'p',
  className,
  mode = 'self',
  start = MOTION_TRIGGERS.sectionStart,
  delay = 0,
  lineStagger = MOTION_PRESETS.words.lineStagger,
}: MaskedWordsProps) {
  const rootRef = useRef<HTMLElement | null>(null);
  const words = text.split(/\s+/).filter(Boolean);

  useGSAP(
    () => {
      const el = rootRef.current;
      if (!el) return;

      const media = gsap.matchMedia();

      media.add('(prefers-reduced-motion: no-preference)', () => {
        const tokens = Array.from(el.querySelectorAll<HTMLElement>('.fh-word-mask'));
        const inners = Array.from(el.querySelectorAll<HTMLElement>('.fh-word-inner'));
        if (tokens.length === 0 || inners.length === 0) return;

        let done = false;
        let activeTimeline: gsap.core.Timeline | null = null;
        let trigger: ScrollTrigger | null = null;

        gsap.set(inners, {
          yPercent: MOTION_PRESETS.words.yPercent,
          willChange: 'transform',
        });

        const completeImmediately = () => {
          if (done) return;
          done = true;
          trigger?.kill();
          trigger = null;
          if (activeTimeline) {
            activeTimeline.progress(1);
          } else {
            gsap.set(inners, { yPercent: 0 });
          }
          el.dataset.revealDone = 'true';
          gsap.set(inners, { clearProps: CLEAR_PROPS });
        };

        const playReveal = () => {
          if (done || activeTimeline) return;
          trigger?.kill();
          trigger = null;

          const lineGroups = groupTokensByLine(tokens, MOTION_PRESETS.words.lineTolerancePx);
          const tl = gsap.timeline({
            delay,
            onComplete: () => {
              done = true;
              el.dataset.revealDone = 'true';
              gsap.set(inners, { clearProps: CLEAR_PROPS });
            },
          });

          if (lineGroups.length === 0) {
            tl.to(inners, {
              yPercent: 0,
              duration: MOTION_PRESETS.words.duration,
              ease: MOTION_EASE,
            });
          } else {
            lineGroups.forEach((lineTokens, lineIndex) => {
              const lineInners = lineTokens
                .map((token) => token.firstElementChild as HTMLElement | null)
                .filter((node): node is HTMLElement => node !== null);
              if (lineInners.length === 0) return;

              tl.to(
                lineInners,
                {
                  yPercent: 0,
                  duration: MOTION_PRESETS.words.duration,
                  ease: MOTION_EASE,
                },
                lineIndex * lineStagger
              );
            });
          }

          activeTimeline = tl;
        };

        const entry: PendingRevealEntry = {
          element: el,
          reveal: completeImmediately,
          isDone: () => done,
        };

        const cleanupFocus = bindFocusReveal(document, [entry]);
        let cleanupSplash = () => {};
        let cleanupBottom = () => {};

        if (mode === 'above-fold') {
          cleanupSplash = waitForSplashComplete(() => {
            playReveal();
          });
        } else {
          trigger = ScrollTrigger.create({
            trigger: el,
            start,
            once: MOTION_TRIGGERS.once,
            onEnter: playReveal,
          });
          cleanupBottom = createBottomEdgeFallback([
            {
              element: el,
              reveal: playReveal,
              isDone: () => done || activeTimeline !== null,
            },
          ]);
        }

        return () => {
          cleanupSplash();
          cleanupBottom();
          cleanupFocus();
          trigger?.kill();
          activeTimeline?.kill();
          gsap.set(inners, { clearProps: CLEAR_PROPS });
        };
      });

      return () => {
        media.revert();
      };
    },
    { scope: rootRef, dependencies: [text, mode, start, delay, lineStagger] }
  );

  return (
    <Tag ref={rootRef as never} className={className} data-masked-words-component="">
      <span className="sr-only">{text}</span>
      <span aria-hidden="true" className="fh-words-visual">
        {words.map((word, index) => (
          <Fragment key={`${word}-${index}`}>
            {index > 0 ? ' ' : null}
            <span className="fh-word-mask">
              <span className="fh-word-inner">{word}</span>
            </span>
          </Fragment>
        ))}
      </span>
    </Tag>
  );
}

export default MaskedWords;
