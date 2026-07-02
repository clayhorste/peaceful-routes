import type { RouteResult } from '../types';

type Props = {
  route: RouteResult;
  title?: string;
};

function formatDistance(meters: number): string {
  const miles = meters / 1609.344;
  if (miles >= 0.1) {
    return `${miles.toFixed(1)} mi`;
  }

  return `${Math.round(meters * 3.28084)} ft`;
}

function formatDuration(seconds?: number | null): string {
  if (!seconds || seconds <= 0) {
    return '—';
  }

  if (seconds < 60) {
    return `${seconds} sec`;
  }

  const minutes = Math.round(seconds / 60);
  if (minutes < 60) {
    return `${minutes} min`;
  }

  const hours = Math.floor(minutes / 60);
  const remainingMinutes = minutes % 60;
  return remainingMinutes > 0 ? `${hours} hr ${remainingMinutes} min` : `${hours} hr`;
}

export function RouteDirectionsList({ route, title = 'Turn-by-turn directions' }: Props) {
  if (route.maneuvers.length === 0) {
    return null;
  }

  return (
    <section className="directions-panel">
      <h2>{title}</h2>
      <ol className="directions-list">
        {route.maneuvers.map((step, index) => (
          <li key={`${index}-${step.instruction}`} className="directions-item">
            <span className="directions-step">{index + 1}</span>
            <div className="directions-body">
              <p className="directions-instruction">{step.instruction}</p>
              <p className="directions-meta">
                {formatDistance(step.distanceM)}
                <span aria-hidden="true"> · </span>
                {formatDuration(step.timeSec)}
              </p>
            </div>
          </li>
        ))}
      </ol>
    </section>
  );
}
