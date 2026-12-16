'use client';

import gsap from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { useGSAP } from '@gsap/react';
import {
  CLEAR_PROPS,
  MOTION_TRIGGERS,
  addRevealToTimeline,
  bindFocusReveal,
  createBottomEdgeFallback,
  markElementsRevealed,
  primeRevealElement,
  waitForSplashComplete,
  type MaskedWordSplit,
  type PendingRevealEntry,
  type RevealKind,
} from '../lib/motion';

gsap.registerPlugin(useGSAP, ScrollTrigger);

export interface ScrollRevealControllerProps {
  /** Optional CSS selector scoping which content subtree to animate. */
  scopeSelector?: string;
  /**
   * `'editorial'` (default) orchestrates above-fold groups, sections, batched rows,
   * and standalone reveals. `'docs'` applies calm reveals to Starlight headings,
   * dividers, and `<ScreenshotFigure>` media without masking dense technical prose.
   */
  mode?: 'editorial' | 'docs';
}

const VALID_KINDS = new Set<RevealKind>([
  'heading',
  'title',
  'words',
  'meta-top',
  'meta-bottom',
  'cta',
  'divider',
  'media',
]);

function getRevealKind(el: HTMLElement): RevealKind | null {
  const raw = el.dataset.reveal as RevealKind | undefined;
  return raw && VALID_KINDS.has(raw) ? raw : null;
}

/**
 * Editorial rhythm offset (in seconds) within a section/group entrance.
 */
function getGroupElementPosition(kind: RevealKind, counters: Map<RevealKind, number>): number {
  const index = counters.get(kind) ?? 0;
  counters.set(kind, index + 1);

  switch (kind) {
    case 'divider':
      return 0 + index * 0.06;
    case 'meta-top':
      return 0.02 + index * 0.05;
    case 'heading':
      return 0.06 + index * 0.07;
    case 'title':
      return 0.08 + index * 0.05;
    case 'words':
      return 0.16 + index * 0.08;
    case 'media':
      return 0.12 + index * 0.08;
    case 'meta-bottom':
      return 0.22 + index * 0.06;
    case 'cta':
      return 0.28 + index * 0.06;
  }
}

/**
 * Headless React island that mounts the shared editorial scroll-driven reveal
 * system inside `useGSAP` + `gsap.matchMedia()`.
 */
