export type LandingStage = 'dom' | 'fonts' | 'ui' | 'model' | 'gpu';

export interface LandingLoaderSnapshot {
  progress: number;
  allReady: boolean;
  revealed: boolean;
  completed: boolean;
}

type ProgressListener = (snapshot: LandingLoaderSnapshot) => void;
type VoidListener = () => void;

export interface LandingLoaderController {
  reportStage(stage: LandingStage, value: number): void;
  getSnapshot(): LandingLoaderSnapshot;
  subscribe(listener: ProgressListener): () => void;
  onReveal(listener: VoidListener): () => void;
  onComplete(listener: VoidListener): () => void;
  markRevealed(): void;
  markCompleted(): void;
  forceReady(): void;
}

const STAGE_WEIGHTS: Record<LandingStage, number> = {
  dom: 0.15,
  fonts: 0.15,
  ui: 0.1,
  model: 0.45,
  gpu: 0.15,
};

const HARD_TIMEOUT_MS = 10000;

declare global {
  interface Window {
    __fhLandingLoader?: LandingLoaderController;
  }
}

function clamp01(value: number): number {
  return value < 0 ? 0 : value > 1 ? 1 : value;
}

function createLandingLoader(): LandingLoaderController {
  const stages: Record<LandingStage, number> = {
    dom: 0,
    fonts: 0,
    ui: 0,
    model: 0,
    gpu: 0,
  };

  const progressListeners = new Set<ProgressListener>();
  const revealListeners = new Set<VoidListener>();
  const completeListeners = new Set<VoidListener>();

  let highestProgress = 0;
  let revealed = false;
  let completed = false;
  let timeoutId: number | null = null;

  const computeSnapshot = (): LandingLoaderSnapshot => {
    let weighted = 0;
    let allReady = true;

    (Object.keys(STAGE_WEIGHTS) as LandingStage[]).forEach((key) => {
      weighted += stages[key] * STAGE_WEIGHTS[key];
      if (stages[key] < 1) {
        allReady = false;
      }
    });

    highestProgress = Math.max(highestProgress, allReady ? 1 : clamp01(weighted));
    return {
      progress: highestProgress,
      allReady,
      revealed,
      completed,
    };
  };

  const notifyProgress = () => {
    const snapshot = computeSnapshot();
    if (snapshot.allReady && timeoutId !== null) {
      window.clearTimeout(timeoutId);
      timeoutId = null;
    }
    progressListeners.forEach((listener) => listener(snapshot));
  };

  const controller: LandingLoaderController = {
    reportStage(stage, value) {
      const next = clamp01(value);
      if (next <= stages[stage]) return;
      stages[stage] = next;
      notifyProgress();
    },

    getSnapshot() {
      return computeSnapshot();
    },

    subscribe(listener) {
      progressListeners.add(listener);
      listener(computeSnapshot());
      return () => progressListeners.delete(listener);
    },

    onReveal(listener) {
      if (revealed) {
        listener();
        return () => {};
      }
      revealListeners.add(listener);
      return () => revealListeners.delete(listener);
    },

    onComplete(listener) {
      if (completed) {
        listener();
        return () => {};
      }
      completeListeners.add(listener);
      return () => completeListeners.delete(listener);
    },

    markRevealed() {
      if (revealed) return;
      revealed = true;
      revealListeners.forEach((listener) => listener());
      revealListeners.clear();
      notifyProgress();
    },

    markCompleted() {
      if (completed) return;
      completed = true;
      completeListeners.forEach((listener) => listener());
      completeListeners.clear();
      notifyProgress();
    },

    forceReady() {
      (Object.keys(STAGE_WEIGHTS) as LandingStage[]).forEach((key) => {
        stages[key] = 1;
      });
      notifyProgress();
    },
  };

  if (typeof window !== 'undefined') {
    timeoutId = window.setTimeout(() => {
      if (!controller.getSnapshot().allReady) {
        console.warn('[FitnessHome] Splash screen safety timeout reached. Revealing landing page.');
        controller.forceReady();
      }
    }, HARD_TIMEOUT_MS);
  }

  return controller;
}

/**
 * Returns the shared landing-page readiness coordinator singleton.
 */
export function getLandingLoader(): LandingLoaderController {
  if (typeof window === 'undefined') {
    return createLandingLoader();
  }
  if (!window.__fhLandingLoader) {
    window.__fhLandingLoader = createLandingLoader();
  }
  return window.__fhLandingLoader;
}
