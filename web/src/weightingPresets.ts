import type { RouteProfileId, RouteWeighting } from './types';

export const WEIGHTING_PRESETS: Record<RouteProfileId, RouteWeighting> = {
  PEACEFUL: {
    distanceInfluence: 90,
    motorway: 0.05,
    trunk: 0.2,
    primary: 0.4,
    secondaryTertiary: 1.3,
    unclassified: 1.1,
    residentialService: 0.6,
  },
  BALANCED: {
    distanceInfluence: 70,
    motorway: 0.4,
    trunk: 0.6,
    primary: 0.8,
    secondaryTertiary: 1.1,
    unclassified: 1.0,
    residentialService: 0.9,
  },
  FASTEST: {
    distanceInfluence: 70,
    motorway: 1,
    trunk: 1,
    primary: 1,
    secondaryTertiary: 1,
    unclassified: 1,
    residentialService: 1,
  },
};
