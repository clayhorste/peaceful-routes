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

  useEffect(() => {
    setQuery(value?.label ?? '');
  }, [value]);

  useEffect(() => {
    if (query.trim().length < 3) {
      return;
    }

    const timer = setTimeout(() => {
      void search({ variables: { query, limit: 6 } });
      setOpen(true);
    }, 300);

    return () => clearTimeout(timer);
  }, [query, search]);

  const results: GeocodeResult[] = (data as { geocodeSearch?: GeocodeResult[] } | undefined)?.geocodeSearch ?? [];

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
        onFocus={() => setOpen(true)}
      />
      {open && results.length > 0 && (
        <ul className="search-results">
          {results.map((result) => (
            <li key={`${result.label}-${result.location.latitude}`}>
              <button
                type="button"
                onClick={() => {
                  onChange(result);
                  setQuery(result.label);
                  setOpen(false);
                }}
              >
                {result.label}
              </button>
            </li>
          ))}
        </ul>
      )}
      {loading && <span className="hint">Searching…</span>}
    </div>
  );
}