export function ScrollRevealController({
  scopeSelector,
  mode = 'editorial',
}: ScrollRevealControllerProps) {
  useGSAP(() => {
    const scopeEl = scopeSelector
      ? document.querySelector<HTMLElement>(scopeSelector)
      : document.body;

    // Clear the pre-hydration FOUC guard flag once JS takes ownership (or if no scope exists).
    const releaseFoucFlag = () => {
      document.documentElement.removeAttribute('data-fh-motion');
    };

    if (!scopeEl) {
      releaseFoucFlag();
      return;
    }

    const media = gsap.matchMedia();

    media.add('(prefers-reduced-motion: no-preference)', () => {
      const wordSplits = new Map<HTMLElement, MaskedWordSplit>();
      const pendingEntries: PendingRevealEntry[] = [];
      const focusEntries: PendingRevealEntry[] = [];
      const activeTimelines = new Set<gsap.core.Timeline>();
      const triggers: ScrollTrigger[] = [];
      const cleanups: Array<() => void> = [];

      // If in Starlight docs mode, annotate headings and dividers without modifying markdown files.
      const autoAnnotated: HTMLElement[] = [];
      if (mode === 'docs') {
        scopeEl.querySelectorAll<HTMLElement>('h2').forEach((h2) => {
          if (!h2.dataset.reveal) {
            h2.dataset.reveal = 'heading';
            autoAnnotated.push(h2);
          }
        });
        scopeEl.querySelectorAll<HTMLElement>('hr').forEach((hr) => {
          if (!hr.dataset.reveal) {
            hr.dataset.reveal = 'divider';
            autoAnnotated.push(hr);
          }
        });
      }

      const ownedByGroupOrRow = new Set<HTMLElement>();

      const buildAndRegisterTimeline = (
        container: HTMLElement,
        items: HTMLElement[],
        start: string,
        isAboveFold: boolean,
        staggerOffset = 0
      ) => {
        if (items.length === 0) return;

        for (const item of items) {
          const kind = getRevealKind(item);
          if (kind) {
            primeRevealElement(item, kind, wordSplits);
          }
        }

        let started = false;
        let done = false;
        let timeline: gsap.core.Timeline | null = null;
        let trigger: ScrollTrigger | null = null;

        const finishAllImmediately = () => {
          if (done) return;
          done = true;
          started = true;
          trigger?.kill();
          trigger = null;

          if (timeline) {
            timeline.progress(1);
          } else {
            for (const item of items) {
              const kind = getRevealKind(item);
              if (kind === 'words') {
                const split = wordSplits.get(item);
                if (split) {
                  gsap.set(split.inners, { yPercent: 0, clearProps: CLEAR_PROPS });
                }
              } else if (kind === 'media') {
                const inner = item.querySelector<HTMLElement>('[data-reveal-media-inner]');
                if (inner) {
                  gsap.set(inner, { scale: 1, clearProps: CLEAR_PROPS });
                }
              }
              markElementsRevealed([item]);
            }
          }
        };

        const play = (delayOverride = staggerOffset) => {
          if (started || done) return;
          started = true;
          trigger?.kill();
          trigger = null;

          // Build timeline at play time so masked-word line grouping reflects final fonts/layout.
          const counters = new Map<RevealKind, number>();
          const tl = gsap.timeline({
            delay: delayOverride,
            onComplete: () => {
              done = true;
              activeTimelines.delete(tl);
              markElementsRevealed(items);
            },
          });

          for (const item of items) {
            const kind = getRevealKind(item);
            if (!kind) continue;
            const pos = getGroupElementPosition(kind, counters);
            addRevealToTimeline(tl, item, kind, pos, wordSplits);
          }

          timeline = tl;
          activeTimelines.add(tl);
        };

        if (isAboveFold) {
          const cancelSplash = waitForSplashComplete(() => {
            play(0);
          });
          cleanups.push(cancelSplash);
        } else if (start !== 'batch') {
          trigger = ScrollTrigger.create({
            trigger: container,
            start,
            once: MOTION_TRIGGERS.once,
            onEnter: () => play(0),
          });
          triggers.push(trigger);
        }

        const bottomEntry: PendingRevealEntry = {
          element: container,
          reveal: () => play(0),
          isDone: () => started || done,
        };
        pendingEntries.push(bottomEntry);

        const focusEntry: PendingRevealEntry = {
          element: container,
          reveal: finishAllImmediately,
          isDone: () => done,
        };
        focusEntries.push(focusEntry);

        return { play, finishAllImmediately, isStarted: () => started || done };
      };

      // 1. Above-the-fold groups (gated on splash completion when splash exists)
      scopeEl.querySelectorAll<HTMLElement>('[data-reveal-group="above-fold"]').forEach((group) => {
        const items = Array.from(group.querySelectorAll<HTMLElement>('[data-reveal]'));
        items.forEach((el) => ownedByGroupOrRow.add(el));
        buildAndRegisterTimeline(group, items, 'above-fold', true);
      });

      // 2. Batched rows (e.g. QuickStartCommands step rows) at `top 88%`, `once: true`
      const rowControllers = new Map<
        HTMLElement,
        ReturnType<typeof buildAndRegisterTimeline>
      >();
      const rowElements = Array.from(scopeEl.querySelectorAll<HTMLElement>('[data-reveal-row]'));
      rowElements.forEach((row) => {
        const items = Array.from(row.querySelectorAll<HTMLElement>('[data-reveal]'));
        items.forEach((el) => ownedByGroupOrRow.add(el));
        const ctrl = buildAndRegisterTimeline(row, items, 'batch', false);
        rowControllers.set(row, ctrl);
      });

      if (rowElements.length > 0) {
        const batchTriggers = ScrollTrigger.batch(rowElements, {
          start: MOTION_TRIGGERS.rowStart,
          once: MOTION_TRIGGERS.once,
          onEnter: (batch) => {
            batch.forEach((node, index) => {
              const ctrl = rowControllers.get(node as HTMLElement);
              if (ctrl && !ctrl.isStarted()) {
                ctrl.play(index * 0.08);
              }
            });
          },
        });
        triggers.push(...batchTriggers);
      }

      // 3. Section groups at `top 85%`, `once: true`
      scopeEl.querySelectorAll<HTMLElement>('[data-reveal-group="section"]').forEach((section) => {
        const items = Array.from(section.querySelectorAll<HTMLElement>('[data-reveal]')).filter(
          (el) => !ownedByGroupOrRow.has(el)
        );
        items.forEach((el) => ownedByGroupOrRow.add(el));
        buildAndRegisterTimeline(section, items, MOTION_TRIGGERS.sectionStart, false);
      });

      // 4. Standalone reveal elements (e.g. Starlight `<ScreenshotFigure>`, `<h2>`, `<hr>`)
      scopeEl.querySelectorAll<HTMLElement>('[data-reveal]').forEach((el) => {
        if (ownedByGroupOrRow.has(el)) return;
        if (el.closest('[data-reveal-group], [data-reveal-row]')) return;
        if (el.dataset.revealDone === 'true') return;

        // Avoid double-animating a `figcaption` inside a `<figure data-reveal="media">`
        const parentMedia = el.parentElement?.closest<HTMLElement>('[data-reveal="media"]');
        if (parentMedia && parentMedia !== el && scopeEl.contains(parentMedia)) {
          return;
        }

        const kind = getRevealKind(el);
        if (!kind) return;

        const items = [el];
        if (kind === 'media') {
          const caption = el.querySelector<HTMLElement>('[data-reveal="meta-bottom"]');
          if (caption) {
            items.push(caption);
            ownedByGroupOrRow.add(caption);
          }
        }

        buildAndRegisterTimeline(el, items, MOTION_TRIGGERS.sectionStart, false);
      });

      // Safe to clear FOUC guard attribute now that GSAP holds initial inline states.
      releaseFoucFlag();

      const cleanupBottom = createBottomEdgeFallback(pendingEntries);
      const cleanupFocus = bindFocusReveal(document, focusEntries);
      cleanups.push(cleanupBottom, cleanupFocus);

      const handleFontsReady = () => {
        ScrollTrigger.refresh();
      };
      if (document.fonts && typeof document.fonts.ready?.then === 'function') {
        document.fonts.ready.then(handleFontsReady).catch(() => {});
      }

      const handleSplashRefresh = () => {
        ScrollTrigger.refresh();
      };
      window.addEventListener('fh:splash-complete', handleSplashRefresh, { once: true });
      cleanups.push(() => {
        window.removeEventListener('fh:splash-complete', handleSplashRefresh);
      });

      ScrollTrigger.refresh();

      return () => {
        for (const fn of cleanups) fn();
        for (const trigger of triggers) trigger.kill();
        for (const tl of activeTimelines) tl.kill();
        wordSplits.forEach((split) => split.restore());
        wordSplits.clear();
        for (const el of autoAnnotated) {
          delete el.dataset.reveal;
          delete el.dataset.revealDone;
          gsap.set(el, { clearProps: CLEAR_PROPS });
        }
      };
    });

    media.add('(prefers-reduced-motion: reduce)', () => {
      releaseFoucFlag();
      scopeEl.querySelectorAll<HTMLElement>('[data-reveal]').forEach((el) => {
        el.dataset.revealDone = 'true';
        gsap.set(el, { clearProps: CLEAR_PROPS });
      });
    });

    return () => {
      media.revert();
    };
  }, [scopeSelector, mode]);

  return null;
}

export default ScrollRevealController;
