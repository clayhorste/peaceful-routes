import type { RouteMetrics, RouteResult } from '../types';

type Props = {
  route: RouteResult;
  title?: string;
};

const KM_TO_MILES = 0.621371;

export function MetricsPanel({ route, title = 'Route details' }: Props) {
  const m: RouteMetrics = route.metrics;
  const distanceMiles = m.distanceKm * KM_TO_MILES;

  return (
    <section className="metrics-panel">
      <h2>{title}</h2>
      <dl>
        <div>
          <dt>Distance</dt>
          <dd>{distanceMiles.toFixed(1)} mi</dd>
        </div>
        <div>
          <dt>Duration</dt>
          <dd>{m.durationMin.toFixed(0)} min</dd>
        </div>
        <div>
          <dt>Freeway</dt>
          <dd>{m.freewayPercent.toFixed(0)}%</dd>
        </div>
        <div>
          <dt>Rural roads</dt>
          <dd>{m.ruralPercent.toFixed(0)}%</dd>
        </div>
        <div>
          <dt>Urban surface</dt>
          <dd>{(m.urbanSurfacePercent ?? 0).toFixed(0)}%</dd>
        </div>
        <div>
          <dt>Stop-and-go proxy</dt>
          <dd>{(m.stopGoProxyPercent ?? 0).toFixed(0)}%</dd>
        </div>
      </dl>
      <p className="disclaimer">
        Native maps may adjust the path. Waypoints along your peaceful route are included to stay closer to this plan.
      </p>
      <div className="nav-buttons">
        <a className="button primary" href={route.deepLinks.appleMaps} target="_blank" rel="noreferrer">
          Open in Apple Maps
        </a>
        <a className="button secondary" href={route.deepLinks.googleMaps} target="_blank" rel="noreferrer">
          Open in Google Maps
        </a>
      </div>
    </section>
  );
}
