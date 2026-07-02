import { useCallback, useEffect, useMemo, useRef } from 'react';
import Map, {
  FullscreenControl,
  GeolocateControl,
  Layer,
  NavigationControl,
  ScaleControl,
  Source,
  type MapRef,
} from 'react-map-gl/maplibre';
import type { RouteResult } from '../types';
import 'maplibre-gl/dist/maplibre-gl.css';

type Props = {
  peaceful?: RouteResult | null;
  fastest?: RouteResult | null;
  center?: { latitude: number; longitude: number };
};

const mapStyle = 'https://tiles.openfreemap.org/styles/liberty';

const defaultView = {
  longitude: -98,
  latitude: 39,
  zoom: 4,
};

function toFeature(route: RouteResult, color: string) {
  return {
    type: 'Feature' as const,
    properties: { color },
    geometry: {
      type: 'LineString' as const,
      coordinates: route.geometry.coordinates,
    },
  };
}

function routeBounds(routes: Array<RouteResult | null | undefined>) {
  const points = routes.flatMap((route) => route?.geometry.coordinates ?? []);
  if (points.length === 0) {
    return null;
  }

  let minLon = Infinity;
  let maxLon = -Infinity;
  let minLat = Infinity;
  let maxLat = -Infinity;

  for (const [lon, lat] of points) {
    minLon = Math.min(minLon, lon);
    maxLon = Math.max(maxLon, lon);
    minLat = Math.min(minLat, lat);
    maxLat = Math.max(maxLat, lat);
  }

  return [
    [minLon, minLat],
    [maxLon, maxLat],
  ] as [[number, number], [number, number]];
}

export function RouteMap({ peaceful, fastest, center }: Props) {
  const mapRef = useRef<MapRef>(null);

  const initialViewState = useMemo(() => {
    if (center) {
      return { longitude: center.longitude, latitude: center.latitude, zoom: 10 };
    }

    return defaultView;
  }, [center]);

  const bounds = useMemo(() => routeBounds([peaceful, fastest]), [peaceful, fastest]);

  const applyViewport = useCallback(() => {
    const map = mapRef.current?.getMap();
    if (!map) {
      return;
    }

    if (bounds) {
      map.fitBounds(bounds, { padding: 48, duration: 800 });
      return;
    }

    if (center) {
      map.flyTo({
        center: [center.longitude, center.latitude],
        zoom: 10,
        duration: 500,
      });
    }
  }, [bounds, center]);

  useEffect(() => {
    applyViewport();
  }, [applyViewport]);

  const peacefulGeo = peaceful ? toFeature(peaceful, '#0f766e') : null;
  const fastestGeo = fastest ? toFeature(fastest, '#64748b') : null;

  return (
    <div className="map-container" id="route-map">
      <Map
        ref={mapRef}
        initialViewState={initialViewState}
        mapStyle={mapStyle}
        style={{ width: '100%', height: '100%' }}
        onLoad={applyViewport}
      >
        <NavigationControl position="top-right" showCompass visualizePitch />
        <FullscreenControl position="top-right" containerId="route-map" />
        <GeolocateControl position="top-right" trackUserLocation showUserLocation />
        <ScaleControl position="bottom-left" maxWidth={120} unit="imperial" />

        {fastestGeo && (
          <Source id="fastest" type="geojson" data={fastestGeo}>
            <Layer
              id="fastest-line"
              type="line"
              paint={{ 'line-color': '#64748b', 'line-width': 4, 'line-opacity': 0.7 }}
            />
          </Source>
        )}
        {peacefulGeo && (
          <Source id="peaceful" type="geojson" data={peacefulGeo}>
            <Layer
              id="peaceful-line"
              type="line"
              paint={{ 'line-color': '#0f766e', 'line-width': 5 }}
            />
          </Source>
        )}
      </Map>

      {bounds && (
        <button
          type="button"
          className="map-fit-route"
          aria-label="Fit route on map"
          onClick={applyViewport}
        >
          Fit route
        </button>
      )}
    </div>
  );
}
