export type LatLng = {
  latitude: number;
  longitude: number;
};

export type GeocodeResult = {
  label: string;
  city?: string | null;
  state?: string | null;
  location: LatLng;
};

export type RouteProfileId = 'PEACEFUL' | 'BALANCED' | 'FASTEST';

export type RouteWeighting = {
  distanceInfluence: number;
  motorway: number;
  trunk: number;
  primary: number;
  secondaryTertiary: number;
  unclassified: number;
  residentialService: number;
};

export type RouteMetrics = {
  distanceKm: number;
  durationMin: number;
  freewayPercent: number;
  ruralPercent: number;
  urbanSurfacePercent?: number;
  stopGoProxyPercent?: number;
};

export type RouteResult = {
  id: string;
  geometry: {
    type: string;
    coordinates: number[][];
  };
  metrics: RouteMetrics;
  maneuvers: Array<{
    instruction: string;
    distanceM: number;
    timeSec?: number | null;
  }>;
  deepLinks: {
    appleMaps: string;
    googleMaps: string;
  };
};

export type RouteComparison = {
  peaceful: RouteResult;
  fastest: RouteResult;
  metricsDiff: {
    extraDistanceKm: number;
    extraDurationMin: number;
    freewayPercentDelta: number;
    ruralPercentDelta: number;
  };
};
