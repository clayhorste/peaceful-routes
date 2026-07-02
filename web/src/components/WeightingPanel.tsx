import type { RouteProfileId, RouteWeighting } from '../types';
import { WEIGHTING_PRESETS } from '../weightingPresets';

type WeightingField = {
  key: keyof RouteWeighting;
  label: string;
  min: number;
  max: number;
  step: number;
  hint: string;
};

const FIELDS: WeightingField[] = [
  {
    key: 'distanceInfluence',
    label: 'Distance influence',
    min: 0,
    max: 300,
    step: 5,
    hint: 'Higher values favor shorter paths over faster ones.',
  },
  {
    key: 'motorway',
    label: 'Freeway / motorway',
    min: 0,
    max: 2,
    step: 0.05,
    hint: 'Lower = avoid interstates. Try 0.01–0.1 for strong avoidance.',
  },
  {
    key: 'trunk',
    label: 'Highway / trunk',
    min: 0,
    max: 2,
    step: 0.05,
    hint: 'Major divided highways that are not full interstates.',
  },
  {
    key: 'primary',
    label: 'Primary roads',
    min: 0,
    max: 2,
    step: 0.05,
    hint: 'US highways and other primary arterials.',
  },
  {
    key: 'secondaryTertiary',
    label: 'Secondary & tertiary',
    min: 0,
    max: 3,
    step: 0.05,
    hint: 'County highways and smaller through-roads — often the peaceful sweet spot.',
  },
  {
    key: 'unclassified',
    label: 'Unclassified',
    min: 0,
    max: 2,
    step: 0.05,
    hint: 'Minor rural connectors.',
  },
  {
    key: 'residentialService',
    label: 'Residential & service',
    min: 0,
    max: 2,
    step: 0.05,
    hint: 'Neighborhood and frontage roads — lower avoids stop-and-go.',
  },
];

type Props = {
  profile: RouteProfileId;
  value: RouteWeighting;
  onChange: (value: RouteWeighting) => void;
};

export function WeightingPanel({ profile, value, onChange }: Props) {
  const disabled = profile === 'FASTEST';

  function updateField(key: keyof RouteWeighting, next: number) {
    onChange({ ...value, [key]: next });
  }

  function resetToProfile() {
    onChange(WEIGHTING_PRESETS[profile]);
  }

  return (
    <section className="weighting-panel">
      <div className="weighting-header">
        <div>
          <h2>Road weighting (dev)</h2>
          <p className="hint">
            Tune how strongly each road type is preferred. Lower multipliers avoid that road type; higher
            multipliers favor it. Re-plan the route after changing values.
          </p>
        </div>
        <button type="button" className="button secondary" onClick={resetToProfile} disabled={disabled}>
          Reset to profile defaults
        </button>
      </div>

      {disabled ? (
        <p className="hint">Fastest profile ignores custom weighting.</p>
      ) : (
        <div className="weighting-grid">
          {FIELDS.map((field) => (
            <label key={field.key} className="weighting-field">
              <span className="weighting-label-row">
                <span>{field.label}</span>
                <strong>{value[field.key].toFixed(field.step >= 1 ? 0 : 2)}</strong>
              </span>
              <input
                type="range"
                min={field.min}
                max={field.max}
                step={field.step}
                value={value[field.key]}
                onChange={(e) => updateField(field.key, Number(e.target.value))}
              />
              <span className="hint">{field.hint}</span>
            </label>
          ))}
        </div>
      )}
    </section>
  );
}
