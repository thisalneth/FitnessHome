import gsap from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { getLandingLoader } from './landingLoader';

gsap.registerPlugin(ScrollTrigger);

/**
 * Shared GPU-composited motion presets for calm editorial scroll-driven reveals.
 * Avoids bounce eases and heavy curtain wipes; clears inline props on completion.
 */
export const MOTION_EASE = 'power3.out' as const;

export const CLEAR_PROPS = 'transform,opacity,transformOrigin,willChange' as const;

export const MOTION_TRIGGERS = {
  sectionStart: 'top 85%',
  rowStart: 'top 88%',
  once: true,
} as const;

export const MOTION_PRESETS = {
  heading: {
    opacity: 0,
    scale: 0.92,
    x: -22,
    y: -16,
    transformOrigin: 'top left',
    duration: 0.72,
    ease: MOTION_EASE,
  },
  title: {
    opacity: 0,
    scale: 0.88,
    x: -18,
    y: -14,
    transformOrigin: 'top left',
    duration: 0.68,
    ease: MOTION_EASE,
  },
  words: {
    yPercent: 105,
    duration: 0.62,
    lineStagger: 0.09,
    ease: MOTION_EASE,
    lineTolerancePx: 4,
  },
  metaTop: {
    opacity: 0,
    x: -10,
    y: -6,
    transformOrigin: 'top left',
    duration: 0.5,
    ease: MOTION_EASE,
  },
  metaBottom: {
    opacity: 0,
    x: -14,
    y: 12,
    transformOrigin: 'bottom left',
    duration: 0.6,
    ease: MOTION_EASE,
  },
  cta: {
    opacity: 0,
    x: 20,
    y: 16,
    transformOrigin: 'bottom right',
    duration: 0.58,
    ease: MOTION_EASE,
  },
  divider: {
    scaleX: 0,
    transformOrigin: 'left center',
    duration: 0.62,
    ease: MOTION_EASE,
  },
  mediaFrame: {
    opacity: 0,
    y: 18,
    scale: 0.985,
    transformOrigin: 'center center',
    duration: 0.85,
    ease: MOTION_EASE,
  },
  mediaInner: {
    scale: 1.04,
    transformOrigin: 'center center',
    duration: 0.95,
    ease: MOTION_EASE,
  },
} as const;

export type RevealKind =
  | 'heading'
  | 'title'
  | 'words'
  | 'meta-top'
  | 'meta-bottom'
  | 'cta'
  | 'divider'
  | 'media';

/**
 * Dynamically groups word-mask wrapper elements by visual line using
 * `getBoundingClientRect().top` within a tolerance (default 4px).
 */
export function groupTokensByLine(
  tokens: readonly HTMLElement[],
  tolerancePx: number = MOTION_PRESETS.words.lineTolerancePx
): HTMLElement[][] {
  const lines: HTMLElement[][] = [];
  let currentLine: HTMLElement[] = [];
  let currentTop: number | null = null;

  for (const token of tokens) {
    const rect = token.getBoundingClientRect();
    if (rect.width === 0 && rect.height === 0) {
      continue;
    }

    if (currentTop === null || Math.abs(rect.top - currentTop) <= tolerancePx) {
      if (currentTop === null) {
        currentTop = rect.top;
      }
      currentLine.push(token);
    } else {
      if (currentLine.length > 0) {
        lines.push(currentLine);
      }
      currentLine = [token];
      currentTop = rect.top;
    }
  }

  if (currentLine.length > 0) {
    lines.push(currentLine);
  }

  return lines;
}

export interface MaskedWordSplit {
  tokens: HTMLElement[];
  inners: HTMLElement[];
  restore: () => void;
}

/**
 * Splits an element's text nodes and inline child elements (such as `<code>`,
 * `<a>`, `<strong>`) into per-word `overflow: clip` masks while preserving the
 * full plain text in an `.sr-only` span for screen readers.
 *
 * Returns a `restore()` function for clean React/GSAP unmount teardown.
 */
