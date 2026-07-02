import { useLazyQuery } from '@apollo/client/react';
import { useEffect, useState } from 'react';
import { GEOCODE_SEARCH } from '../graphql/queries';
import type { GeocodeResult } from '../types';

type Props = {
  label: string;
  placeholder: string;
  value: GeocodeResult | null;
  onChange: (result: GeocodeResult | null) => void;
};

export function LocationSearch({ label, placeholder, value, onChange }: Props) {
  const [query, setQuery] = useState(value?.label ?? '');
  const [open, setOpen] = useState(false);
  const [search, { data, loading }] = useLazyQuery(GEOCODE_SEARCH);

  const selectedLabel = value?.label ?? '';
  const hasSelection = selectedLabel.length > 0 && selectedLabel === query;

  // Keep input in sync when a selection is committed from outside this field.
  useEffect(() => {
    if (value?.label) {
      setQuery(value.label);
    }
  }, [value]);

  useEffect(() => {
    if (hasSelection || query.trim().length < 3) {
      return;
    }

    const timer = setTimeout(() => {
      void search({ variables: { query, limit: 6 } });
      setOpen(true);
    }, 300);

    return () => clearTimeout(timer);
  }, [query, search, hasSelection]);

  const results: GeocodeResult[] = (data as { geocodeSearch?: GeocodeResult[] } | undefined)?.geocodeSearch ?? [];

  function selectResult(result: GeocodeResult) {
    onChange(result);
    setQuery(result.label);
    setOpen(false);
  }

  return (
    <div className="search-field">
      <label>{label}</label>
      <input
        value={query}
        placeholder={placeholder}
        onChange={(e) => {
          setQuery(e.target.value);
          onChange(null);
        }}
        onFocus={() => {
          if (!hasSelection) {
            setOpen(true);
          }
        }}
        onBlur={() => {
          // Delay so click on a result registers before the list closes.
          window.setTimeout(() => setOpen(false), 150);
        }}
      />
      {open && !hasSelection && results.length > 0 && (
        <ul className="search-results">
          {results.map((result) => (
            <li key={`${result.label}-${result.location.latitude}-${result.location.longitude}`}>
              <button type="button" onMouseDown={(e) => e.preventDefault()} onClick={() => selectResult(result)}>
                {result.label}
              </button>
            </li>
          ))}
        </ul>
      )}
      {loading && !hasSelection && <span className="hint">Searching…</span>}
    </div>
  );
}
