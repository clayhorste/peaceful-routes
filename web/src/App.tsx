import { useEffect, useState } from 'react';
import { useLazyQuery, useQuery } from '@apollo/client/react';
import { LocationSearch } from './components/LocationSearch';
import { RouteDirectionsList } from './components/RouteDirectionsList';
import { RouteMap } from './components/RouteMap';
import { MetricsPanel } from './components/MetricsPanel';
import { WeightingPanel } from './components/WeightingPanel';
import { WEIGHTING_PRESETS } from './weightingPresets';
import { PEACEFUL_ROUTE, PROFILES, ROUTE_COMPARISON } from './graphql/queries';
import type { GeocodeResult, RouteComparison, RouteProfileId, RouteResult, RouteWeighting } from './types';
import './App.css';

function App() {
  const [origin, setOrigin] = useState<GeocodeResult | null>(null);
  const [destination, setDestination] = useState<GeocodeResult | null>(null);
  const [profile, setProfile] = useState<RouteProfileId>('PEACEFUL');
  const [weighting, setWeighting] = useState<RouteWeighting>(WEIGHTING_PRESETS.PEACEFUL);
  const [compareMode, setCompareMode] = useState(false);
  const [peacefulRoute, setPeacefulRoute] = useState<RouteResult | null>(null);
  const [fastestRoute, setFastestRoute] = useState<RouteResult | null>(null);

  useEffect(() => {
    setWeighting(WEIGHTING_PRESETS[profile]);
  }, [profile]);

  const { data: profileData } = useQuery<{ profiles: Array<{ id: RouteProfileId; name: string; description: string }> }>(PROFILES);
  const [fetchPeaceful, { loading: peacefulLoading }] = useLazyQuery<{ peacefulRoute: RouteResult }>(PEACEFUL_ROUTE);
  const [fetchComparison, { loading: comparisonLoading }] = useLazyQuery<{ routeComparison: RouteComparison }>(ROUTE_COMPARISON);

  const loading = peacefulLoading || comparisonLoading;

  async function planRoute() {
    if (!origin || !destination) return;

    const input = {
      origin: origin.location,
      destination: destination.location,
      profile,
      weighting: profile === 'FASTEST' ? undefined : weighting,
    };

    if (compareMode) {
      const { data } = await fetchComparison({ variables: { input } });
      if (data?.routeComparison) {
        setPeacefulRoute(data.routeComparison.peaceful);
        setFastestRoute(data.routeComparison.fastest);
      }
      return;
    }

    const { data } = await fetchPeaceful({ variables: { input } });
    if (data?.peacefulRoute) {
      setPeacefulRoute(data.peacefulRoute);
      setFastestRoute(null);
    }
  }

  return (
    <div className="app">
      <header>
        <h1>Peaceful Routes</h1>
        <p>Plan a calmer drive, then navigate with Apple or Google Maps.</p>
      </header>

      <main>
        <section className="planner-card">
          <LocationSearch label="From" placeholder="Start address" value={origin} onChange={setOrigin} />
          <LocationSearch label="To" placeholder="Destination" value={destination} onChange={setDestination} />

          <label className="profile-select">
            Profile
            <select value={profile} onChange={(e) => setProfile(e.target.value as RouteProfileId)}>
              {(profileData?.profiles ?? []).map((p: { id: RouteProfileId; name: string }) => (
                <option key={p.id} value={p.id}>
                  {p.name}
                </option>
              ))}
            </select>
          </label>

          <label className="checkbox-row">
            <input type="checkbox" checked={compareMode} onChange={(e) => setCompareMode(e.target.checked)} />
            Compare peaceful vs fastest
          </label>

          <button className="button primary" disabled={!origin || !destination || loading} onClick={() => void planRoute()}>
            {loading ? 'Planning…' : 'Plan route'}
          </button>
        </section>

        <WeightingPanel profile={profile} value={weighting} onChange={setWeighting} />

        <RouteMap
          peaceful={peacefulRoute}
          fastest={fastestRoute}
          center={origin?.location ?? destination?.location}
        />

        {peacefulRoute && <RouteDirectionsList route={peacefulRoute} />}

        {peacefulRoute && <MetricsPanel route={peacefulRoute} title="Peaceful route" />}
      </main>
    </div>
  );
}

export default App;