export function splitElementIntoMaskedWords(el: HTMLElement): MaskedWordSplit {
  const originalNodes = Array.from(el.childNodes).map((node) => node.cloneNode(true));
  const plainText = (el.textContent ?? '').replace(/\s+/g, ' ').trim();

  const sourceNodes = Array.from(el.childNodes);
  el.textContent = '';

  const srOnly = document.createElement('span');
  srOnly.className = 'sr-only';
  srOnly.textContent = plainText;

  const visualWrapper = document.createElement('span');
  visualWrapper.setAttribute('aria-hidden', 'true');
  visualWrapper.className = 'fh-words-visual';

  const tokens: HTMLElement[] = [];
  const inners: HTMLElement[] = [];

  const createMaskedToken = (content: Node) => {
    const mask = document.createElement('span');
    mask.className = 'fh-word-mask';

    const inner = document.createElement('span');
    inner.className = 'fh-word-inner';
    inner.appendChild(content);

    mask.appendChild(inner);
    visualWrapper.appendChild(mask);
    tokens.push(mask);
    inners.push(inner);
  };

  for (const node of sourceNodes) {
    if (node.nodeType === Node.TEXT_NODE) {
      const text = node.textContent ?? '';
      const parts = text.split(/(\s+)/);
      for (const part of parts) {
        if (!part) continue;
        if (/^\s+$/.test(part)) {
          visualWrapper.appendChild(document.createTextNode(' '));
        } else {
          createMaskedToken(document.createTextNode(part));
        }
      }
    } else if (node.nodeType === Node.ELEMENT_NODE) {
      // Keep inline elements (e.g. `<code>...</code>`, `<a>...</a>`) intact inside a single mask.
      createMaskedToken(node.cloneNode(true));
    }
  }

  el.appendChild(srOnly);
  el.appendChild(visualWrapper);
  el.dataset.wordsSplit = 'true';

  const restore = () => {
    if (!el.dataset.wordsSplit) return;
    el.textContent = '';
    for (const original of originalNodes) {
      el.appendChild(original);
    }
    delete el.dataset.wordsSplit;
  };

  return { tokens, inners, restore };
}

/**
 * Waits for the landing splash screen to finish removing itself before
 * triggering above-the-fold entrances. Fires immediately on pages without a splash.
 */
export function waitForSplashComplete(callback: () => void): () => void {
  if (typeof window === 'undefined') {
    return () => {};
  }

  const splashEl = document.getElementById('fh-splash');
  const isLoading = document.documentElement.hasAttribute('data-page-load');

  if (!splashEl && !isLoading) {
    callback();
    return () => {};
  }

  let fired = false;
  const runOnce = () => {
    if (fired) return;
    fired = true;
    callback();
  };

  const loader = getLandingLoader();
  const unsubscribe = loader.onComplete(runOnce);

  const onEvent = () => runOnce();
  window.addEventListener('fh:splash-complete', onEvent, { once: true });

  return () => {
    fired = true;
    unsubscribe();
    window.removeEventListener('fh:splash-complete', onEvent);
  };
}

export interface PendingRevealEntry {
  element: HTMLElement;
  reveal: () => void;
  isDone: () => boolean;
}

/**
 * Creates a bottom-edge fallback listener so triggers near the end of short
 * pages (or tall desktop viewports) always play when scrolled to the bottom.
 */
export function createBottomEdgeFallback(entries: readonly PendingRevealEntry[]): () => void {
  let rafId: number | null = null;

  const checkBottomEdge = () => {
    rafId = null;
    const maxScroll = document.documentElement.scrollHeight - window.innerHeight;
    const atBottom = maxScroll <= 8 || window.scrollY >= maxScroll - 8;
    if (!atBottom) return;

    const viewportHeight = window.innerHeight;
    for (const entry of entries) {
      if (entry.isDone()) continue;
      const rect = entry.element.getBoundingClientRect();
      if (rect.top < viewportHeight + 4) {
        entry.reveal();
      }
    }
  };

  const schedule = () => {
    if (rafId === null) {
      rafId = window.requestAnimationFrame(checkBottomEdge);
    }
  };

  window.addEventListener('scroll', schedule, { passive: true });
  window.addEventListener('resize', schedule, { passive: true });
  window.addEventListener('fh:splash-complete', schedule, { once: true });
  ScrollTrigger.addEventListener('refresh', schedule);

  return () => {
    if (rafId !== null) {
      window.cancelAnimationFrame(rafId);
      rafId = null;
    }
    window.removeEventListener('scroll', schedule);
    window.removeEventListener('resize', schedule);
    window.removeEventListener('fh:splash-complete', schedule);
    ScrollTrigger.removeEventListener('refresh', schedule);
  };
}

