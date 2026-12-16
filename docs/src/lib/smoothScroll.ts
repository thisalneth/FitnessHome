import Lenis from 'lenis';
import 'lenis/dist/lenis.css';
import gsap from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';

gsap.registerPlugin(ScrollTrigger);

declare global {
  interface Window {
    __fhLenis?: Lenis;
  }
}

const REDUCED_MOTION_QUERY = '(prefers-reduced-motion: reduce)';

let initialized = false;
let lenisInstance: Lenis | null = null;
let tickerCallback: ((time: number) => void) | null = null;
let stateObserver: MutationObserver | null = null;

function isScrollLocked(): boolean {
  const html = document.documentElement;
  if (html.hasAttribute('data-page-load')) return true;
  if (html.style.overflow === 'hidden' || html.style.overflowY === 'hidden') return true;
  return Boolean(document.querySelector('.fh-nav[data-menu-active="true"]'));
}

function syncLockState() {
  if (!lenisInstance) return;
  if (isScrollLocked()) {
    lenisInstance.stop();
  } else {
    lenisInstance.start();
  }
}

function destroySmoothScroll() {
  stateObserver?.disconnect();
  stateObserver = null;

  if (tickerCallback) {
    gsap.ticker.remove(tickerCallback);
    tickerCallback = null;
  }

  if (lenisInstance) {
    lenisInstance.destroy();
    lenisInstance = null;
  }

  if (window.__fhLenis) {
    delete window.__fhLenis;
  }
}

function mountSmoothScroll() {
  if (lenisInstance || window.matchMedia(REDUCED_MOTION_QUERY).matches) {
    return;
  }

  const lenis = new Lenis({
    smoothWheel: true,
    lerp: 0.085,
    wheelMultiplier: 0.95,
    anchors: true,
    allowNestedScroll: true,
    respectReducedMotion: true,
    stopInertiaOnNavigate: true,
    prevent: (node) =>
      node.tagName === 'DIALOG' ||
      node.hasAttribute('data-menu-scroll') ||
      node.hasAttribute('data-lenis-prevent'),
  });

  lenisInstance = lenis;
  window.__fhLenis = lenis;

  lenis.on('scroll', ScrollTrigger.update);

  tickerCallback = (time: number) => {
    lenis.raf(time * 1000);
  };
  gsap.ticker.add(tickerCallback);
  gsap.ticker.lagSmoothing(0);

  // Respect splash screen and modal/menu scroll locks without overwriting inline overflow.
  stateObserver = new MutationObserver(syncLockState);
  stateObserver.observe(document.documentElement, {
    attributes: true,
    attributeFilter: ['data-page-load', 'style'],
  });
  document.querySelectorAll('.fh-nav').forEach((nav) => {
    stateObserver?.observe(nav, {
      attributes: true,
      attributeFilter: ['data-menu-active'],
    });
  });

  window.addEventListener('fh:splash-complete', syncLockState, { once: true });
  syncLockState();
}

/**
 * Initializes seamless inertial smooth scrolling via Lenis on both the landing
 * page and Starlight docs pages, synchronized with GSAP ScrollTrigger and
 * respecting prefers-reduced-motion.
 */
export function initSmoothScroll() {
  if (initialized || typeof window === 'undefined') return;
  initialized = true;

  const media = window.matchMedia(REDUCED_MOTION_QUERY);
  const handleMotionChange = () => {
    if (media.matches) {
      destroySmoothScroll();
    } else {
      mountSmoothScroll();
    }
  };

  handleMotionChange();
  media.addEventListener('change', handleMotionChange);
}
