import { useMemo } from 'react';
import Map, { Layer, Source } from 'react-map-gl/maplibre';
import type { RouteResult } from '../types';
import 'maplibre-gl/dist/maplibre-gl.css';

type Props = {
  peaceful?: RouteResult | null;
  fastest?: RouteResult | null;
  center?: { latitude: number; longitude: number };
};

const mapStyle = 'https://tiles.openfreemap.org/styles/liberty';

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

export function RouteMap({ peaceful, fastest, center }: Props) {
  const viewState = useMemo(() => {
    const points = peaceful?.geometry.coordinates ?? fastest?.geometry.coordinates ?? [];
    if (points.length === 0 && center) {
      return { longitude: center.longitude, latitude: center.latitude, zoom: 10 };
    }

    const lons = points.map((p) => p[0]);
    const lats = points.map((p) => p[1]);
    return {
      longitude: (Math.min(...lons) + Math.max(...lons)) / 2,
      latitude: (Math.min(...lats) + Math.max(...lats)) / 2,
      zoom: 8,
    };
  }, [peaceful, fastest, center]);

  const peacefulGeo = peaceful ? toFeature(peaceful, '#0f766e') : null;
  const fastestGeo = fastest ? toFeature(fastest, '#64748b') : null;

  return (
    <div className="map-container">
      <Map
        initialViewState={viewState}
        mapStyle={mapStyle}
        style={{ width: '100%', height: '100%' }}
      >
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
    </div>
  );
}