/**
 * Reveals any hidden/unplayed reveal element immediately when keyboard focus
 * lands inside it, preventing Tab navigation from landing on invisible content.
 */
export function bindFocusReveal(
  root: Document | HTMLElement,
  entries: readonly PendingRevealEntry[]
): () => void {
  const handleFocusIn = (event: Event) => {
    const target = event.target as HTMLElement | null;
    if (!target) return;

    for (const entry of entries) {
      if (entry.isDone()) continue;
      if (entry.element === target || entry.element.contains(target)) {
        entry.reveal();
      }
    }
  };

  root.addEventListener('focusin', handleFocusIn, true);
  return () => {
    root.removeEventListener('focusin', handleFocusIn, true);
  };
}

/**
 * Marks a list of elements as revealed and clears GPU-only inline props
 * so CSS hover/focus styles continue working normally.
 */
export function markElementsRevealed(elements: readonly HTMLElement[]) {
  for (const el of elements) {
    el.dataset.revealDone = 'true';
    gsap.set(el, { clearProps: CLEAR_PROPS });
  }
}

/**
 * Returns the visual line stagger offset for masked-word inner spans.
 */
export function buildMaskedLineTimeline(
  container: HTMLElement,
  split: MaskedWordSplit,
  options?: {
    duration?: number;
    lineStagger?: number;
    tolerancePx?: number;
    onComplete?: () => void;
  }
): gsap.core.Timeline {
  const duration = options?.duration ?? MOTION_PRESETS.words.duration;
  const lineStagger = options?.lineStagger ?? MOTION_PRESETS.words.lineStagger;
  const tolerancePx = options?.tolerancePx ?? MOTION_PRESETS.words.lineTolerancePx;

  const tl = gsap.timeline({
    paused: true,
    onComplete: () => {
      container.dataset.revealDone = 'true';
      gsap.set(split.inners, { clearProps: CLEAR_PROPS });
      options?.onComplete?.();
    },
  });

  const lineGroups = groupTokensByLine(split.tokens, tolerancePx);
  if (lineGroups.length === 0) {
    tl.to(split.inners, {
      yPercent: 0,
      duration,
      ease: MOTION_EASE,
    });
    return tl;
  }

  lineGroups.forEach((lineTokens, lineIndex) => {
    const lineInners = lineTokens
      .map((token) => token.firstElementChild as HTMLElement | null)
      .filter((node): node is HTMLElement => node !== null);
    if (lineInners.length === 0) return;

    tl.to(
      lineInners,
      {
        yPercent: 0,
        duration,
        ease: MOTION_EASE,
      },
      lineIndex * lineStagger
    );
  });

  return tl;
}

/**
 * Applies the initial hidden state for a single reveal element based on its kind.
 */
export function primeRevealElement(
  el: HTMLElement,
  kind: RevealKind,
  wordSplits: Map<HTMLElement, MaskedWordSplit>
) {
  switch (kind) {
    case 'heading':
      gsap.set(el, {
        opacity: MOTION_PRESETS.heading.opacity,
        scale: MOTION_PRESETS.heading.scale,
        x: MOTION_PRESETS.heading.x,
        y: MOTION_PRESETS.heading.y,
        transformOrigin: MOTION_PRESETS.heading.transformOrigin,
        willChange: 'transform, opacity',
      });
      break;
    case 'title':
      gsap.set(el, {
        opacity: MOTION_PRESETS.title.opacity,
        scale: MOTION_PRESETS.title.scale,
        x: MOTION_PRESETS.title.x,
        y: MOTION_PRESETS.title.y,
        transformOrigin: MOTION_PRESETS.title.transformOrigin,
        willChange: 'transform, opacity',
      });
      break;
    case 'words': {
      const split = wordSplits.get(el) ?? splitElementIntoMaskedWords(el);
      wordSplits.set(el, split);
      gsap.set(split.inners, {
        yPercent: MOTION_PRESETS.words.yPercent,
        willChange: 'transform',
      });
      break;
    }
    case 'meta-top':
      gsap.set(el, {
        opacity: MOTION_PRESETS.metaTop.opacity,
        x: MOTION_PRESETS.metaTop.x,
        y: MOTION_PRESETS.metaTop.y,
        transformOrigin: MOTION_PRESETS.metaTop.transformOrigin,
        willChange: 'transform, opacity',
      });
      break;
    case 'meta-bottom':
      gsap.set(el, {
        opacity: MOTION_PRESETS.metaBottom.opacity,
        x: MOTION_PRESETS.metaBottom.x,
        y: MOTION_PRESETS.metaBottom.y,
        transformOrigin: MOTION_PRESETS.metaBottom.transformOrigin,
        willChange: 'transform, opacity',
      });
      break;
    case 'cta':
      gsap.set(el, {
        opacity: MOTION_PRESETS.cta.opacity,
        x: MOTION_PRESETS.cta.x,
        y: MOTION_PRESETS.cta.y,
        transformOrigin: MOTION_PRESETS.cta.transformOrigin,
        willChange: 'transform, opacity',
      });
      break;
    case 'divider':
      gsap.set(el, {
        scaleX: MOTION_PRESETS.divider.scaleX,
        transformOrigin: MOTION_PRESETS.divider.transformOrigin,
        willChange: 'transform',
      });
      break;
    case 'media': {
      gsap.set(el, {
        opacity: MOTION_PRESETS.mediaFrame.opacity,
        y: MOTION_PRESETS.mediaFrame.y,
        scale: MOTION_PRESETS.mediaFrame.scale,
        transformOrigin: MOTION_PRESETS.mediaFrame.transformOrigin,
        willChange: 'transform, opacity',
      });
      const inner = el.querySelector<HTMLElement>('[data-reveal-media-inner]');
      if (inner) {
        gsap.set(inner, {
          scale: MOTION_PRESETS.mediaInner.scale,
          transformOrigin: MOTION_PRESETS.mediaInner.transformOrigin,
          willChange: 'transform',
        });
      }
      break;
    }
  }
}

/**
 * Adds a reveal tween for `el` onto `timeline` at `position`.
 */
export function addRevealToTimeline(
  timeline: gsap.core.Timeline,
  el: HTMLElement,
  kind: RevealKind,
  position: number,
  wordSplits: Map<HTMLElement, MaskedWordSplit>
) {
  switch (kind) {
    case 'heading':
      timeline.to(
        el,
        {
          opacity: 1,
          scale: 1,
          x: 0,
          y: 0,
          duration: MOTION_PRESETS.heading.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed([el]),
        },
        position
      );
      break;
    case 'title':
      timeline.to(
        el,
        {
          opacity: 1,
          scale: 1,
          x: 0,
          y: 0,
          duration: MOTION_PRESETS.title.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed([el]),
        },
        position
      );
      break;
    case 'words': {
      const split = wordSplits.get(el);
      if (!split) break;
      const lineTl = buildMaskedLineTimeline(el, split);
      lineTl.paused(false);
      timeline.add(lineTl, position);
      break;
    }
    case 'meta-top':
      timeline.to(
        el,
        {
          opacity: 1,
          x: 0,
          y: 0,
          duration: MOTION_PRESETS.metaTop.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed([el]),
        },
        position
      );
      break;
    case 'meta-bottom':
      timeline.to(
        el,
        {
          opacity: 1,
          x: 0,
          y: 0,
          duration: MOTION_PRESETS.metaBottom.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed([el]),
        },
        position
      );
      break;
    case 'cta':
      timeline.to(
        el,
        {
          opacity: 1,
          x: 0,
          y: 0,
          duration: MOTION_PRESETS.cta.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed([el]),
        },
        position
      );
      break;
    case 'divider':
      timeline.to(
        el,
        {
          scaleX: 1,
          duration: MOTION_PRESETS.divider.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed([el]),
        },
        position
      );
      break;
    case 'media': {
      const inner = el.querySelector<HTMLElement>('[data-reveal-media-inner]');
      timeline.to(
        el,
        {
          opacity: 1,
          y: 0,
          scale: 1,
          duration: MOTION_PRESETS.mediaFrame.duration,
          ease: MOTION_EASE,
          onComplete: () => markElementsRevealed(inner ? [el, inner] : [el]),
        },
        position
      );
      if (inner) {
        timeline.to(
          inner,
          {
            scale: 1,
            duration: MOTION_PRESETS.mediaInner.duration,
            ease: MOTION_EASE,
          },
          position
        );
      }
      break;
    }
  }
}
